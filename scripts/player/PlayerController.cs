using Godot;

namespace Veilbound.Player;

/// <summary>
/// Main player controller. Handles movement (WASD) and shooting (Arrow keys).
/// Uses CharacterBody2D for physics-based movement with wall collisions.
/// </summary>
public partial class PlayerController : CharacterBody2D
{
    public static PlayerController Instance { get; private set; }

    // ── Stats ──
    public PlayerStats Stats { get; private set; } = new();
    /// <summary>The hero being played (base stats, attack style, art). Set in _Ready.</summary>
    public Systems.CharacterDef Hero { get; private set; }

    // ── Shooting ──
    private double _shootCooldown = 0.0;
    private PackedScene _projectileScene;

    // ── Invincibility after being hit ──
    private double _invincibilityTimer = 0.0;
    private const double InvincibilityDuration = 1.0;
    /// <summary>False while a hit would do nothing (after a hit, in a dash, during a boss's end).</summary>
    public bool CanBeHurt => !IsInvincible;
    private bool IsInvincible => DebugInvincible || _invincibilityTimer > 0 || _dashIFrameTimer > 0 || Bosses.BossFinale.Playing;

    /// <summary>Test/benchmark switch: the player takes no damage (not reachable from any game UI).</summary>
    public bool DebugInvincible { get; set; }

    // ── Dodge Dash (i-frames + cooldown) ──
    public const double DashDuration = 0.18;
    public const double DashIFrameDuration = 0.24;
    public const double DashCooldown = 1.2;
    private const float DashSpeed = 760.0f;
    private const double AfterimageInterval = 0.03;
    private double _dashTimer = 0.0;
    private double _dashIFrameTimer = 0.0;
    private double _dashCooldownTimer = 0.0;
    private double _afterimageTimer = 0.0;
    private Vector2 _dashDirection = Vector2.Right;
    private DashMeter _dashMeter;

    public bool IsDashing => _dashTimer > 0;

    // ── Movement slow (e.g. Shadow Weaver webs). The dodge dash ignores it. ──
    private double _slowTimer = 0.0;
    private float _slowFactor = 1.0f;

    /// <summary>Slows walking to <paramref name="factor"/> of normal speed for <paramref name="duration"/> seconds.
    /// Calling it again while slowed keeps the strongest slow and refreshes the timer.</summary>
    public void ApplySlow(float factor, double duration)
    {
        factor = Mathf.Clamp(factor, 0.1f, 1.0f);
        _slowFactor = _slowTimer > 0 ? Mathf.Min(_slowFactor, factor) : factor;
        _slowTimer = Mathf.Max(_slowTimer, duration);
    }

    public bool IsSlowed => _slowTimer > 0;

    private double _dashCooldownMax = DashCooldown;

    /// <summary>0 = just used, 1 = ready to dash again.</summary>
    public float DashReadyRatio => (float)Mathf.Clamp(1.0 - _dashCooldownTimer / _dashCooldownMax, 0.0, 1.0);

    /// <summary>The power that goes with the hero's element.</summary>
    public HeroPowers Powers { get; private set; }

    // ── References ──
    private Sprite2D _sprite;
    private AnimationPlayer _animationPlayer;
    private CollisionShape2D _collisionShape;
    private Node2D _projectileSpawnPoint;
    private Vector2 _lastMoveDirection = Vector2.Right;
    private Systems.ActorVisual _visual; // animated sprite-sheet art, null when only procedural art exists

    /// <summary>True when animated pack art replaced the procedural sprite (debug/test helper).</summary>
    public bool HasAnimatedArt => _visual != null;

    /// <summary>Name of the animation currently playing on the pack art, or "" (debug/test helper).</summary>
    public string CurrentArtAnimation => _visual?.Animation.ToString() ?? "";
    private float _walkTimer = 0.0f;

    // ── The picture's small moves ──
    /// <summary>An attack's picture is over after this share of the time to the next one.</summary>
    public const float SwingShare = 0.85f;
    /// <summary>After this long without a swing the first one comes again.</summary>
    public const float SwingMemory = 0.6f;
    /// <summary>A tap is an ember: only a longer hold raises the hand.</summary>
    public const float ChargePoseAfter = 0.15f;
    private const float StepTime = 0.6f;   // every second footfall
    private Vector2 Feet => new(0, _visual != null ? 28 : 15);   // the drawn sprite is smaller
    private Vector2 _shotShape = Vector2.One;                    // of the drawn sprite, on top of its walk
    private Systems.BodyMotion _motion;
    private bool _backhand;
    private float _sinceSwing = SwingMemory, _stepTimer;

    /// <summary>What the picture shows: animation, column of the sheet, its own offset and scale (debug/test helper).</summary>
    public Godot.Collections.Dictionary DebugPicture() => new()
    {
        ["anim"] = CurrentArtAnimation, ["column"] = _visual?.DebugColumn ?? -1, ["one_shot"] = _visual?.IsPlayingOneShot == true,
        ["offset"] = _visual?.Position ?? _sprite.Offset, ["scale"] = _visual?.Scale ?? _sprite.Scale
    };

    // ── Signals ──
    [Signal] public delegate void HealthChangedEventHandler(int currentHealth, int maxHealth);
    [Signal] public delegate void RallyChangedEventHandler(int rallyHealth, float timer);
    [Signal] public delegate void StatsChangedEventHandler();
    [Signal] public delegate void ConsumablesChangedEventHandler(int coins, int bombs, int keys);
    [Signal] public delegate void ActiveItemChangedEventHandler(string name, int currentCharges, int maxCharges);
    [Signal] public delegate void PlayerDiedEventHandler();

    public override void _Ready()
    {
        Instance = this;
        Powers = new HeroPowers(this);
        _projectileScene = GD.Load<PackedScene>("res://scenes/player/Projectile.tscn");

        _sprite = GetNode<Sprite2D>("Sprite2D");
        _collisionShape = GetNode<CollisionShape2D>("CollisionShape2D");

        // Try to get optional nodes
        _animationPlayer = GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        _projectileSpawnPoint = GetNodeOrNull<Node2D>("ProjectileSpawnPoint");

        Stats.Reset();

        _dashMeter = new DashMeter { Name = "DashMeter", Position = new Vector2(0, 22) };
        AddChild(_dashMeter);
        _mouse = new MouseAim { Name = "MouseAim" };
        AddChild(_mouse);

        // Apply the selected hero's base stats and placeholder sprite (Systems.CharacterCatalog)
        Hero = Systems.CharacterCatalog.Resolve(Systems.CharacterCatalog.Selected);
        Hero.ApplyBaseStats(Stats);
        if (Hero.ReplacesSceneSprite && _sprite != null)
        {
            Systems.AssetGenerator.InitializeAssets();
            _sprite.Texture = Hero.PlaceholderTexture?.Invoke() ?? _sprite.Texture;
        }

        // Lantern: warm light that follows the player and casts shadows from rocks, pots and walls
        var lantern = Systems.RoomLighting.CreateLight(new Color(1.0f, 0.84f, 0.62f), 290.0f, 0.78f, shadows: true);
        lantern.Name = "Lantern";
        AddChild(lantern);

        // Animated pack art if installed (assets/art_manifest.json); otherwise the procedural sprite stays
        // Glass Pilgrimage (Trial): one heart, double damage
        if (Systems.GameManager.Instance?.TrialIs("glass_pilgrimage") == true)
        {
            Stats.Block.SetBase(Stat.MaxHealth, 2);
            Stats.MaxHealthLocked = true;
            Stats.Block.Add(new StatMod(Stat.Damage, ModKind.PercentMult, 1.0f, "trial:glass"));
            Stats.Recalculate();
            Stats.CurrentHealth = Stats.MaxHealth;
        }

        _visual = Systems.ActorVisual.TryAttach(_sprite, Hero.ActorId, Hero.OutlineColor);
        _motion = new Systems.BodyMotion(_sprite, _visual);
        ApplySkin();

        _chargeOrb = new ChargeOrb { Name = "ChargeOrb", Position = new Vector2(0, -12) };
        AddChild(_chargeOrb);
        _anvilSign = new AnvilSign { Name = "AnvilSign" };
        AddChild(_anvilSign);
        Stars = new HangingStars(this);
        AddChild(new PowerGlow { Name = "PowerGlow", Position = new Vector2(0, 14) });

        // A new run hands out the hero's starting items (a continued run has them in its save)
        var gm = Systems.GameManager.Instance;
        if (gm == null || gm.FreshRunPending)
        {
            if (gm != null) gm.FreshRunPending = false;
            // After the scene has finished building, so the HUD exists to show the items
            Callable.From(GrantStartingKit).CallDeferred();
        }
        Items.ItemEffects.SyncCompanions(this);
        Stats.Tally = Systems.RunTally.From(Stats.CurrentHealth);

        EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        EmitSignal(SignalName.StatsChanged);
        EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
        NotifyActiveItemChanged();
    }

    /// <summary>
    /// Grants a passive relic by name exactly as a pedestal would (debug/test helper).
    /// Returns false if no relic has that name.
    /// </summary>
    public bool GrantRelic(string relicName)
    {
        var item = Items.ItemData.Find(relicName);
        if (item == null) return false;
        item.ApplyTo(this);
        Stats.ItemsCollected++;
        NotifyStatsChanged();
        return true;
    }

    /// <summary>Gives a relic away: everything it did ends. What was completed with it stays.</summary>
    public void LoseRelic(Items.ItemData relic)
    {
        var left = new System.Collections.Generic.List<Items.ItemData>(Stats.CollectedItems);
        if (!left.Remove(relic)) return;
        Stats.SetLoadout(left, Stats.ActiveSynergies, Hero);
        Stats.CurrentHealth = Mathf.Min(Stats.CurrentHealth, Stats.MaxHealth);
        Items.ItemEffects.SyncCompanions(this);
        if (!left.Contains(relic)) UI.HUD.Instance?.RemovePassiveRelic(relic);
        NotifyStatsChanged();
    }

    public bool DebugLoseRelic(string id) { var r = Items.ItemData.FindById(id); if (r == null || !Stats.HasRelic(id)) return false; LoseRelic(r); return true; }
    /// <summary>Everything a relic can change, as text: two heroes with the same relics have the same.</summary>
    public string DebugWorn()
    {
        var mods = new System.Collections.Generic.List<string>();
        foreach (var m in Stats.Block.Mods) mods.Add($"{m.Source}:{m.Stat}{m.Kind}{m.Value:0.###}");
        mods.Sort();
        var behaviours = new System.Collections.Generic.List<string>(Stats.Behaviours);
        behaviours.Sort();
        var statuses = Stats.InflictedStatuses.ConvertAll(s => s.ToString());
        statuses.Sort();
        return $"{Stats.MaxHealth} {Stats.Damage:0.###} {Stats.FireRate:0.###} {Stats.MoveSpeed:0.#} {Stats.ProjectileRange:0} {Stats.ProjectileSpeed:0} {Stats.Multishot} {Stats.Luck:0.#} {Stats.KnockbackForce:0} "
            + $"dash {Stats.DashCooldownMultiplier:0.##} wards {Stats.RegenWards} burn {Stats.BurnPotencyMult:0.##} | {string.Join(",", mods)} | {string.Join(",", behaviours)} | {string.Join(",", statuses)} | "
            + $"{string.Join(",", CompanionNames())} | {Stats.CollectedItems.Count} relics, {string.Join(",", Stats.ActiveSynergies)} {Stats.HasCausticFlame}{Stats.HasReaperRicochet}{Stats.HasGlacialLance}";
    }

    public bool HasSynergy(string synergyId) => Stats.ActiveSynergies.Contains(synergyId);

    /// <summary>Equips an active item by name (debug/test helper). Returns false if unknown.</summary>
    public bool GrantActiveItem(string itemName, int charges = -1)
    {
        var item = Items.ActiveItemData.Find(itemName);
        if (item == null) return false;
        SetActiveItem(item);
        if (charges >= 0) Stats.ActiveItemCharges = Mathf.Clamp(charges, 0, item.MaxCharges);
        NotifyActiveItemChanged();
        return true;
    }

    /// <summary>Hero, core stats and item ids as a Godot dictionary (debug/test helper for GDScript,
    /// which can't read the plain C# stat object).</summary>
    public Godot.Collections.Dictionary DebugSnapshot()
    {
        var relics = new Godot.Collections.Array<string>();
        foreach (var r in Stats.CollectedItems) relics.Add(r.Id);
        return new Godot.Collections.Dictionary
        {
            ["hero"] = Hero?.Id ?? "",
            ["attack"] = (int)(Hero?.Attack ?? Systems.AttackStyle.Tears),
            ["max_hp"] = Stats.MaxHealth,
            ["hp"] = Stats.CurrentHealth,
            ["damage"] = Stats.Damage,
            ["fire_rate"] = Stats.FireRate,
            ["speed"] = Stats.MoveSpeed,
            ["range"] = Stats.ProjectileRange,
            ["relics"] = relics,
            ["active"] = Stats.HeldActiveItem?.Id ?? "",
            ["active_charges"] = Stats.ActiveItemCharges,
            ["multishot"] = Stats.Multishot,
            ["luck"] = Stats.Luck,
            ["behaviours"] = new Godot.Collections.Array<string>(Stats.Behaviours),
            ["statuses"] = StatusNames(),
            ["wards"] = Stats.Wards,
            ["regen_wards"] = Stats.RegenWards,
            ["coins"] = Stats.Coins,
            ["debt"] = Stats.Debt,
            ["synergies"] = new Godot.Collections.Array<string>(Stats.ActiveSynergies),
            ["companions"] = CompanionNames(),
            ["trinket"] = Stats.HeldTrinket?.Id ?? "",
            ["omen"] = Stats.HeldOmen?.Id ?? "",
            ["bombs"] = Stats.Bombs,
            ["keys"] = Stats.Keys,
            ["form_body"] = InBodyForm,
            ["dashing"] = IsDashing,
            ["element"] = Hero?.Element?.Id ?? "",
            ["path"] = Systems.GameManager.Instance?.RunPath ?? "",
            ["charge"] = ChargeRatio,
            ["dash_seconds"] = DashSeconds,
            ["power_ready"] = Powers.Ready,
            ["lost"] = Stats.Tally.Lost,
            ["won"] = Stats.Tally.Won,
            ["rally_won"] = Stats.Tally.Rally,
            ["lowest"] = Stats.Tally.Lowest,
            ["dealt"] = new Godot.Collections.Array<float>(Stats.Tally.Dealt ?? System.Array.Empty<float>())
        };
    }

    private Godot.Collections.Array<string> CompanionNames()
    {
        var a = new Godot.Collections.Array<string>();
        foreach (var n in new[] { "GargoylePup", "OrbitingSkull", "OrbitingSkull2", "LanternWisp", "GraveMoth", "SpectralBlade", "PickupMagnet",
                                  "MothkinAura", "AshboundAura", "BloodswornAura", "OssuaryAura", "EmberRing" })
            if (GetNodeOrNull(n) is Node c && !c.IsQueuedForDeletion()) a.Add(n);
        return a;
    }

    /// <summary>Sets coins (debug/test helper).</summary>
    public void DebugSetCoins(int coins) { Stats.Coins = coins; EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys); }

    /// <summary>Puts the hero in debt to the Broker (debug/test helper).</summary>
    public void DebugSetDebt(int coins) { Stats.Debt = coins; NotifyStatsChanged(); }

    /// <summary>Sets current health (debug/test helper).</summary>
    public void DebugSetHealth(int hp) { Stats.CurrentHealth = Mathf.Clamp(hp, 1, Stats.MaxHealth); EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth); }

    /// <summary>Sets what decides whether the hero is in danger (debug/test helper).</summary>
    public void DebugSetDanger(int hp, int wards, int coins)
    {
        Stats.Wards = wards;
        Stats.Coins = coins;
        DebugSetHealth(hp);
    }

    /// <summary>Fills a health bar of any size, so a bot can take hits that would kill the hero and the fight
    /// still runs to its end. The next stat change puts the real maximum back (debug/test helper).</summary>
    public void DebugSetHealthPool(int hp) { Stats.MaxHealth = hp; DebugSetHealth(hp); }

    private Godot.Collections.Array<string> StatusNames()
    {
        var a = new Godot.Collections.Array<string>();
        foreach (var s in Stats.InflictedStatuses) a.Add(s.ToString());
        return a;
    }

    /// <summary>Adds a projectile behaviour directly (debug/test helper until items grant them).</summary>
    public void DebugGrantBehaviour(string id)
    {
        Stats.Behaviours.Add(id);
        NotifyStatsChanged();
    }

    /// <summary>Removes a projectile behaviour id (debug/test helper).</summary>
    public void DebugRemoveBehaviour(string id)
    {
        Stats.Behaviours.Remove(id);
        NotifyStatsChanged();
    }

    /// <summary>Adds a stat modifier from GDScript (debug/test helper): stat and kind are enum ints.</summary>
    public void DebugAddMod(int stat, int kind, float value, string source)
    {
        Stats.Block.Add(new StatMod((Stat)stat, (ModKind)kind, value, source));
        Stats.Recalculate();
        NotifyStatsChanged();
    }

    /// <summary>Removes every modifier from one source (debug/test helper).</summary>
    public void DebugRemoveMods(string source)
    {
        Stats.Block.RemoveFrom(source);
        Stats.Recalculate();
        NotifyStatsChanged();
    }

    /// <summary>Attacks once in a direction, as the fire button would (debug/test helper).</summary>
    public void DebugAttack(Vector2 direction)
    {
        if (Hero?.Attack == Systems.AttackStyle.Blade) SlashSword(direction.Normalized());
        else Shoot(direction.Normalized());
    }

    public void DebugFireball(Vector2 direction) => ReleaseFireball(direction);
    /// <summary>The held cut of the Anvil Path (debug/test helper).</summary>
    public void DebugCut(Vector2 direction) => SlashSword(direction.Normalized(), cut: true);

    /// <summary>Sword arc width and reach for the current stats (debug/test helper).</summary>
    public Vector2 DebugBladeShape() => new(BladeSweepDegrees(Stats.Multishot), BladeRadius(Stats.ProjectileRange));

    /// <summary>One-line description of the current loadout (debug/test helper).</summary>
    public string DebugLoadoutSummary()
    {
        var relics = new System.Collections.Generic.List<string>();
        foreach (var r in Stats.CollectedItems) relics.Add(r.Name);
        return $"relics={relics.Count} synergies={Stats.ActiveSynergies.Count} " +
               $"active={Stats.HeldActiveItem?.Name ?? "none"}:{Stats.ActiveItemCharges} " +
               $"pierce={Stats.HasPiercing} bounce={Stats.HasBouncing} status={Stats.InflictedStatus} " +
               $"multishot={Stats.Multishot} damage={Stats.Damage:0.##} dashMult={Stats.DashCooldownMultiplier:0.##}";
    }

    public void NotifyActiveItemChanged()
    {
        string itemName = Stats.HeldActiveItem != null ? Stats.HeldActiveItem.Name : "None";
        int max = Stats.HeldActiveItem != null ? Stats.HeldActiveItem.MaxCharges : 0;
        EmitSignal(SignalName.ActiveItemChanged, itemName, Stats.ActiveItemCharges, max);
    }

    public void NotifyStatsChanged()
    {
        EmitSignal(SignalName.StatsChanged);
        EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
        NotifyActiveItemChanged();
    }

    public void AddCoins(int amount)
    {
        // On the Broker's tab: every second coin goes to him
        for (int i = 0; i < amount; i++)
        {
            bool his = Stats.Debt > 0 && Stats.DebtHalf;
            Stats.DebtHalf = Stats.Debt > 0 && !his;
            if (!his) { Stats.Coins++; continue; }
            if (--Stats.Debt == 0) UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -44), "Debt paid", Items.ShopTab.TabColor, true);
        }
        EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
    }

    /// <summary>A stake goes out or comes back. It is no income: the Broker takes no share.</summary>
    public void MoveCoins(int by)
    {
        Stats.Coins += by;
        NotifyStatsChanged();
    }

    public void AddBombs(int amount)
    {
        Stats.Bombs += amount;
        EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
    }

    public void AddKeys(int amount)
    {
        Stats.Keys += amount;
        EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
    }

    public bool UseKey()
    {
        if (Stats.Keys > 0)
        {
            Stats.Keys--;
            Systems.GameEvents.RaiseKeyUsed();
            EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
            return true;
        }
        return false;
    }

    public override void _PhysicsProcess(double delta)
    {
        HandleDash(delta);
        HandleMovement(delta);
        _visual?.SetPose(IsDashing ? "dash" : _charge > ChargePoseAfter ? "charge" : null);
        HandleShooting(delta);
        HandleBombPlacement();
        HandleActiveItem();
        HandleInvincibility(delta);
        HandleRallyDecay(delta);
    }

    private void HandleBombPlacement()
    {
        if (!Input.IsActionJustPressed(Systems.Names.PlaceBomb)) return;
        if (Stats.Bombs <= 0) NotPossible();
        else
        {
            Stats.Bombs--;
            Systems.GameEvents.RaiseBombPlaced();
            EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);

            var bombScene = GD.Load<PackedScene>("res://scenes/items/BombEntity.tscn");
            if (bombScene != null)
            {
                var bomb = bombScene.Instantiate<Node2D>();
                bomb.GlobalPosition = GlobalPosition;
                GetTree().CurrentScene.AddChild(bomb);
            }
        }
    }

    /// <summary>The button did reach the game, but there is nothing to use.</summary>
    private static void NotPossible() => Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.NotPossible, 0.0f, 0.0f, 0.3);

    private double _activeTimer;

    private void HandleActiveItem()
    {
        // Timed actives refill one charge (second) at a time
        var held = Stats.HeldActiveItem;
        if (held != null && held.Charge == Items.ChargeKind.Timed && Stats.ActiveItemCharges < held.MaxCharges)
        {
            _activeTimer += GetPhysicsProcessDeltaTime() * Items.ItemEffects.ActiveChargeMultiplier();
            if (_activeTimer >= 1.0)
            {
                _activeTimer -= 1.0;
                Stats.ActiveItemCharges++;
                NotifyActiveItemChanged();
            }
        }

        if (Input.IsActionJustPressed(Systems.Names.UseItem))
        {
            UseActiveItem();
        }
        if (InputMap.HasAction(Systems.Names.UseOmen) && Input.IsActionJustPressed(Systems.Names.UseOmen))
        {
            UseOmen();
        }
    }

    // ── Trinket and Omen slots ──

    public void SetTrinket(Items.TrinketData trinket)
    {
        Stats.HeldTrinket = trinket;
        NotifyStatsChanged();
        if (trinket != null)
        {
            Systems.GameEvents.RaiseTrinketAcquired(trinket);
            Items.SynergyData.ActivateNewSynergies(this);
        }
    }

    public void SetOmen(Items.OmenData omen)
    {
        Stats.HeldOmen = omen;
        NotifyStatsChanged();
    }

    /// <summary>Uses the held Omen (once).</summary>
    public void UseOmen()
    {
        var omen = Stats.HeldOmen;
        if (omen == null) { NotPossible(); Systems.CameraShaker.Shake(0.06f); return; }
        Stats.HeldOmen = null;
        var rm = Systems.RoomManager.Instance;
        switch (omen.Type)
        {
            case Items.OmenType.Lantern: rm?.RevealWholeMap(); break;
            case Items.OmenType.Hearth: HealBy("the Omen of the Hearth", Stats.MaxHealth); break;
            case Items.OmenType.Gate:
                if (rm == null || !rm.TeleportToRoomType(3)) HealBy("the Omen of the Gate", 2); // no treasure room left: a small mercy
                break;
            case Items.OmenType.Plenty: rm?.SpawnBonusPedestal(GlobalPosition + new Vector2(0, -70)); break;
            case Items.OmenType.Veil:
                _invincibilityTimer = 6.0;
                _visual?.Flash(0.8f);
                break;
        }
        var ring = new Items.EffectRing { MaxRadius = 40f, RingColor = omen.ItemColor };
        GetTree().CurrentScene?.AddChild(ring);
        ring.GlobalPosition = GlobalPosition;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ItemFanfare, 0.05f, -4f);
        Systems.GameEvents.RaiseOmenUsed(omen);
        NotifyStatsChanged();
    }

    /// <summary>Gives a trinket / Omen by id (debug/test helper).</summary>
    public bool DebugSetTrinket(string id) { var t = Items.TrinketData.FindById(id); if (t == null) return false; SetTrinket(t); return true; }
    public bool DebugSetOmen(string id) { var o = Items.OmenData.FindById(id); if (o == null) return false; SetOmen(o); return true; }

    /// <summary>Uses the held active item now (debug/test helper; the use key calls the same).</summary>
    public void DebugUseActive() => UseActiveItem();

    /// <summary>Hits an enemy as if this hit came at the given depth of a proc chain (debug/test helper).</summary>
    public float DebugHitAtProcDepth(Enemies.BaseEnemy enemy, int depth) =>
        CombatPipeline.HitEnemy(enemy, new HitContext { Damage = 0.01f, Source = HitSource.Proc, ProcDepth = depth });

    public void AddActiveItemCharge(int amount = 1)
    {
        if (Stats.HeldActiveItem == null || Stats.HeldActiveItem.Charge != Items.ChargeKind.Rooms) return;
        amount *= Items.ItemEffects.ActiveChargeMultiplier(); // Bargain of Bones
        Stats.ActiveItemCharges = Mathf.Min(Stats.HeldActiveItem.MaxCharges, Stats.ActiveItemCharges + amount);
        NotifyActiveItemChanged();
    }

    /// <summary>Equips an active item, fully charged unless <paramref name="charges"/> is given (a dropped item keeps its charge).</summary>
    public void SetActiveItem(Items.ActiveItemData item, int charges = -1)
    {
        Stats.HeldActiveItem = item;
        Stats.ActiveItemCharges = item == null ? 0 : charges < 0 ? item.MaxCharges : Mathf.Clamp(charges, 0, item.MaxCharges);
        _activeTimer = 0;
        NotifyActiveItemChanged();
        if (item != null)
        {
            Systems.GameEvents.RaiseActiveItemAcquired(item);
            Items.SynergyData.ActivateNewSynergies(this);
        }
    }

    private void UseActiveItem()
    {
        var heldItem = Stats.HeldActiveItem;
        if (heldItem == null) { NotPossible(); return; }

        // Ready? Charged items need full charge; costly ones need the price (health is never lethal)
        bool ready = heldItem.Charge switch
        {
            Items.ChargeKind.Coins => Stats.Coins >= heldItem.Cost,
            Items.ChargeKind.Health => Stats.CurrentHealth > heldItem.Cost,
            _ => Stats.ActiveItemCharges >= heldItem.MaxCharges
        };
        // The Bloodbound Dagger's blood price is never lethal (it used to kill at half a heart)
        if (heldItem.Type == Items.ActiveItemType.BloodRitual && Stats.CurrentHealth <= 1) ready = false;
        if (!ready)
        {
            // Flash charge meter feedback
            NotPossible();
            Systems.CameraShaker.Shake(0.08f);
            return;
        }

        // Execute Active Item
        switch (Stats.HeldActiveItem.Type)
        {
            case Items.ActiveItemType.AstralBurst:
                // Shockwave clears all enemy bullets & knocks enemies back
                Enemies.EnemyProjectile.ClearAll(GetTree());
                Bosses.Breakables.BreakNear(GetTree(), GlobalPosition, float.MaxValue);   // it reaches the whole room

                foreach (Node enemyNode in GetTree().GetNodesInGroup("enemies"))
                {
                    if (enemyNode is Enemies.BaseEnemy e)
                    {
                        Vector2 pushDir = (e.GlobalPosition - GlobalPosition).Normalized();
                        e.TakeHit(10.0f, new(Systems.HitWeight.Heavy, Systems.DamageSource.Relics, pushDir));
                        e.ApplyKnockback(pushDir, 350.0f);
                    }
                }
                Systems.CameraShaker.Shake(0.40f);
                break;

            case Items.ActiveItemType.HourglassOfTime:
                // Freeze/slow all enemies heavily
                foreach (Node enemyNode in GetTree().GetNodesInGroup("enemies"))
                {
                    if (enemyNode is Enemies.BaseEnemy e)
                    {
                        e.StatusManager?.ApplyEffect(Enemies.StatusEffectType.Slow, 4.0f, 0.5f);
                    }
                }
                Systems.CameraShaker.Shake(0.20f);
                break;

            case Items.ActiveItemType.CrucibleOfGreed:
                // Convert pots and rocks into coins & pickups
                foreach (Node obsNode in GetTree().GetNodesInGroup("obstacles"))
                {
                    if (obsNode is Environments.RoomObstacle obs)
                    {
                        obs.Explode();
                    }
                }
                Systems.CameraShaker.Shake(0.30f);
                break;

            case Items.ActiveItemType.BloodRitual:
                // Pay half a heart (straight from health: not a hit, so Wards don't take it) for a
                // 360° fan of 10 piercing tears
                Stats.CurrentHealth -= 1;
                EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
                _visual?.Flash(0.6f);
                int count = 10;
                float step = Mathf.Tau / count;
                for (int i = 0; i < count; i++)
                {
                    float angle = i * step;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var blade = SpawnSingleProjectile(GlobalPosition + dir * 14.0f, dir);
                    if (blade != null && !blade.Behaviours.Exists(b => b is PierceBehaviour)) blade.Behaviours.Add(new PierceBehaviour());
                }
                Systems.CameraShaker.Shake(0.35f);
                break;

            case Items.ActiveItemType.Bellshatter:
                Items.ItemEffects.Burst(GlobalPosition, 140f, 5f, Enemies.StatusEffectType.Freeze, new Color(0.95f, 0.88f, 0.55f), 1);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Bellshatter);
                break;

            case Items.ActiveItemType.ShadowstepCharm:
                Blink();
                break;

            case Items.ActiveItemType.EmberCenser:
                GetNodeOrNull("EmberRing")?.QueueFree();
                AddChild(new Items.EmberRing { Name = "EmberRing" });
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Censer);
                break;

            case Items.ActiveItemType.CrimsonChalice:
                Stats.Block.RemoveFrom("buff:chalice");
                Stats.Block.Add(new StatMod(Stat.Damage, ModKind.PercentAdd, 0.5f, "buff:chalice"));
                Stats.Recalculate();
                NotifyStatsChanged();
                _visual?.Flash(0.6f);
                GetTree().After(8.0, () =>
                {
                    if (!IsInstanceValid(this)) return;
                    Stats.Block.RemoveFrom("buff:chalice");
                    Stats.Recalculate();
                    NotifyStatsChanged();
                });
                break;

            case Items.ActiveItemType.MirrorOfRebuke:
                // Every enemy shot turns around, now dangerous to its owners
                foreach (Node n in GetTree().GetNodesInGroup("enemy_projectiles"))
                    if (n is Enemies.EnemyProjectile ep && !ep.IsDeflected)
                    {
                        ep.Deflect(-ep.Direction, 1.4f, new Color(0.6f, 0.9f, 1.0f));
                        Systems.GameEvents.RaiseProjectileDeflected();
                        Systems.GameEvents.RaiseBulletReturned(ep.GlobalPosition, ep.Direction);
                    }
                GetTree().CurrentScene?.AddChild(new Items.EffectRing { GlobalPosition = GlobalPosition, MaxRadius = 220f, RingColor = new Color(0.7f, 0.85f, 1f) });
                break;

            case Items.ActiveItemType.RiteCandle:
                Systems.RoomManager.Instance?.RerollPedestals();
                break;

            case Items.ActiveItemType.GravecallHorn:
                for (int g = 0; g < 3; g++) Items.ItemEffects.SpawnAllyGhost(GlobalPosition + Vector2.FromAngle(g * Mathf.Tau / 3f) * 30f, 8f);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Horn);
                break;

            case Items.ActiveItemType.CoinEaterIdol:
                HealBy("the Coin-Eater Idol", 2);
                break;
        }

        // Pay for it
        switch (heldItem.Charge)
        {
            case Items.ChargeKind.Coins:
                Stats.Coins -= heldItem.Cost;
                EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
                break;
            case Items.ChargeKind.Health:
                Stats.CurrentHealth = Mathf.Max(1, Stats.CurrentHealth - heldItem.Cost);
                EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
                break;
            default:
                Stats.ActiveItemCharges = 0;
                _activeTimer = 0;
                break;
        }
        if (heldItem.Charge is Items.ChargeKind.Coins or Items.ChargeKind.Health) Stats.ActiveItemCharges = heldItem.MaxCharges;
        // Bargain of Bones (curse): every use costs half a heart, never the last one
        if (Stats.HasRelic("bargain_of_bones") && Stats.CurrentHealth > 1)
        {
            Stats.CurrentHealth -= 1;
            EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        }
        // Single-use actives burn out
        if (heldItem.SingleUse) Stats.HeldActiveItem = null;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ItemFanfare, 0.02f);
        NotifyActiveItemChanged();
        Systems.GameEvents.RaiseActiveItemUsed(heldItem); // (a single-use item has already left the slot)
    }

    // ══════════════════════════════════════════════
    //  MOVEMENT
    // ══════════════════════════════════════════════

    private Vector2 ReadMoveInput()
    {
        var inputDir = Vector2.Zero;
        if (Input.IsActionPressed(Systems.Names.MoveUp))    inputDir.Y -= 1;
        if (Input.IsActionPressed(Systems.Names.MoveDown))  inputDir.Y += 1;
        if (Input.IsActionPressed(Systems.Names.MoveLeft))  inputDir.X -= 1;
        if (Input.IsActionPressed(Systems.Names.MoveRight)) inputDir.X += 1;
        return inputDir;
    }

    private void HandleDash(double delta)
    {
        if (_dashCooldownTimer > 0)
        {
            _dashCooldownTimer = Mathf.Max(0.0, _dashCooldownTimer - delta);
            if (_dashCooldownTimer <= 0) _dashMeter?.FlashReady();
        }
        if (_dashIFrameTimer > 0)
        {
            _dashIFrameTimer = Mathf.Max(0.0, _dashIFrameTimer - delta);
        }

        bool wantsDash = Input.IsActionJustPressed(Systems.Names.Dash) | _mouse?.TakeDash() == true;   // both are asked, so no click waits
        if (_dashTimer > 0)
        {
            _dashTimer -= delta;
            _afterimageTimer -= delta;
            if (_afterimageTimer <= 0)
            {
                SpawnAfterimage();
                _afterimageTimer = AfterimageInterval;
            }
            if (_dashTimer <= 0) EndDash();
        }
        else if (wantsDash && _dashCooldownTimer <= 0
                 && Systems.GameManager.Instance?.TrialIs("oath_of_steel") != true) // Oath of Steel: no dash
        {
            StartDash();
        }

        _dashMeter?.SetRatio(DashReadyRatio);
    }

    private static bool OnLeftBehind => Systems.HeroPaths.Has(Systems.HeroPaths.LeftBehind);
    /// <summary>Seconds from one dash to the next.</summary>
    public double DashSeconds => (OnLeftBehind ? LeftBehind.DashCooldown : DashCooldown) * Stats.DashCooldownMultiplier;

    private void StartDash()
    {
        var inputDir = ReadMoveInput();
        _dashDirection = inputDir != Vector2.Zero
            ? inputDir.Normalized()
            : (_lastMoveDirection != Vector2.Zero ? _lastMoveDirection : Vector2.Right);

        _dashTimer = DashDuration;
        _dashIFrameTimer = DashIFrameDuration;
        Systems.GameEvents.RaisePlayerDashed(GlobalPosition, _dashDirection);
        Systems.GameEvents.RaiseDustKicked(GlobalPosition + Feet, -_dashDirection, 6);
        if (Hero?.DualForm == true)
        {
            if (OnLeftBehind) LeftBehind.Stay(this, Ghost(Colors.White));
            SwapForm();
            Systems.GameEvents.RaiseFormChanged(this, InBodyForm);
        }
        _dashCooldownMax = DashSeconds; // Wind Walker synergy shortens it
        _dashCooldownTimer = _dashCooldownMax;
        _afterimageTimer = 0.0;

        if (_sprite != null)
        {
            if (_dashDirection.X != 0) _sprite.FlipH = _dashDirection.X < 0;
            _sprite.Visible = true;
            _sprite.Modulate = new Color(Hero.Element.Color.Lerp(Colors.White, 0.5f), 0.6f);
            _sprite.Rotation = 0.0f;
            // Stretch along the dash axis for a quick burst of speed
            _sprite.Scale = Mathf.Abs(_dashDirection.X) >= Mathf.Abs(_dashDirection.Y)
                ? new Vector2(1.25f, 0.82f)
                : new Vector2(0.82f, 1.25f);
        }

        Systems.AudioManager.Instance?.PlaySfx(Hero.Element.DashSfx, 0.06f);
    }

    private void EndDash()
    {
        _dashTimer = 0.0;
        Velocity = _dashDirection * Stats.MoveSpeed;
        if (_sprite != null && _invincibilityTimer <= 0)
        {
            _sprite.Modulate = Colors.White;
        }
    }

    /// <summary>The hero as they look now, as a picture of its own; its position is that of the picture from the hero.</summary>
    private Sprite2D Ghost(Color tint)
    {
        if (_sprite == null) return null;
        var frameTex = _visual?.CurrentFrameTexture;
        if (frameTex != null)
        {
            // Ghost of the current animation frame of the pack art
            return new Sprite2D
            {
                Texture = frameTex,
                FlipH = _visual.FlipH,
                Offset = _visual.Offset,
                Position = _visual.GlobalPosition - GlobalPosition,
                Scale = _visual.GlobalScale,
                Modulate = tint
            };
        }
        if (_sprite.Texture == null) return null;
        return new Sprite2D
        {
            Texture = _sprite.Texture,
            FlipH = _sprite.FlipH,
            Hframes = _sprite.Hframes,
            Vframes = _sprite.Vframes,
            Frame = _sprite.Frame,
            Position = _sprite.GlobalPosition - GlobalPosition,
            Scale = _sprite.GlobalScale,
            Modulate = tint
        };
    }

    private void SpawnAfterimage()
    {
        var scene = GetTree().CurrentScene;
        if (scene == null || Ghost(new Color(Hero.Element.Color, 0.45f)) is not { } ghost) return;
        ghost.Position += GlobalPosition;
        ghost.ZIndex = ZIndex - 1;
        scene.AddChild(ghost);
        if (!Systems.GraphicsQuality.FewerPieces)
            scene.AddChild(new ElementBurst { Element = Hero.Element, Position = GlobalPosition + new Vector2(0, 6), Trail = true });

        var tween = ghost.CreateTween();
        tween.TweenProperty(ghost, "modulate:a", 0.0f, 0.22);
        tween.TweenCallback(Callable.From(ghost.QueueFree));
    }

    private void HandleMovement(double delta)
    {
        if (IsDashing)
        {
            Velocity = _dashDirection * DashSpeed;
            MoveAndSlide();
            _visual?.SetMotion(Velocity, _dashDirection);
            return;
        }

        var inputDir = ReadMoveInput();

        if (inputDir != Vector2.Zero)
        {
            _lastMoveDirection = inputDir.Normalized();
        }

        float speedFactor = 1.0f;
        if (_slowTimer > 0)
        {
            _slowTimer -= delta;
            speedFactor = _slowFactor;
            if (_slowTimer <= 0) _slowFactor = 1.0f;
        }
        if (OnAnvil && _charge > ChargePoseAfter) speedFactor *= AnvilWalk;   // a tap slows nobody down

        Velocity = inputDir.Normalized() * Stats.MoveSpeed * speedFactor;

        MoveAndSlide();

        // Flip sprite based on movement direction
        if (inputDir.X != 0 && _sprite != null)
        {
            _sprite.FlipH = inputDir.X < 0;
        }

        _visual?.SetMotion(Velocity, _charge > ChargePoseAfter ? _chargeDir : inputDir);   // a raised hand points at the target
        AnimateWalk(delta, inputDir);

        _stepTimer = inputDir != Vector2.Zero && Velocity.Length() > 12f ? _stepTimer + (float)delta : StepTime * 0.5f;
        if (_stepTimer >= StepTime)
        {
            _stepTimer = 0f;
            Systems.GameEvents.RaiseDustKicked(GlobalPosition + Feet, -inputDir, Systems.HitEffects.StepPuffs);
        }
    }

    /// <summary>The picture of an attack. A dash keeps its one pose, and being hurt is always seen.</summary>
    private void ShowAttack(string state, Vector2 direction)
    {
        if (_visual == null || _visual.IsHurt || (IsDashing && _visual.Has("dash"))) return;
        _visual.PlayOneShot(state, direction, Stats.FireRate * SwingShare);
    }

    /// <summary>The figure is pushed back by its own shot; the body stays where it is.</summary>
    private void Recoil(Vector2 direction, float far)
    {
        _motion.Recoil(-direction.Normalized() * far);
        var shape = Mathf.Abs(direction.X) >= Mathf.Abs(direction.Y) ? new Vector2(0.92f, 1.08f) : new Vector2(1.08f, 0.92f);
        if (_visual != null) _motion.Spring(shape, 0.16f);
        else if (_sprite != null) _sprite.Scale = _shotShape = shape;   // eases back in AnimateWalk
    }

    private void AnimateWalk(double delta, Vector2 inputDir)
    {
        if (_sprite == null) return;

        // Real run frames replace the procedural step sway: just ease back to neutral
        if (_visual != null) inputDir = Vector2.Zero;
        _shotShape = _shotShape.Lerp(Vector2.One, (float)delta * 14.0f);

        if (inputDir != Vector2.Zero)
        {
            // Organic Isaac-style step cadence
            _walkTimer += (float)delta * (Stats.MoveSpeed / 16.0f);

            // Subtle body tilt swaying with steps
            _sprite.Rotation = Mathf.Sin(_walkTimer) * 0.12f;

            // Rhythmic vertical step bounce
            float bounceY = -Mathf.Abs(Mathf.Sin(_walkTimer)) * 3.5f;
            _sprite.Position = new Vector2(0, bounceY);

            // Subtle squash-and-stretch step compression
            float squashX = 1.0f + Mathf.Cos(_walkTimer * 2.0f) * 0.04f;
            float squashY = 1.0f - Mathf.Cos(_walkTimer * 2.0f) * 0.04f;
            _sprite.Scale = new Vector2(squashX, squashY) * _shotShape;
        }
        else
        {
            // Smoothly ease back to neutral idle
            _walkTimer = 0.0f;
            _sprite.Rotation = Mathf.Lerp(_sprite.Rotation, 0.0f, (float)delta * 14.0f);
            _sprite.Position = _sprite.Position.Lerp(Vector2.Zero, (float)delta * 14.0f);
            _sprite.Scale = _sprite.Scale.Lerp(Vector2.One, (float)delta * 14.0f);
        }
    }

    // ══════════════════════════════════════════════
    //  SHOOTING
    // ══════════════════════════════════════════════

    // ── Charge attack (Pyre Acolyte): tap = ember, hold 0.8 s and release = fireball ──
    public const float ChargeTime = 0.8f;
    public const float FireballDamage = 3.0f;
    private float _charge;
    private Vector2 _chargeDir = Vector2.Right;
    private ChargeOrb _chargeOrb;

    /// <summary>0..1 charge of the Pyre Acolyte's fireball or of the Anvil's cut (for the signs and tests).</summary>
    public float ChargeRatio => Mathf.Clamp(_charge / (OnAnvil ? AnvilTime : ChargeTime), 0f, 1f);

    // ── The Bladesmith's Path, Anvil: tap = a light slash that leaves a Bleed, hold and let go = a wide cut that bursts it ──
    public const float AnvilTap = 0.8f, AnvilCut = 2.25f, AnvilWalk = 0.75f, AnvilFastest = 0.3f, AnvilSweep = 180f;
    private AnvilSign _anvilSign;
    private bool _tapWaits;   // let go before the arm was free again: the slash comes as soon as it is
    private static bool OnAnvil => Systems.HeroPaths.Has(Systems.HeroPaths.Anvil);
    /// <summary>Seconds to hold for the cut.</summary>
    public float AnvilTime => Mathf.Max(AnvilFastest, 2f * Stats.FireRate);

    /// <summary>A pause or another window takes the mouse button away: a blow that was held back is dropped, not struck.</summary>
    public override void _Notification(int what)
    {
        if (_charge <= 0f || Hero == null) return;
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut
            || (what == NotificationUnpaused && GetShootDirection() == Vector2.Zero)) DropCharge();
    }

    private void DropCharge()
    {
        _charge = 0f;
        _tapWaits = false;
        _anvilSign?.Show(0f, _chargeDir);
        _chargeOrb?.SetRatio(0f);
    }

    private void HandleAnvil(double delta, Vector2 shootDir)
    {
        if (shootDir != Vector2.Zero)
        {
            _charge += (float)delta;
            _chargeDir = shootDir;
        }
        else if (_charge > 0f)
        {
            if (_charge >= AnvilTime)
            {
                SlashSword(_chargeDir, cut: true);
                _shootCooldown = Stats.FireRate;
                _tapWaits = false;
            }
            else _tapWaits = true;
            _charge = 0f;
        }
        if (_tapWaits && _shootCooldown <= 0)
        {
            _tapWaits = false;
            SlashSword(_chargeDir);
            _shootCooldown = Stats.FireRate;
        }
        _anvilSign.Show(_charge > ChargePoseAfter ? ChargeRatio : 0f, _chargeDir);
    }

    private void HandleChargeAttack(double delta, Vector2 shootDir)
    {
        if (shootDir != Vector2.Zero)
        {
            _charge += (float)delta;
            _chargeDir = shootDir;
        }
        else if (_charge > 0f)
        {
            if (_charge >= ChargeTime) ReleaseFireball(_chargeDir);
            else if (_shootCooldown <= 0) { Shoot(_chargeDir); _shootCooldown = Stats.FireRate; }
            _charge = 0f;
        }
        _chargeOrb?.SetRatio(ChargeRatio);
    }

    /// <summary>The charged shot: a big piercing fireball (x3 damage) that bursts into fire.</summary>
    public void ReleaseFireball(Vector2 direction)
    {
        if (_projectileScene == null) return;
        direction = direction.Normalized();
        var from = _projectileSpawnPoint?.GlobalPosition ?? GlobalPosition;
        var attack = Powers.Begin(Hero.Element, ShotShare.Blade(Stats.Multishot), charged: true);
        SendFireball(from, direction, attack);
        _shootCooldown = Stats.FireRate;
        if (direction.X != 0 && _sprite != null) _sprite.FlipH = direction.X < 0;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Fireball);
        Systems.CameraShaker.Shake(0.15f);
        ShowAttack("fireball", direction);
        Recoil(direction, 4f);
        Systems.GameEvents.RaisePlayerAttacked(direction);
        AttackEcho.Leave(this, from, () => { SendFireball(from, direction, attack, AttackEcho.Share); EchoSound(Systems.SfxType.Fireball); });
    }

    // An echo (the Second Hand) has the damage, the shape and the statuses of the attack, but is none: no Rally, no power, no on-hit relic.
    private static void MakeEcho(Projectile shot, HeroAttack of, float share)
    {
        shot.Damage *= share;
        shot.Attack = null;
        shot.Element = of.Element;
        shot.ProcCoefficient = 0f;
    }

    private static void EchoSound(Systems.SfxType sound) => Systems.AudioManager.Instance?.PlaySfx(sound, 0.05f, -7f);

    private void SendFireball(Vector2 from, Vector2 direction, HeroAttack attack, float echo = 0f)
    {
        var fb = _projectileScene.Instantiate<Projectile>();
        fb.Look = ProjectileLook.Fireball;
        fb.Attack = attack;
        fb.Direction = direction;
        fb.Speed = Stats.ProjectileSpeed * 0.85f;
        fb.Damage = attack.BaseDamage * FireballDamage;
        fb.MaxRange = Stats.ProjectileRange * 1.2f;
        fb.Knockback = 260f;
        fb.Statuses = new System.Collections.Generic.List<Enemies.StatusEffectType>(Stats.InflictedStatuses);
        fb.Behaviours = ProjectileBehaviours.Create(Stats);
        if (!fb.Behaviours.Exists(b => b is PierceBehaviour)) fb.Behaviours.Add(new PierceBehaviour());
        fb.Behaviours.Add(new FireBurstBehaviour(80f, 0.6f, onlyAtFullRange: false));
        fb.GlobalPosition = from + direction * 10f;
        if (echo > 0f) MakeEcho(fb, attack, echo);
        GetTree().CurrentScene.AddChild(fb);
    }

    /// <summary>The Wanderer's Path, Hanging Stars.</summary>
    public HangingStars Stars { get; private set; }
    private static bool OnStars => Systems.HeroPaths.Has(Systems.HeroPaths.HangingStars);
    public int DebugHanging => Stars.Hanging;

    private void HandleShooting(double delta)
    {
        _shootCooldown -= delta;
        _sinceSwing += (float)delta;

        var shootDir = GetShootDirection();
        if (Hero?.Attack == Systems.AttackStyle.Charge)
        {
            HandleChargeAttack(delta, shootDir);
            return;
        }
        if (OnAnvil) { HandleAnvil(delta, shootDir); return; }
        if (OnStars) Stars.Tick((float)delta, shootDir != Vector2.Zero);
        if (shootDir != Vector2.Zero && _shootCooldown <= 0)
        {
            switch (Hero?.Attack ?? Systems.AttackStyle.Tears)
            {
                case Systems.AttackStyle.Blade: SlashSword(shootDir); break;
                default: Shoot(shootDir); break;
            }

            _shootCooldown = Stats.FireRate;
        }
    }

    /// <summary>The tear scene (item effects spawn their projectiles from it).</summary>
    public PackedScene ProjectileScene => _projectileScene;

    /// <summary>The hero's palette: a mastery or bought skin (Reliquary), else the hero's own tint.</summary>
    public void ApplySkin()
    {
        if (_visual == null) return;
        var skin = Systems.ProgressionManager.Instance?.SelectedSkin(Hero.Id);
        _visual.SelfModulate = skin != null && skin.Id != "default" ? skin.Tint : Hero.Tint;
    }

    /// <summary>Gives one starting item by id (relic, active, trinket or Omen) and takes it out of the pools.</summary>
    private void GrantStartItem(string id)
    {
        var pool = Systems.GameManager.Instance?.ItemPool;
        if (Items.ItemData.FindById(id) is { } relic) { relic.ApplyTo(this); Stats.ItemsCollected++; pool?.Remove(id); }
        else if (Items.ActiveItemData.FindById(id) is { } active) { SetActiveItem(active); pool?.Remove(id); }
        else if (Items.TrinketData.FindById(id) is { } trinket) { SetTrinket(trinket); pool?.Remove(id); }
        else if (Items.OmenData.FindById(id) is { } omen) SetOmen(omen);
    }

    /// <summary>Starting kit: the hero's active (unless a vestment replaces it), the chosen vestment
    /// (not in the Daily Rite, Trials or stations), a Trial's or station's items, and for the Mummer a random kit.</summary>
    private void GrantStartingKit()
    {
        var gm = Systems.GameManager.Instance;
        var vestment = gm?.StartingVestment(Hero.Id);

        if (!string.IsNullOrEmpty(Hero.StartingActiveId) && vestment?.ReplacesStartingActive != true
            && Items.ActiveItemData.FindById(Hero.StartingActiveId) is { } start)
        {
            SetActiveItem(start);
            gm?.ItemPool.Remove(start.Id);
        }
        if (vestment != null)
        {
            foreach (var id in vestment.StartItems) GrantStartItem(id);
            Stats.Bombs = Mathf.Max(0, Stats.Bombs + vestment.BombDelta);
            Stats.Keys = Mathf.Max(0, Stats.Keys + vestment.KeyDelta);
            Stats.Coins = Mathf.Max(0, Stats.Coins + vestment.CoinDelta);
            EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
        }
        if (gm?.ActiveTrial is { } trial)
            foreach (var id in trial.StartItems) GrantStartItem(id);
        foreach (var id in gm?.ActiveStation?.Relics ?? System.Array.Empty<string>()) GrantStartItem(id);
        if (!Hero.RandomKit) return;

        // The run's pool lacks what this floor's rooms hold. A boss fought again gets a whole one: the same kit on every floor.
        var pool = (Systems.BossDuels.Active == null ? gm?.ItemPool : null) ?? new Items.ItemPool();
        var rng = Systems.RunRng.Stream("mummer_kit");
        int relics = 0; bool active = false;
        for (int attempt = 0; attempt < 20 && (relics < 2 || !active); attempt++)
        {
            pool.Draw(Items.ItemPools.Treasure, 1, 0f, rng, out var relic, out var act);
            if (relic != null && relics < 2) { relic.ApplyTo(this); Stats.ItemsCollected++; relics++; }
            else if (act != null && !active) { SetActiveItem(act); active = true; }
        }
        NotifyStatsChanged();
    }

    /// <summary>Blade Echo damage as a share of the hero's damage.</summary>
    public const float BladeEchoDamage = 0.4f;

    /// <summary>Sword arc width: 120°, +30° per extra shot, up to 240°.</summary>
    public static float BladeSweepDegrees(int multishot) =>
        Mathf.Clamp(Systems.CharacterDef.SwordSlashArcDegrees + 30f * (multishot - 1), 120f, 240f);

    /// <summary>Sword reach: 54 px at base range (300), scaled with range, 0.8×–1.6×.</summary>
    public static float BladeRadius(float range) => 54f * Mathf.Clamp(range / 300f, 0.8f, 1.6f);

    /// <summary>One swing. cut: the held one of the Anvil Path, where any other is a tap.</summary>
    private void SlashSword(Vector2 direction, bool cut = false)
    {
        if (direction.X != 0 && _sprite != null)
        {
            _sprite.FlipH = direction.X < 0;
        }

        _backhand = _sinceSwing < SwingMemory && !_backhand;
        _sinceSwing = 0f;

        var from = GlobalPosition;
        var blow = !OnAnvil ? BladeBlow.Slash : cut ? BladeBlow.Cut : BladeBlow.Tap;
        var attack = Powers.Begin(Hero.Element, ShotShare.Blade(Stats.Multishot) * (blow == BladeBlow.Tap ? AnvilTap : 1f), blow: blow);
        var sound = cut ? Systems.SfxType.AnvilCut : Hero.Element.AttackSfx;
        bool backhand = _backhand;
        Swing(from, direction, backhand, attack);

        // Subtle thrust impulse forward with the swing
        Velocity += direction * 70.0f;
        Systems.AudioManager.Instance?.PlaySfx(sound);
        if (cut) Systems.CameraShaker.Shake(0.12f);
        ShowAttack(_backhand && _visual?.Has("attack2") == true ? "attack2" : "attack", direction);
        Systems.GameEvents.RaisePlayerAttacked(direction);
        AttackEcho.Leave(this, from, () => { Swing(from, direction, backhand, attack, AttackEcho.Share); EchoSound(sound); });
        if (OnLeftBehind) LeftBehind.Repeat(GetTree());
    }

    private void Swing(Vector2 from, Vector2 direction, bool backhand, HeroAttack attack, float echo = 0f)
    {
        bool cut = attack.Blow == BladeBlow.Cut;
        float damage = attack.BaseDamage * (cut ? AnvilCut : 1f);
        // Projectile relics shape the blade too: extra shots widen the arc and add weight, range lengthens it
        var slash = new SwordSlashArc
        {
            Attack = echo > 0f ? null : attack,
            Element = attack.Element,
            IsEcho = echo > 0f,
            SlashDirection = direction,
            Backhand = backhand,
            Blow = attack.Blow,
            Damage = damage * (echo > 0f ? echo : 1f),
            KnockbackForce = Stats.KnockbackForce,
            Statuses = new System.Collections.Generic.List<Enemies.StatusEffectType>(Stats.InflictedStatuses),
            SweepDegrees = cut ? Mathf.Max(AnvilSweep, BladeSweepDegrees(Stats.Multishot)) : BladeSweepDegrees(Stats.Multishot),
            SlashRadius = BladeRadius(Stats.ProjectileRange),
            GlobalPosition = from + direction * 16.0f
        };
        GetTree().CurrentScene.AddChild(slash);

        // Blade Echo: with any projectile behaviour (pierce, bounce, split, homing) each slash also
        // sends out a crescent wave that carries those behaviours
        if (Stats.Behaviours.Count > 0 && _projectileScene != null)
        {
            var wave = _projectileScene.Instantiate<Projectile>();
            wave.Source = HitSource.BladeEcho;
            wave.Direction = direction;
            wave.Speed = Stats.ProjectileSpeed * 1.1f;
            wave.Damage = damage * BladeEchoDamage;
            wave.MaxRange = Stats.ProjectileRange * 0.75f;
            wave.Knockback = Stats.KnockbackForce * 0.4f;
            wave.Statuses = new System.Collections.Generic.List<Enemies.StatusEffectType>(Stats.InflictedStatuses);
            wave.Behaviours = ProjectileBehaviours.Create(Stats);
            wave.GlobalPosition = from + direction * 22.0f;
            if (echo > 0f) MakeEcho(wave, attack, echo);
            GetTree().CurrentScene.AddChild(wave);
        }
    }

    private MouseAim _mouse;
    /// <summary>The last attack was aimed with the mouse, not with the keys.</summary>
    public bool AimedWithMouse { get; private set; }

    /// <summary>A bot's mouse: the pointer at this place, the left button held or not (test helper).</summary>
    public void DebugMouse(Vector2 point, bool held) => _mouse?.DebugHold(point, held);

    private Vector2 GetShootDirection()
    {
        var sm = Systems.SettingsManager.Instance;
        var mode = sm != null ? sm.ShootingMode : Systems.ShootingControlMode.Hybrid;

        // 1. Mouse and arrows: the one pressed last wins. The attack button counts only when neither is held
        bool mouse = mode == Systems.ShootingControlMode.Hybrid && _mouse?.Held == true;
        if (mode == Systems.ShootingControlMode.FourWay || (mode == Systems.ShootingControlMode.Hybrid && sm?.AimKeysFree != false))
        {
            var dir = Vector2.Zero;

            if (Input.IsActionPressed(Systems.Names.ShootUp))    dir = Vector2.Up;
            if (Input.IsActionPressed(Systems.Names.ShootDown))  dir = Vector2.Down;
            if (Input.IsActionPressed(Systems.Names.ShootLeft))  dir = Vector2.Left;
            if (Input.IsActionPressed(Systems.Names.ShootRight)) dir = Vector2.Right;

            if (dir != Vector2.Zero && !(mouse && _mouse.PressedLast)) { AimedWithMouse = false; return dir; }
        }
        // While nothing is held the last answer stays: a fireball flies when the button is let go
        if (mouse)
        {
            AimedWithMouse = true;
            return _mouse.Direction(this, Hero?.Attack == Systems.AttackStyle.Blade ? GlobalPosition : _projectileSpawnPoint?.GlobalPosition ?? GlobalPosition);
        }

        // 2. The attack button, in walking direction
        if (mode != Systems.ShootingControlMode.FourWay && Input.IsActionPressed(Systems.Names.ShootFacing))
        {
            AimedWithMouse = false;
            return _lastMoveDirection != Vector2.Zero ? _lastMoveDirection : Vector2.Right;
        }

        return Vector2.Zero;
    }

    private void Shoot(Vector2 direction)
    {
        if (_projectileScene == null) return;

        // Flip sprite to face projectile direction if horizontal
        if (direction.X != 0 && _sprite != null)
        {
            _sprite.FlipH = direction.X < 0;
        }

        var spawnPos = _projectileSpawnPoint?.GlobalPosition ?? GlobalPosition;
        Systems.AudioManager.Instance?.PlaySfx(Hero.Element.AttackSfx);
        ShowAttack("cast", direction); // only if the pack has a "cast" animation
        Recoil(direction, 3f);
        int count = Mathf.Max(1, Stats.Multishot);
        var shot = OnStars ? Stars.Begin() : null;
        var attack = Powers.Begin(Hero.Element, ShotShare.Tear(count) * (shot != null ? HangingStars.Share : 1f));
        float echo = AttackEcho.Share / (shot != null ? HangingStars.Share : 1f);   // of a plain tear, which it is
        Systems.GameEvents.RaisePlayerAttacked(direction);
        Volley(spawnPos, direction, count, attack, shot: shot);
        AttackEcho.Leave(this, spawnPos, () => { Volley(spawnPos, direction, count, attack, echo); EchoSound(attack.Element.AttackSfx); });
        if (OnLeftBehind) LeftBehind.Repeat(GetTree());
    }

    private void Volley(Vector2 spawnPos, Vector2 direction, int count, HeroAttack attack, float echo = 0f, StarShot shot = null)
    {
        if (count == 1)
        {
            SpawnSingleProjectile(spawnPos, direction, attack, echo, shot);
        }
        else if (count == 2)
        {
            // Twin parallel shots offset along normal vector
            Vector2 normal = new Vector2(-direction.Y, direction.X).Normalized();
            SpawnSingleProjectile(spawnPos + normal * 8.0f, direction, attack, echo, shot);
            SpawnSingleProjectile(spawnPos - normal * 8.0f, direction, attack, echo, shot);
        }
        else
        {
            // Triple / multi-shot spread in fan cone
            float baseAngle = direction.Angle();
            float spreadStep = Mathf.DegToRad(14.0f);
            float startAngle = baseAngle - ((count - 1) * spreadStep) / 2.0f;

            for (int i = 0; i < count; i++)
            {
                float angle = startAngle + i * spreadStep;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                SpawnSingleProjectile(spawnPos + dir * 6.0f, dir, attack, echo, shot);
            }
        }
    }

    private Projectile SpawnSingleProjectile(Vector2 position, Vector2 direction, HeroAttack attack = null, float echo = 0f, StarShot shot = null)
    {
        var projectile = _projectileScene.Instantiate<Projectile>();
        projectile.Direction = direction;
        projectile.Speed = Stats.ProjectileSpeed;
        projectile.Attack = attack;
        bool star = attack?.Star == true && echo <= 0f;
        projectile.Damage = (attack?.BaseDamage ?? Stats.Damage) * (star ? HeroPowers.StarDamage : 1f);
        projectile.MaxRange = Stats.ProjectileRange;
        projectile.Source = HitSource.Tear;
        // Every status relic stacks (Caustic Flame's poison + burn come from its two relics);
        // Glacial Lance's shatter is applied by the hit pipeline
        projectile.Statuses = new System.Collections.Generic.List<Enemies.StatusEffectType>(Stats.InflictedStatuses);
        projectile.Behaviours = ProjectileBehaviours.Create(Stats);
        if (star) projectile.Behaviours.Add(new PierceOnceBehaviour());
        if (shot != null)
        {
            projectile.Shot = shot;
            shot.Tears.Add(projectile);
            projectile.MaxRange *= HangingStars.Reach;
            projectile.ProcCoefficient = HangingStars.Share;   // it can hit twice
            projectile.Behaviours.RemoveAll(b => b is BoomerangBehaviour);   // the Returning Sickle calls the oldest home instead
        }
        if (echo > 0f) MakeEcho(projectile, attack, echo);
        projectile.GlobalPosition = position;
        GetTree().CurrentScene.AddChild(projectile);
        return projectile;
    }

    // ══════════════════════════════════════════════
    //  DAMAGE & HEALTH
    // ══════════════════════════════════════════════

    /// <summary>Who dealt the last blow that cost health; on the end screen that is the killer. Null if nobody said.</summary>
    public HurtCause LastHurtBy { get; private set; }
    private HurtCause _cause;

    /// <summary>Like <see cref="TakeDamage"/>, and says who did it. A blocked blow is not remembered, or it would hide the real killer.</summary>
    public void HurtBy(int amount, HurtCause cause)
    {
        _cause = cause;
        TakeDamage(amount);
        _cause = null;
    }

    /// <summary>For tests.</summary>
    public string DebugHurtBy => LastHurtBy?.Name ?? "";
    public int DebugHealth() => Stats.CurrentHealth;

    public void TakeDamage(int amount = 1)
    {
        if (IsInvincible) return;
        bool heavy = amount >= 2 && Systems.DifficultyScaler.HeavyHits(Systems.DifficultyScaler.CurrentMode);   // counts double

        // Tithe Warden: coins take the hit (3, or 6 for a heavy one) while any are left
        if (Hero?.CoinsAsHealth == true && Stats.Coins > 0 && amount > 0)
        {
            int pay = Mathf.Min(heavy ? 6 : 3, Stats.Coins);
            Stats.Coins -= pay;
            Stats.Tally.CoinsPaid += pay;
            EmitSignal(SignalName.ConsumablesChanged, Stats.Coins, Stats.Bombs, Stats.Keys);
            _invincibilityTimer = InvincibilityDuration;
            FeelHurt();
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.CoinHit);
            UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -26), $"-{pay}¢", new Color(1f, 0.85f, 0.3f));
            _visual?.Flash(0.6f);
            Systems.GameEvents.RaiseWardBroken();
            Systems.GameEvents.RaiseHeroHit(_cause, "coins", Stats.CurrentHealth, Stats.MaxHealth);
            return;
        }

        // One Ward takes the whole hit instead of health, however heavy it is
        if (Stats.Wards > 0 && amount > 0)
        {
            Stats.Wards--;
            Stats.Tally.WardsBroken++;
            _invincibilityTimer = InvincibilityDuration;
            FeelHurt();
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.WardBreak);
            var ring = new Items.EffectRing { MaxRadius = 30f, RingColor = new Color(0.75f, 0.85f, 1f) };
            GetTree().CurrentScene?.AddChild(ring);
            ring.GlobalPosition = GlobalPosition;
            _visual?.Flash(0.7f);
            Systems.GameEvents.RaiseWardBroken();
            Systems.GameEvents.RaiseHeroHit(_cause, "a Ward", Stats.CurrentHealth, Stats.MaxHealth);
            NotifyStatsChanged();
            return;
        }

        // Gallows Reprieve: once per floor, a killing blow leaves half a heart instead
        if (amount >= Stats.CurrentHealth && Stats.HasTrinket("gallows_reprieve") && !Stats.GallowsUsedThisFloor && Stats.CurrentHealth > 1)
        {
            Stats.GallowsUsedThisFloor = true;
            amount = Stats.CurrentHealth - 1;
            UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -30), "REPRIEVE", new Color(0.9f, 0.8f, 0.6f), true);
        }
        else if (amount >= Stats.CurrentHealth && Stats.HasTrinket("gallows_reprieve") && !Stats.GallowsUsedThisFloor)
        {
            // At half a heart already: the noose holds once (no damage)
            Stats.GallowsUsedThisFloor = true;
            _invincibilityTimer = InvincibilityDuration;
            UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -30), "REPRIEVE", new Color(0.9f, 0.8f, 0.6f), true);
            Systems.GameEvents.RaiseHeroHit(_cause, "the Gallows Reprieve", Stats.CurrentHealth, Stats.MaxHealth);
            return;
        }

        // Showcase: a killing blow never lands, so the fight, the pauses and the staged kill go on untouched
        if (amount >= Stats.CurrentHealth && Systems.Showcase.Active != null)
        {
            LastHurtBy = _cause;
            Systems.GameEvents.RaiseHeroHit(_cause, "a fall", 0, Stats.MaxHealth);
            Stats.CurrentHealth = Stats.MaxHealth;
            Stats.RallyHealth = 0;
            Stats.RallyTimer = 0;
            Rally.Clear();
            _invincibilityTimer = Systems.Showcase.SafeSeconds;
            FeelHurt();
            Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.PlayerHurt);
            _visual?.Flash(0.8f);
            EmitSignal(SignalName.RallyChanged, 0, 0f);
            EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
            Systems.Showcase.Instance.Fell();
            return;
        }

        int lostHp = Mathf.Min(amount, Stats.CurrentHealth);
        LastHurtBy = _cause;
        bool died = Stats.TakeDamage(amount);
        _invincibilityTimer = InvincibilityDuration;

        FeelHurt();
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.PlayerHurt);

        // Bloodbound Rally window (recoverable lost health)
        if (!died && lostHp > 0)
        {
            Stats.RallyHealth = Mathf.Min(Stats.MaxHealth - Stats.CurrentHealth, Stats.RallyHealth + lostHp);
            Stats.RallyTimer = Stats.RallyWindow;
            Rally.Clear();
            EmitSignal(SignalName.RallyChanged, Stats.RallyHealth, Stats.RallyTimer);
        }

        EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        Systems.GameEvents.RaisePlayerDamaged(lostHp, died);
        Systems.GameEvents.RaiseHeroHit(_cause, "health", Stats.CurrentHealth, Stats.MaxHealth);

        // Flash effect
        if (_sprite != null)
        {
            _sprite.Modulate = new Color(1, 0.3f, 0.3f);
        }

        if (!died) _visual?.PlayOneShot("hurt");
        _visual?.Flash(0.8f);

        if (died)
        {
            // A shot still in the air must not win anything back for the dead
            Stats.RallyHealth = 0;
            Stats.RallyTimer = 0;
            Rally.Clear();
            OnDeath();
        }
    }

    /// <summary>A hit got through (also when a Ward or coins pay for it): the strongest pause in the game.</summary>
    private void FeelHurt()
    {
        Systems.HitstopManager.Hurt(this);
        Systems.CameraShaker.Kick(Vector2.Down, Systems.HitWeights.HurtKick);   // where the hit came from isn't known
        Systems.GameEvents.RaiseHeroStruck(GlobalPosition);
    }

    /// <summary>The count towards the next half heart of Rally.</summary>
    public RallyCount Rally { get; } = new();

    /// <summary>One attack that hit while there is something to win back. Only a half heart that is paid opens the window anew.</summary>
    public void StrikeBack(int points)
    {
        if (Stats.RallyHealth <= 0) return;
        if (Rally.Add(points))
        {
            Stats.RallyTimer = Stats.RallyWindow;
            WinBack();
        }
        else EmitSignal(SignalName.RallyChanged, Stats.RallyHealth, Stats.RallyTimer);
    }

    /// <summary>One swing or shot that hit (test helper).</summary>
    public void DebugStrikeBack(bool blade) => StrikeBack(Rally.Worth(blade, false));
    public int DebugRallyPoints => Rally.Sixths;
    public int DebugStrikesNeeded(bool blade) => Rally.Needed(blade);

    /// <summary>Half a heart of Rally comes back.</summary>
    public void WinBack()
    {
        if (Stats.RallyHealth <= 0) return;
        UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition, "✨ +RALLY", new Color(1.0f, 0.78f, 0.25f));
        if (--Stats.RallyHealth == 0) Rally.Clear();
        int before = Stats.CurrentHealth;
        Stats.CurrentHealth = Mathf.Min(Stats.MaxHealth, before + 1);
        EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        EmitSignal(SignalName.RallyChanged, Stats.RallyHealth, Stats.RallyTimer);
        if (Stats.CurrentHealth == before) return;
        Stats.Tally.Rally++;
        Systems.GameEvents.RaiseHeroHealed("striking back", 1, Stats.CurrentHealth, Stats.MaxHealth);
    }

    private void HandleRallyDecay(double delta)
    {
        if (Stats.RallyHealth > 0)
        {
            Stats.RallyTimer -= (float)delta;
            if (Stats.RallyTimer <= 0.0f)
            {
                Stats.RallyHealth = 0;
                Stats.RallyTimer = 0.0f;
                Rally.Clear();
                EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
                EmitSignal(SignalName.RallyChanged, 0, 0.0f);
            }
        }
    }

    /// <summary>Shadowstep: blink up to 120 px toward the aim (stops at walls), briefly untouchable.</summary>
    private void Blink()
    {
        var dir = GetShootDirection();
        if (dir == Vector2.Zero) dir = _lastMoveDirection != Vector2.Zero ? _lastMoveDirection : Vector2.Right;
        var from = GlobalPosition;
        var ring = new Items.EffectRing { MaxRadius = 26f, RingColor = new Color(0.65f, 0.45f, 1f) };
        GetTree().CurrentScene.AddChild(ring);
        ring.GlobalPosition = from;
        MoveAndCollide(dir.Normalized() * 120f);
        _dashIFrameTimer = 0.35;
        var ring2 = new Items.EffectRing { MaxRadius = 26f, RingColor = new Color(0.65f, 0.45f, 1f) };
        GetTree().CurrentScene.AddChild(ring2);
        ring2.GlobalPosition = GlobalPosition;
        _visual?.Flash(0.5f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Dash, 0.05f);
    }

    /// <summary>Would a heart pickup do anything? (Full health — or for the Vow-Keeper, full Wards — means no.)</summary>
    public bool CanUseHeart() => Hero?.CoinsAsHealth == true || (Stats.HeartsBecomeWards ? Stats.Wards < PlayerStats.WardCap : Stats.CurrentHealth < Stats.MaxHealth);

    // ── The Sundered: two forms, swapped by dashing ──
    /// <summary>True while the Sundered is in its melee body form.</summary>
    public bool InBodyForm => Hero?.DualForm == true && Hero.Attack == Systems.AttackStyle.Blade;

    private void SwapForm()
    {
        bool toBody = Hero.Attack != Systems.AttackStyle.Blade;
        var src = Systems.CharacterCatalog.Get(toBody ? Systems.PlayerClass.Bladesmith : Systems.PlayerClass.Wanderer);
        var h = Hero.Clone();
        h.Attack = src.Attack;
        h.ActorId = toBody ? h.BodyActorId : Systems.CharacterCatalog.Get(h.Class).ActorId;
        Hero = h;
        ApplyFormStats(src);
        var old = _visual;
        _visual = Systems.ActorVisual.TryAttach(_sprite, Hero.ActorId, Hero.OutlineColor);
        if (old != null) _visual?.CopyFacing(old);
        old?.QueueFree();
        _motion = new Systems.BodyMotion(_sprite, _visual);
        if (_visual == null && _sprite != null) _sprite.SelfModulate = Colors.White; // this form's pack is missing: show the procedural sprite
        ApplySkin();
        _charge = 0f;
        NotifyStatsChanged();
    }

    /// <summary>The Sundered's forms have a share of the matching hero's damage.</summary>
    private void ApplyFormStats(Systems.CharacterDef src)
    {
        var b = Stats.Block;
        b.SetBase(Stat.Damage, src.Damage * (InBodyForm ? Systems.CharacterCatalog.BodyShare : Systems.CharacterCatalog.SoulShare));
        b.SetBase(Stat.FireDelay, src.FireRate);
        b.SetBase(Stat.Knockback, src.KnockbackForce);
        b.SetBase(Stat.Range, src.ProjectileRange);
        Stats.Recalculate();
    }

    /// <summary>Applies a heart pickup: heals, or for the Vow-Keeper adds a Ward.</summary>
    public void UseHeart(int halfHearts)
    {
        if (Hero?.CoinsAsHealth == true) { AddCoins(3); return; } // the Tithe Warden banks hearts as coins
        if (Stats.HeartsBecomeWards)
        {
            Stats.Wards = Mathf.Min(PlayerStats.WardCap, Stats.Wards + 1);
            NotifyStatsChanged();
        }
        else HealBy("a heart", halfHearts);
    }

    public void Heal(int amount) => HealBy("something", amount);

    /// <summary>Gives health back, and says what did it.</summary>
    public void HealBy(string source, int amount)
    {
        int before = Stats.CurrentHealth;
        bool gold = Stats.RallyHealth > 0;
        Stats.Heal(amount);
        if (Stats.RallyHealth == 0) Rally.Clear();
        EmitSignal(SignalName.HealthChanged, Stats.CurrentHealth, Stats.MaxHealth);
        if (gold) EmitSignal(SignalName.RallyChanged, Stats.RallyHealth, Stats.RallyTimer);
        if (Stats.CurrentHealth > before) Systems.GameEvents.RaiseHeroHealed(source, Stats.CurrentHealth - before, Stats.CurrentHealth, Stats.MaxHealth);
    }

    private void HandleInvincibility(double delta)
    {
        // Only post-hit invincibility blinks; dash i-frames are shown by the dash tint instead
        if (_invincibilityTimer <= 0) return;

        _invincibilityTimer -= delta;

        // Blink effect during invincibility
        if (_sprite != null)
        {
            _sprite.Visible = ((int)(_invincibilityTimer * 10)) % 2 == 0;
        }

        if (_invincibilityTimer <= 0)
        {
            _invincibilityTimer = 0;
            if (_sprite != null)
            {
                _sprite.Visible = true;
                _sprite.Modulate = Colors.White;
            }
        }
    }

    private void OnDeath()
    {
        // The bell follows when the music has sunk (MusicDirector)
        // Disable player input and collision
        SetPhysicsProcess(false);
        DropCharge();
        _collisionShape.SetDeferred("disabled", true);

        _motion.Rest();
        // Flash and collapse animation (pack art plays its own death animation instead of squashing)
        if (_visual != null)
        {
            _visual.PlayDeath();
        }
        else if (_sprite != null)
        {
            var tween = CreateTween();
            tween.TweenProperty(_sprite, "modulate:a", 0.3f, 0.5);
            tween.Parallel().TweenProperty(_sprite, "scale", new Vector2(1.3f, 0.4f), 0.5);
        }

        // Slight dramatic pause before displaying the game over screen
        GetTree().After(0.8, () => EmitSignal(SignalName.PlayerDied));
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}
