using Godot;
using System.Collections.Generic;
using Veilbound.Enemies;
using Veilbound.Player;
using Veilbound.Systems;

namespace Veilbound.Items;

/// <summary>
/// The behaviour of relics whose effect is more than stats or a projectile behaviour: on-hit and
/// on-kill effects, room/floor triggers, familiars, auras and timed buffs. Everything listens to
/// GameEvents (installed once by GameManager) and asks the player's stats what they own, so no
/// item logic sits inside the player, enemies or rooms.
/// Effects that deal damage go through CombatPipeline with a chained HitContext (proc guard).
/// </summary>
public static class ItemEffects
{
    private static bool _installed;
    private static PlayerController P => PlayerController.Instance;

    // Tuning
    public const int SermonBellEvery = 6;
    public const float CarrionMothChance = 0.20f;
    public const float OssuaryDrumChance = 0.10f;
    public const float ThornedRosaryChance = 0.25f;
    public const int VampiricThornEvery = 25;
    public const int BloodlustMaxStacks = 10;
    public const float GargoyleDamage = 0.35f;

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        GameEvents.EnemyHit += OnEnemyHit;
        GameEvents.PreHit += OnPreHit;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.RoomCleared += _ => OnRoomCleared();
        GameEvents.FloorReached += _ => OnFloorReached();
        GameEvents.PlayerAttacked += OnPlayerAttacked;
        GameEvents.PlayerDashed += OnPlayerDashed;
        GameEvents.RelicAcquired += OnRelicAcquired;
        GameEvents.ActiveItemAcquired += _ => { if (P != null) SyncCompanions(P); };
        GameEvents.ActiveItemUsed += OnActiveUsed;
        GameEvents.PlayerDamaged += OnPlayerDamaged;
        GameEvents.TrinketAcquired += _ => { if (P != null) SyncCompanions(P); };
    }

    // ══════════════════════════════════════════════
    //  EVENT HANDLERS
    // ══════════════════════════════════════════════

    private static void OnPreHit(BaseEnemy enemy, HitContext hit)
    {
        var s = P?.Stats;
        if (s == null) return;
        // Executioner's Brand: foes below 20% health take double damage
        if (s.HasRelic("executioners_brand") && enemy.MaxHealth > 0 && enemy.Health / enemy.MaxHealth < 0.2f)
            hit.Damage *= 2f;
        // Corroded Spur (trinket): +25% against champions
        if (s.HasTrinket("corroded_spur") && enemy.Champion != ChampionType.None)
            hit.Damage *= 1.25f;
    }

    private static void OnEnemyHit(BaseEnemy enemy, HitContext hit)
    {
        var s = P?.Stats;
        if (s == null || !GodotObject.IsInstanceValid(enemy)) return;

        // Cracked Bell (trinket): a chance to stun for a moment
        if (s.HasTrinket("cracked_bell") && GD.Randf() < 0.08f * hit.ProcCoefficient)
            enemy.StatusManager?.ApplyEffect(StatusEffectType.Freeze, 0.5f, 0f);

        // Thorned Rosary: a chance to make the foe bleed
        if (s.HasRelic("thorned_rosary") && GD.Randf() < ThornedRosaryChance * hit.ProcCoefficient)
        {
            enemy.StatusManager?.ApplyEffect(StatusEffectType.Bleed, 4f, hit.Damage * 0.35f);
            // Bloodletter synergy: each bleed feeds Bloodlust and counts for Rally like a swing
            if (s.HasSynergy("bloodletter"))
            {
                int stacks = 0;
                foreach (var m in s.Block.Mods) if (m.Source == "buff:bloodlust") stacks++;
                if (stacks < BloodlustMaxStacks) { s.Block.Add(new StatMod(Stat.FireDelay, ModKind.PercentAdd, -0.04f, "buff:bloodlust")); s.Recalculate(); }
                P.StrikeBack(P.Rally.Worth(blade: true, charged: false));
            }
        }

        // Stormcantor: every shot arcs to a nearby foe (the arc never procs)
        if (P?.Hero?.ChainShots == true && hit.Source == HitSource.Tear)
            hit.Arced = LightningArc(enemy.GlobalPosition, hit.Damage * 0.5f, enemy, hit.ProcDepth + 1, P.Hero.Element);

        // Stormglass Vial: an arc of lightning jumps to one nearby foe (arcs never proc)
        if (s.HasRelic("stormglass_vial"))
            LightningArc(enemy.GlobalPosition, hit.Damage * 0.5f, enemy, hit.ProcDepth + 1);

        // Winter's Hymn: hits chill, the 3rd in a row freezes
        if (s.HasRelic("winters_hymn") && enemy.StatusManager?.HymnHit() == true)
            UI.FloatingCombatText.Spawn(enemy.GetTree().CurrentScene, enemy.GlobalPosition + new Vector2(0, -20), "FROZEN", new Color(0.85f, 0.95f, 1f), true);
    }

    private static void OnEnemyKilled(BaseEnemy enemy)
    {
        var p = P;
        var s = p?.Stats;
        if (s == null || !GodotObject.IsInstanceValid(enemy)) return;
        s.KillCounter++;
        Vector2 pos = enemy.GlobalPosition;
        bool wasBurning = enemy.StatusManager != null && enemy.StatusManager.HasEffect(StatusEffectType.Burn);

        // Vampiric Thorn: every 25th kill heals half a heart
        if (s.HasRelic("vampiric_thorn") && s.KillCounter % VampiricThornEvery == 0) p.HealBy("Vampiric Thorn", 1);
        // Pact of Hunger (curse): every 15th kill heals half a heart
        if (s.HasRelic("pact_of_hunger") && s.KillCounter % 15 == 0) p.HealBy("Pact of Hunger", 1);

        // Lingering Shade: the fallen rise as allied ghosts for a moment
        if (s.HasRelic("lingering_shade")) SpawnAllyGhost(pos, 3f);

        // Veilwalker synergy: a kill right after a blink refills the Shadowstep Charm
        if (s.HasSynergy("veilwalker") && GameManager.GameTimeUsec < _blinkRefillUntil && s.HeldActiveItem?.Id == "shadowstep_charm")
        {
            s.ActiveItemCharges = s.HeldActiveItem.MaxCharges;
            p.NotifyActiveItemChanged();
        }

        // Bloodlust Sigil: +4% attack speed per kill in this room (stacks to 10, resets on room clear)
        if (s.HasRelic("bloodlust_sigil"))
        {
            int stacks = 0;
            foreach (var m in s.Block.Mods) if (m.Source == "buff:bloodlust") stacks++;
            if (stacks < BloodlustMaxStacks)
            {
                s.Block.Add(new StatMod(Stat.FireDelay, ModKind.PercentAdd, -0.04f, "buff:bloodlust"));
                s.Recalculate();
                p.NotifyStatsChanged();
            }
        }

        // Witchfire Wick: a burning foe passes its fire to the nearest neighbour
        if (s.HasRelic("witchfire_wick") && wasBurning)
        {
            var next = Nearest(pos, 170f, enemy);
            next?.StatusManager?.ApplyEffect(StatusEffectType.Burn, 3.5f, s.Damage * 0.4f * s.BurnPotencyMult);
        }

        // Ossuary Drum: some corpses explode (Pyre Harvest: and ignite what they hit)
        if (s.HasRelic("ossuary_drum") && GD.Randf() < OssuaryDrumChance)
            Burst(pos, 72f, s.Damage * 1.5f, s.HasSynergy("pyre_harvest") ? StatusEffectType.Burn : StatusEffectType.None,
                  new Color(0.92f, 0.86f, 0.72f), 1);

        // Carrion Moths: some kills release a moth that hunts the next foe
        if (s.HasRelic("carrion_moths") && GD.Randf() < CarrionMothChance)
            SpawnProjectile(pos, Vector2.Up.Rotated((float)GD.RandRange(-1.0, 1.0)), s.Damage * 0.8f, ProjectileLook.Moth,
                            speed: 240f, range: 520f, homing: true, source: HitSource.Proc, procCoefficient: 0.5f, procDepth: 1);
    }

    private static void OnRoomCleared()
    {
        var p = P;
        var s = p?.Stats;
        if (s == null) return;
        if (s.Block.RemoveFrom("buff:bloodlust") > 0) { s.Recalculate(); p.NotifyStatsChanged(); }
        if (s.Wards < s.RegenWards) { s.Wards = s.RegenWards; p.NotifyStatsChanged(); }
        // Bloodsworn: clearing a room after being hit in it heals half a heart
        if (s.HasSynergy("bloodsworn") && _hitThisRoom) p.HealBy("Bloodsworn", 1);
        _hitThisRoom = false;
    }

    private static void OnFloorReached()
    {
        var p = P;
        var s = p?.Stats;
        if (s == null) return;
        s.GallowsUsedThisFloor = false;
        // Wax Seal (trinket): the active item gains a charge each floor
        if (s.HasTrinket("wax_seal") && s.HeldActiveItem != null && s.ActiveItemCharges < s.HeldActiveItem.MaxCharges)
        {
            s.ActiveItemCharges++;
            p.NotifyActiveItemChanged();
        }
        if (!s.HasRelic("tithe_purse")) return;
        int cap = s.HasSynergy("usurers_blade") ? 10 : 5;
        int interest = Mathf.Min(cap, s.Coins / 10);
        if (interest > 0) p.AddCoins(interest);
    }

    private static void OnPlayerAttacked(Vector2 dir)
    {
        var p = P;
        var s = p?.Stats;
        if (s == null || dir == Vector2.Zero) return;
        s.AttackCounter++;
        dir = dir.Normalized();
        bool blade = p.Hero?.Attack == AttackStyle.Blade;

        // Sermon Bell: every 6th attack rings out 8 shots (crescents for melee heroes)
        if (s.HasRelic("sermon_bell") && s.AttackCounter % SermonBellEvery == 0)
        {
            for (int i = 0; i < 8; i++)
            {
                var d = Vector2.FromAngle(i * Mathf.Tau / 8f);
                var shot = SpawnProjectile(p.GlobalPosition + d * 14f, d, s.Damage * 0.75f, blade ? ProjectileLook.Echo : ProjectileLook.Tear,
                                speed: s.ProjectileSpeed, range: s.ProjectileRange * 0.8f, withPlayerEffects: true,
                                source: blade ? HitSource.BladeEcho : HitSource.Tear);
                // Tolling Dusk synergy: the ring always stuns
                if (shot != null && s.HasSynergy("tolling_dusk")) shot.Statuses.Add(StatusEffectType.Freeze);
            }
            AudioManager.Instance?.PlaySfx(SfxType.Bell);
        }

        // Gargoyle Pup copies the attack
        if (p.GetNodeOrNull<GargoylePup>("GargoylePup") is GargoylePup pup) pup.Fire(dir);

        // Mothkin: attacks shed two light motes that seek foes
        if (s.HasSynergy("mothkin"))
            foreach (float a in new[] { -0.5f, 0.5f })
                SpawnProjectile(p.GlobalPosition, dir.Rotated(a), s.Damage * 0.2f, ProjectileLook.Mote, speed: 300f, range: 280f,
                                homing: true, source: HitSource.Proc, procCoefficient: 0.25f, procDepth: 1);
    }

    private static void OnPlayerDashed(Vector2 from, Vector2 dir)
    {
        var p = P;
        if (p == null) return;
        // Shroud of Ash: the dash leaves a trail of fire
        if (p.Stats.HasRelic("shroud_of_ash")) p.AddChild(new FireTrailEmitter { Name = "FireTrail" });
        // Stormcantor: the static dash stuns foes it passes through
        if (p.Hero?.StaticDash == true) p.AddChild(new StaticDashField { Name = "StaticDash" });
    }

    private static void OnRelicAcquired(ItemData item)
    {
        var p = P;
        if (p == null) return;
        SyncCompanions(p);
        if (item.Id == "candle_ward" && p.Stats.Wards < p.Stats.RegenWards) p.Stats.Wards = p.Stats.RegenWards;
        if (item.Id == "bone_cage") p.Stats.Wards += 2;               // shatter armour: never refills
        if (item.Id == "gravediggers_spade") { p.AddBombs(2); RoomManager.Instance?.RefreshMaps(); }
        if (item.Id == "wardens_keyring") p.AddKeys(2);
        p.NotifyStatsChanged();
    }

    // ══════════════════════════════════════════════
    //  LOADOUT: derived values, familiars, auras
    // ══════════════════════════════════════════════

    /// <summary>Values that follow from hero + items (call after any loadout change or a load).</summary>
    public static void RecomputeDerived(PlayerController p)
    {
        var s = p.Stats;
        s.RegenWards = (p.Hero?.RegenWards ?? 0) + (s.HasRelic("candle_ward") ? 1 : 0);
        s.BurnPotencyMult = s.HasSynergy("ashbound") ? 1.3f : 1f;
    }

    /// <summary>Adds or removes familiars and transformation auras to match what the player owns.</summary>
    public static void SyncCompanions(PlayerController p)
    {
        if (p == null || !GodotObject.IsInstanceValid(p)) return;
        RecomputeDerived(p);
        var s = p.Stats;
        Ensure<GargoylePup>(p, "GargoylePup", s.HasRelic("gargoyle_pup"));
        Ensure<OrbitingSkull>(p, "OrbitingSkull", s.HasRelic("orbiting_skull"));
        // Ossuary transformation: a second skull on the opposite side
        if (s.HasSynergy("ossuary") && p.GetNodeOrNull("OrbitingSkull2") == null) p.AddChild(new OrbitingSkull { Name = "OrbitingSkull2", PhaseOffset = Mathf.Pi });
        Ensure<GraveMoth>(p, "GraveMoth", s.HasRelic("grave_moth"));
        Ensure<SpectralBlade>(p, "SpectralBlade", s.HasRelic("spectral_blade"));
        Ensure<LanternWisp>(p, "LanternWisp", s.HasRelic("lantern_wisp"));
        Ensure<LoadoutTicker>(p, "LoadoutTicker", true);
        Ensure<PickupMagnet>(p, "PickupMagnet", s.HasTrinket("moth_eaten_glove"));
        EnsureAura(p, "MothkinAura", s.HasSynergy("mothkin"), new Color(0.95f, 0.93f, 0.80f, 0.8f));
        EnsureAura(p, "AshboundAura", s.HasSynergy("ashbound"), new Color(1f, 0.5f, 0.15f, 0.9f));
        EnsureAura(p, "BloodswornAura", s.HasSynergy("bloodsworn"), new Color(0.85f, 0.1f, 0.15f, 0.85f));
        EnsureAura(p, "OssuaryAura", s.HasSynergy("ossuary"), new Color(0.92f, 0.88f, 0.75f, 0.8f));
        s.RallyWindow = s.HasSynergy("bloodsworn") ? 4.0f : 2.5f;
        p.Rally.Quick = s.HasSynergy("bloodsworn") || Systems.GameManager.Instance?.TrialIs("bloodtide") == true;
        p.Rally.Thin = BurdenCatalog.Has(BurdenCatalog.ThinBlood);
    }

    private static void Ensure<T>(Node parent, string name, bool wanted) where T : Node, new()
    {
        var existing = parent.GetNodeOrNull(name);
        if (wanted && existing == null) parent.AddChild(new T { Name = name });
        else if (!wanted && existing != null) existing.QueueFree();
    }

    private static void EnsureAura(Node2D parent, string name, bool wanted, Color color)
    {
        var existing = parent.GetNodeOrNull(name);
        if (!wanted) { existing?.QueueFree(); return; }
        if (existing != null) return;
        var aura = new CpuParticles2D
        {
            Name = name, Amount = 14, Lifetime = 1.1, Preprocess = 1.0,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 16f,
            Direction = Vector2.Up, Spread = 40f, Gravity = new Vector2(0, -18),
            InitialVelocityMin = 6f, InitialVelocityMax = 16f, ScaleAmountMin = 1.5f, ScaleAmountMax = 2.5f,
            Color = color, ZIndex = 2
        };
        parent.AddChild(aura);
        GraphicsQuality.Optional(aura);
    }

    // ══════════════════════════════════════════════
    //  HOOKS CALLED FROM GAMEPLAY CODE
    // ══════════════════════════════════════════════

    // Timers: GameManager.GameTimeUsec at which each one ends
    private static long _blinkRefillUntil;
    private static bool _hitThisRoom;
    /// <summary>Hourglass of Time was used in the last 4 seconds (Frozen Hour synergy).</summary>
    public static bool HourglassActive => GameManager.GameTimeUsec < _hourglassUntil;
    private static long _hourglassUntil;

    private static void OnActiveUsed(ActiveItemData item)
    {
        if (item.Type == ActiveItemType.ShadowstepCharm) _blinkRefillUntil = GameManager.GameTimeUsec + 1_000_000;
        if (item.Type == ActiveItemType.HourglassOfTime) _hourglassUntil = GameManager.GameTimeUsec + 4_000_000;
    }

    private static void OnPlayerDamaged(int lost, bool died)
    {
        _hitThisRoom = true;
        var p = P;
        // Ossuary: taking a hit releases six bone shards
        if (p != null && !died && p.Stats.HasSynergy("ossuary"))
            for (int i = 0; i < 6; i++)
                SpawnProjectile(p.GlobalPosition, Vector2.FromAngle(i * Mathf.Tau / 6f), p.Stats.Damage * 0.6f, ProjectileLook.Tear,
                                speed: 320f, range: 220f, source: HitSource.Proc, procCoefficient: 0.25f, procDepth: 1);
    }

    /// <summary>Contact damage multiplier for an enemy touching the player (Ember Covenant: burning foes ×2).</summary>
    public static float ContactDamageMultiplier(BaseEnemy enemy)
    {
        var s = P?.Stats;
        if (s != null && s.HasRelic("ember_covenant") && enemy?.StatusManager != null && enemy.StatusManager.HasEffect(StatusEffectType.Burn))
            return 2f;
        return 1f;
    }

    /// <summary>An enemy touched the player (Bramble Mail strikes back, at most twice a second per foe).</summary>
    public static void OnEnemyContact(BaseEnemy enemy)
    {
        var s = P?.Stats;
        if (s == null || enemy == null || !s.HasRelic("bramble_mail")) return;
        long now = GameManager.GameTimeUsec;
        if (now < (long)enemy.GetMeta("thorns_until", 0L)) return;
        enemy.SetMeta("thorns_until", now + 500_000);
        CombatPipeline.HitEnemy(enemy, new HitContext
        {
            Damage = s.Damage * 3f, Source = HitSource.Proc, Direction = (enemy.GlobalPosition - P.GlobalPosition).Normalized(),
            Knockback = 180f, ProcCoefficient = 0f, ProcDepth = 1
        });
    }

    /// <summary>Heart drop chance multiplier (Pact of Hunger: hearts never drop).</summary>
    public static float HeartDropMultiplier() =>
        P?.Stats.HasRelic("pact_of_hunger") == true || GameManager.Instance?.TrialIs("bloodtide") == true ? 0f : 1f;

    /// <summary>Coins per coin drop (Gambler's Eye doubles; the Tithe Warden finds 50% more). The roll
    /// (0 to 1) decides whether half a coin is rounded up; it comes from the enemy's own seed.</summary>
    public static int CoinDropValue(int baseValue, float roll)
    {
        float v = baseValue * CoinMultiplier();
        int whole = (int)v;
        return whole + (roll < v - whole ? 1 : 0);
    }

    private static float CoinMultiplier() =>
        P is not { } p ? 1f : (p.Stats.HasRelic("gamblers_eye") ? 2f : 1f) * (p.Hero?.CoinsAsHealth == true ? 1.5f : 1f);

    /// <summary>Coins a won room or boss pays, from the sum meant for everyone. The Tithe Warden, whose coins are health, gets half
    /// of it before their 50% more.</summary>
    public static int PurseValue(int sum) =>
        Mathf.RoundToInt(sum * CoinMultiplier() * (P?.Hero?.CoinsAsHealth == true ? 0.5f : 1f));

    /// <summary>Shop price multiplier (Gambler's Eye +50%; the Tithe Warden pays 25% less).</summary>
    public static float ShopPriceMultiplier()
    {
        var p = P;
        if (p == null) return 1f;
        return (p.Stats.HasRelic("gamblers_eye") ? 1.5f : 1f) * (p.Hero?.CoinsAsHealth == true ? 0.75f : 1f);
    }

    /// <summary>Active charge gained per room (Bargain of Bones doubles it).</summary>
    public static int ActiveChargeMultiplier() => P?.Stats.HasRelic("bargain_of_bones") == true ? 2 : 1;

    /// <summary>Summons an allied ghost that hunts foes for a few seconds (at most 6 at once).</summary>
    public static void SpawnAllyGhost(Vector2 pos, float lifetime)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.CurrentScene == null || tree.GetNodesInGroup("ally_ghosts").Count >= 6) return;
        var ghost = new AllyGhost { Lifetime = lifetime };
        tree.CurrentScene.CallDeferred(Node.MethodName.AddChild, ghost);
        ghost.GlobalPosition = pos;
    }

    // ══════════════════════════════════════════════
    //  SHARED EFFECT HELPERS
    // ══════════════════════════════════════════════

    /// <summary>The nearest living enemy within a radius (optionally excluding one).</summary>
    public static BaseEnemy Nearest(Vector2 pos, float radius, BaseEnemy exclude = null)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        BaseEnemy best = null;
        float bestD = radius * radius;
        if (tree == null) return null;
        foreach (Node n in tree.GetNodesInGroup(Systems.Names.Foes))
        {
            if (n is not BaseEnemy e || e == exclude || e.Dead) continue;
            float d = e.GlobalPosition.DistanceSquaredTo(pos);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    /// <summary>An explosion that hurts every foe in range (proc coefficient 0: it never chains). A hero's own shows their element.</summary>
    public static void Burst(Vector2 pos, float radius, float damage, StatusEffectType status, Color color, int depth, HeroElement element = null)
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.CurrentScene == null) return;
        tree.CurrentScene.AddChild(new EffectRing { GlobalPosition = pos, MaxRadius = radius, RingColor = color });
        CameraShaker.Shake(0.12f);
        Bosses.Breakables.BreakNear(tree, pos, radius);
        foreach (Node n in tree.GetNodesInGroup(Systems.Names.Foes))
        {
            if (n is not BaseEnemy e || e.Dead) continue;
            Vector2 to = e.GlobalPosition - pos;
            if (to.Length() > radius) continue;
            var hit = new HitContext
            {
                Damage = damage, Source = HitSource.Proc, Direction = to == Vector2.Zero ? Vector2.Up : to.Normalized(),
                Knockback = 120f, ProcCoefficient = 0f, ProcDepth = depth, Element = element, From = OwnOrRelic(element)
            };
            if (status != StatusEffectType.None) hit.Statuses.Add(status);
            CombatPipeline.HitEnemy(e, hit);
        }
    }

    /// <summary>Bursts and arcs with an element are the hero's power, the others come from relics.</summary>
    private static DamageSource OwnOrRelic(HeroElement element) => element != null ? DamageSource.Power : DamageSource.Relics;

    /// <summary>Only the picture of an area effect.</summary>
    public static void Ring(Vector2 pos, float radius, Color color) =>
        (Engine.GetMainLoop() as SceneTree)?.CurrentScene?.AddChild(new EffectRing { GlobalPosition = pos, MaxRadius = radius, RingColor = color });

    /// <summary>A lightning arc from a point to the nearest other foe (proc coefficient 0). Returns whether it found one.</summary>
    public static bool LightningArc(Vector2 from, float damage, BaseEnemy exclude, int depth, HeroElement element = null)
    {
        if (depth > CombatPipeline.MaxProcDepth) return false;
        var target = Nearest(from, HeroPowers.ArcRange, exclude);
        if (target == null) return false;
        var tree = Engine.GetMainLoop() as SceneTree;
        // The Stormcantor's own arc has the sign of the power; a relic's keeps the plain line
        Vector2 at = target.GlobalPosition;
        if (element == null) tree?.CurrentScene?.AddChild(new LightningBolt(from, target.GlobalPosition));
        var hit = new HitContext
        {
            Damage = damage, Source = HitSource.Proc, Direction = (target.GlobalPosition - from).Normalized(),
            ProcCoefficient = 0f, ProcDepth = depth, Element = element, From = OwnOrRelic(element)
        };
        CombatPipeline.HitEnemy(target, hit);
        if (element != null && hit.Dealt > 0f) GameEvents.RaisePowerStruck(new(element, at, at - from) { From = from, HalfWidth = target.HalfWidth });
        return true;
    }

    /// <summary>Spawns a player projectile (moths, motes, bell rings, familiar shots).</summary>
    public static Projectile SpawnProjectile(Vector2 pos, Vector2 dir, float damage, ProjectileLook look,
        float speed = 350f, float range = 300f, bool homing = false, bool withPlayerEffects = false, bool extraPierce = false,
        HitSource source = HitSource.Tear, float procCoefficient = 1f, int procDepth = 0)
    {
        var p = P;
        var scene = p?.ProjectileScene;
        if (scene == null) return null;
        var proj = scene.Instantiate<Projectile>();
        proj.Direction = dir.Normalized();
        proj.Speed = speed;
        proj.Damage = damage;
        proj.MaxRange = range;
        proj.Look = look;
        proj.Source = source;
        proj.Knockback = 90f;
        proj.ProcCoefficient = procCoefficient;
        proj.ProcDepth = procDepth;
        if (withPlayerEffects)
        {
            proj.Statuses = new List<StatusEffectType>(p.Stats.InflictedStatuses);
            proj.Behaviours = ProjectileBehaviours.Create(p.Stats);
            proj.Behaviours.RemoveAll(b => b is FoldBehaviour);   // only the hero's own shots
        }
        if (homing && !proj.Behaviours.Exists(b => b is HomingBehaviour)) proj.Behaviours.Add(new HomingBehaviour());
        if (extraPierce && !proj.Behaviours.Exists(b => b is PierceBehaviour)) proj.Behaviours.Add(new PierceBehaviour());
        proj.GlobalPosition = pos;
        p.GetTree().CurrentScene.CallDeferred(Node.MethodName.AddChild, proj);
        return proj;
    }
}

// ══════════════════════════════════════════════════
//  SMALL EFFECT NODES (code-drawn pixel visuals)
// ══════════════════════════════════════════════════

/// <summary>An expanding ring that fades out (explosions, stuns).</summary>
public partial class EffectRing : Node2D
{
    public float MaxRadius = 60f;
    public Color RingColor = Colors.White;
    private float _t;
    private const float Duration = 0.28f;

    public override void _Ready() { ZIndex = 5; Modulate = RoomLighting.EmissiveBoost(); }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_t >= Duration) { QueueFree(); return; }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float k = _t / Duration;
        float r = Mathf.Lerp(MaxRadius * 0.25f, MaxRadius, k);
        var c = new Color(RingColor.R, RingColor.G, RingColor.B, (1f - k) * 0.9f);
        DrawCircle(Vector2.Zero, r, new Color(c.R, c.G, c.B, c.A * 0.18f));
        DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 28, c, 3f);
    }
}

/// <summary>A jagged lightning line that fades quickly.</summary>
public partial class LightningBolt : Line2D
{
    private float _t;
    private static readonly RandomNumberGenerator _rng = new();   // its own: a picture must never change the run's random numbers
    public LightningBolt() { }
    public LightningBolt(Vector2 from, Vector2 to)
    {
        Width = 2.5f;
        DefaultColor = new Color(0.70f, 0.88f, 1f);
        var pts = new List<Vector2> { from };
        Vector2 n = (to - from).Orthogonal().Normalized();
        for (int i = 1; i < 6; i++)
            pts.Add(from.Lerp(to, i / 6f) + n * _rng.RandfRange(-9f, 9f));
        pts.Add(to);
        Points = pts.ToArray();
        ZIndex = 6;
    }

    public override void _Ready() { Modulate = RoomLighting.EmissiveBoost(); }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        DefaultColor = new Color(0.70f, 0.88f, 1f, 1f - _t / 0.18f);
        if (_t >= 0.18f) QueueFree();
    }
}

/// <summary>A small patch of fire that burns foes standing in it (Shroud of Ash trail).</summary>
public partial class FirePatch : Node2D
{
    public float Lifetime = 2f;
    public float Radius = 20f;
    private float _t, _tick;

    public override void _Ready() { ZIndex = -1; Modulate = RoomLighting.EmissiveBoost(); AddToGroup("fire_patches"); }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt; _tick += dt;
        if (_t >= Lifetime) { QueueFree(); return; }
        if (_tick >= 0.35f)
        {
            _tick = 0f;
            var s = PlayerController.Instance?.Stats;
            foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Foes))
                if (n is BaseEnemy e && !e.Dead && e.GlobalPosition.DistanceTo(GlobalPosition) < Radius + 10f)
                    e.StatusManager?.ApplyEffect(StatusEffectType.Burn, 2.5f, (s?.Damage ?? 3.5f) * 0.35f * (s?.BurnPotencyMult ?? 1f));
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float fade = 1f - Mathf.Clamp((_t - (Lifetime - 0.5f)) / 0.5f, 0f, 1f);
        float flicker = 0.8f + 0.2f * Mathf.Sin(_t * 23f + Position.X);
        DrawCircle(Vector2.Zero, Radius * 0.8f, new Color(1f, 0.35f, 0.05f, 0.22f * fade));
        // Three pixel flame tongues
        for (int i = -1; i <= 1; i++)
        {
            float h = (7f + 3f * Mathf.Sin(_t * 15f + i * 2f)) * flicker;
            var b = new Vector2(i * 6f, 3f);
            DrawColoredPolygon(new[] { b + new Vector2(-3, 0), b + new Vector2(0, -h), b + new Vector2(3, 0) },
                               new Color(1f, 0.55f + 0.2f * flicker, 0.1f, 0.9f * fade));
        }
    }
}

/// <summary>Drops fire patches behind the player for the length of a dash.</summary>
public partial class FireTrailEmitter : Node
{
    private float _t, _gap;
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt; _gap += dt;
        var p = GetParent<Node2D>();
        if (_gap >= 0.035f && p != null)
        {
            _gap = 0f;
            var patch = new FirePatch();
            p.GetTree().CurrentScene.AddChild(patch);
            patch.GlobalPosition = p.GlobalPosition + new Vector2(0, 10);
        }
        if (_t >= (float)PlayerController.DashDuration + 0.05f) QueueFree();
    }
}

/// <summary>A ring of fire around the player for a few seconds (Ember Censer).</summary>
public partial class EmberRing : Node2D
{
    public float Lifetime = 4f;
    public const float Radius = 52f;
    private float _t, _tick;

    public override void _Ready() { ZIndex = 3; Modulate = RoomLighting.EmissiveBoost(); }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt; _tick += dt;
        if (_t >= Lifetime) { QueueFree(); return; }
        if (_tick >= 0.35f)
        {
            _tick = 0f;
            var s = PlayerController.Instance?.Stats;
            foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Foes))
            {
                if (n is not BaseEnemy e || e.Dead) continue;
                float d = e.GlobalPosition.DistanceTo(GlobalPosition);
                if (d > Radius - 22f && d < Radius + 22f)
                {
                    var hit = new HitContext
                    {
                        Damage = (s?.Damage ?? 3.5f) * 0.4f, Source = HitSource.Proc,
                        Direction = (e.GlobalPosition - GlobalPosition).Normalized(), Knockback = 60f,
                        ProcCoefficient = 0f, ProcDepth = 1
                    };
                    hit.Statuses.Add(StatusEffectType.Burn);
                    CombatPipeline.HitEnemy(e, hit);
                }
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float fade = Mathf.Min(1f, (Lifetime - _t) / 0.4f);
        DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 40, new Color(1f, 0.45f, 0.1f, 0.35f * fade), 10f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.Tau / 10f + _t * 2.2f;
            var b = Vector2.FromAngle(a) * Radius;
            float h = 9f + 3f * Mathf.Sin(_t * 14f + i);
            DrawColoredPolygon(new[] { b + new Vector2(-4, 3), b + new Vector2(0, -h), b + new Vector2(4, 3) },
                               new Color(1f, 0.62f, 0.15f, 0.95f * fade));
        }
    }
}

/// <summary>Gargoyle Pup: a stone familiar that trails the player and copies attacks at 35% damage.</summary>
public partial class GargoylePup : Node2D
{
    private float _t;
    public override void _Ready()
    {
        TopLevel = true;
        ZIndex = 4;
        if (GetParent() is Node2D p) GlobalPosition = p.GlobalPosition + new Vector2(-26, -18);
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (GetParent() is Node2D p)
        {
            var target = p.GlobalPosition + new Vector2(-26, -20 + Mathf.Sin(_t * 3f) * 3f);
            GlobalPosition = GlobalPosition.Lerp(target, (float)delta * 6f);
        }
        QueueRedraw();
    }

    public void Fire(Vector2 dir)
    {
        var s = PlayerController.Instance?.Stats;
        if (s == null) return;
        bool gaze = s.HasSynergy("gargoyles_gaze");
        ItemEffects.SpawnProjectile(GlobalPosition, dir, s.Damage * ItemEffects.GargoyleDamage, ProjectileLook.Tear,
            speed: s.ProjectileSpeed, range: s.ProjectileRange, homing: gaze, withPlayerEffects: true, extraPierce: gaze,
            procCoefficient: 0.5f);
    }

    public override void _Draw()
    {
        var stone = new Color(0.55f, 0.56f, 0.62f);
        var dark = new Color(0.30f, 0.30f, 0.36f);
        float flap = Mathf.Sin(_t * 9f) * 3f;
        // wings
        DrawColoredPolygon(new[] { new Vector2(-3, -2), new Vector2(-13, -8 - flap), new Vector2(-9, 2) }, dark);
        DrawColoredPolygon(new[] { new Vector2(3, -2), new Vector2(13, -8 - flap), new Vector2(9, 2) }, dark);
        // body, head, horns, eyes
        DrawRect(new Rect2(-5, -4, 10, 9), stone);
        DrawRect(new Rect2(-4, -10, 8, 7), stone);
        DrawColoredPolygon(new[] { new Vector2(-4, -10), new Vector2(-6, -14), new Vector2(-2, -10) }, dark);
        DrawColoredPolygon(new[] { new Vector2(4, -10), new Vector2(6, -14), new Vector2(2, -10) }, dark);
        DrawRect(new Rect2(-3, -8, 2, 2), new Color(1f, 0.4f, 0.2f));
        DrawRect(new Rect2(1, -8, 2, 2), new Color(1f, 0.4f, 0.2f));
    }
}

/// <summary>Orbiting Skull: circles the player, destroys enemy shots and bites foes it touches.</summary>
public partial class OrbitingSkull : Node2D
{
    public const float OrbitRadius = 42f;
    public float PhaseOffset;
    private float _angle;
    private readonly Dictionary<ulong, float> _cooldowns = new();

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool frozenHour = PlayerController.Instance?.Stats.HasSynergy("frozen_hour") == true && ItemEffects.HourglassActive;
        _angle += dt * 2.6f * (frozenHour ? 2f : 1f);   // Frozen Hour: spins twice as fast during the Hourglass
        Position = Vector2.FromAngle(_angle + PhaseOffset) * OrbitRadius;
        ZIndex = Position.Y > 0 ? 3 : -1;

        // Contact: block enemy projectiles, bite enemies (each at most every 0.4 s)
        foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.FoeShots))
            if (n is Node2D proj && proj.GlobalPosition.DistanceTo(GlobalPosition) < 12f)
            {
                if (proj is EnemyProjectile ep) ep.Despawn(); else proj.QueueFree();
            }
        var keys = new List<ulong>(_cooldowns.Keys);
        foreach (var k in keys) { _cooldowns[k] -= dt; if (_cooldowns[k] <= 0) _cooldowns.Remove(k); }
        var s = PlayerController.Instance?.Stats;
        foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Foes))
        {
            if (n is not BaseEnemy e || e.Dead || _cooldowns.ContainsKey(e.GetInstanceId())) continue;
            if (e.GlobalPosition.DistanceTo(GlobalPosition) > 20f) continue;
            _cooldowns[e.GetInstanceId()] = 0.4f;
            if (frozenHour) e.StatusManager?.ApplyEffect(StatusEffectType.Freeze, 1.2f, 0f);
            CombatPipeline.HitEnemy(e, new HitContext
            {
                Damage = s?.Damage ?? 3.5f, Source = HitSource.Proc, Direction = (e.GlobalPosition - GlobalPosition).Normalized(),
                Knockback = 140f, ProcCoefficient = 0.5f, ProcDepth = 1
            });
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var bone = new Color(0.92f, 0.89f, 0.80f);
        DrawCircle(new Vector2(0, -1), 6f, bone);
        DrawRect(new Rect2(-4, 3, 8, 4), bone);
        DrawRect(new Rect2(-3.5f, -2.5f, 2.5f, 3f), new Color(0.12f, 0.08f, 0.12f));
        DrawRect(new Rect2(1f, -2.5f, 2.5f, 3f), new Color(0.12f, 0.08f, 0.12f));
        DrawLine(new Vector2(-2, 5), new Vector2(-2, 7), new Color(0.4f, 0.35f, 0.3f), 1f);
        DrawLine(new Vector2(1, 5), new Vector2(1, 7), new Color(0.4f, 0.35f, 0.3f), 1f);
    }
}

/// <summary>Lantern Wisp: a floating light that follows the player.</summary>
public partial class LanternWisp : Node2D
{
    private float _t;
    public override void _Ready()
    {
        TopLevel = true;
        ZIndex = 4;
        if (GetParent() is Node2D p) GlobalPosition = p.GlobalPosition + new Vector2(24, -26);
        var light = RoomLighting.CreateLight(new Color(0.95f, 0.92f, 0.70f), 220f, 0.65f, shadows: false);
        AddChild(light);
        Modulate = RoomLighting.EmissiveBoost();
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (GetParent() is Node2D p)
            GlobalPosition = GlobalPosition.Lerp(p.GlobalPosition + new Vector2(24, -28 + Mathf.Sin(_t * 2.4f) * 4f), (float)delta * 4f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        float pulse = 0.8f + 0.2f * Mathf.Sin(_t * 5f);
        DrawCircle(Vector2.Zero, 7f * pulse, new Color(1f, 0.95f, 0.7f, 0.25f));
        DrawCircle(Vector2.Zero, 3.5f, new Color(1f, 0.98f, 0.85f));
    }
}

/// <summary>Moth-Eaten Glove (trinket): free pickups nearby drift toward the player.</summary>
public partial class PickupMagnet : Node
{
    public const float Radius = 170f, Pull = 160f;
    public override void _Process(double delta)
    {
        if (GetParent() is not Node2D p) return;
        foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Pickups))
        {
            // Hearts and coins/bombs/keys only (never pedestals or shop wares)
            if (n is ConsumablePickup c && c.Price > 0) continue;
            if (n is not (ConsumablePickup or HeartPickup) || n is not Node2D item) continue;
            Vector2 to = p.GlobalPosition - item.GlobalPosition;
            float d = to.Length();
            if (d >= Radius || d <= 6f) continue;
            var step = to / d * Pull * (float)delta;
            if (item is ConsumablePickup cp) cp.Nudge(step);
            else if (item is HeartPickup hp) hp.Nudge(step);
        }
    }
}

/// <summary>
/// Refreshes stat bonuses that depend on the moment (low health, coins held) a few times a second.
/// Always present on the player.
/// </summary>
public partial class LoadoutTicker : Node
{
    private float _t;
    private string _state = "";

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (_t < 0.2f) return;
        _t = 0f;
        var p = PlayerController.Instance;
        var s = p?.Stats;
        if (s == null) return;

        bool vigil = s.HasRelic("last_vigil") && s.CurrentHealth <= 2;
        int gildedSteps = 0;
        if (s.HasRelic("gilded_edge"))
        {
            int cap = s.HasSynergy("usurers_blade") ? 30 : 20;
            gildedSteps = Mathf.Min(cap, s.Coins / 5);
        }
        string state = $"{vigil}|{gildedSteps}";
        if (state == _state) return;
        _state = state;

        s.Block.RemoveFrom("cond:last_vigil");
        s.Block.RemoveFrom("cond:gilded_edge");
        if (vigil)
        {
            s.Block.Add(new StatMod(Stat.Damage, ModKind.PercentAdd, 0.30f, "cond:last_vigil"));
            s.Block.Add(new StatMod(Stat.MoveSpeed, ModKind.PercentAdd, 0.15f, "cond:last_vigil"));
        }
        if (gildedSteps > 0) s.Block.Add(new StatMod(Stat.Damage, ModKind.PercentAdd, gildedSteps * 0.015f, "cond:gilded_edge"));
        s.Recalculate();
        p.NotifyStatsChanged();
    }
}

/// <summary>An allied ghost that drifts to the nearest foe and chills it with touches (Lingering Shade,
/// Gravecall Horn). Fades after its lifetime.</summary>
public partial class AllyGhost : Node2D
{
    public float Lifetime = 3f;
    private float _t, _bite;

    public override void _Ready() { AddToGroup("ally_ghosts"); ZIndex = 4; Modulate = RoomLighting.EmissiveBoost(); }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt; _bite -= dt;
        if (_t >= Lifetime) { QueueFree(); return; }
        var target = ItemEffects.Nearest(GlobalPosition, 420f);
        if (target != null)
        {
            Vector2 to = target.GlobalPosition - GlobalPosition;
            GlobalPosition += to.Normalized() * Mathf.Min(150f * dt, to.Length());
            if (to.Length() < 18f && _bite <= 0f)
            {
                _bite = 0.4f;
                var s = PlayerController.Instance?.Stats;
                CombatPipeline.HitEnemy(target, new HitContext
                {
                    Damage = (s?.Damage ?? 3.5f) * 0.5f, Source = HitSource.Proc, Direction = to.Normalized(),
                    Knockback = 60f, ProcCoefficient = 0.25f, ProcDepth = 1
                });
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float fade = Mathf.Min(1f, (Lifetime - _t) / 0.5f) * 0.85f;
        float wob = Mathf.Sin(_t * 9f) * 1.5f;
        var c = new Color(0.72f, 0.80f, 1f, fade);
        DrawCircle(new Vector2(0, -3), 6f, c);
        DrawColoredPolygon(new[] { new Vector2(-6, -3), new Vector2(6, -3), new Vector2(4 + wob, 8), new Vector2(0, 5), new Vector2(-4 - wob, 8) }, c);
        DrawRect(new Rect2(-3, -5, 2, 2), new Color(0.1f, 0.1f, 0.2f, fade));
        DrawRect(new Rect2(1, -5, 2, 2), new Color(0.1f, 0.1f, 0.2f, fade));
    }
}

/// <summary>Grave Moth: flies to the nearest free pickup and carries it to the player.</summary>
public partial class GraveMoth : Node2D
{
    private float _t;
    private Node2D _target;

    public override void _Ready()
    {
        TopLevel = true;
        ZIndex = 5;
        if (GetParent() is Node2D p) GlobalPosition = p.GlobalPosition + new Vector2(-20, -30);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        if (GetParent() is not Node2D player) return;
        if (_target == null || !IsInstanceValid(_target) || _target.IsQueuedForDeletion()) _target = FindPickup(player);

        if (_target == null)
            GlobalPosition = GlobalPosition.Lerp(player.GlobalPosition + new Vector2(-20, -30 + Mathf.Sin(_t * 3f) * 4f), dt * 4f);
        else
        {
            Vector2 to = _target.GlobalPosition - GlobalPosition;
            if (to.Length() > 10f) GlobalPosition += to.Normalized() * 230f * dt;
            else
            {
                // Carry it home
                Vector2 home = player.GlobalPosition - _target.GlobalPosition;
                var step = home.Normalized() * Mathf.Min(170f * dt, home.Length());
                if (_target is ConsumablePickup cp) cp.Nudge(step);
                else if (_target is HeartPickup hp) hp.Nudge(step);
                GlobalPosition = _target.GlobalPosition + new Vector2(0, -8);
            }
        }
        QueueRedraw();
    }

    private Node2D FindPickup(Node2D player)
    {
        Node2D best = null;
        float bestD = 420f * 420f;
        foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Pickups))
        {
            if (n is ConsumablePickup c && c.Price > 0) continue;
            if (n is not (ConsumablePickup or HeartPickup) || n is not Node2D item) continue;
            float d = item.GlobalPosition.DistanceSquaredTo(player.GlobalPosition);
            if (d < bestD && d > 30f * 30f) { bestD = d; best = item; }
        }
        return best;
    }

    public override void _Draw()
    {
        float flap = 3f + Mathf.Sin(_t * 18f) * 2f;
        var wing = new Color(0.93f, 0.90f, 0.78f, 0.95f);
        DrawColoredPolygon(new[] { new Vector2(0, 0), new Vector2(-flap - 3, -5), new Vector2(-2, 3) }, wing);
        DrawColoredPolygon(new[] { new Vector2(0, 0), new Vector2(flap + 3, -5), new Vector2(2, 3) }, wing);
        DrawLine(new Vector2(0, -3), new Vector2(0, 4), new Color(0.3f, 0.25f, 0.2f), 2f);
    }
}

/// <summary>Spectral Blade: a ghost sword circling wide that slashes foes near it.</summary>
public partial class SpectralBlade : Node2D
{
    public const float OrbitRadius = 60f;
    private float _angle, _cooldown;

    public override void _Ready() { Modulate = RoomLighting.EmissiveBoost(); }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _angle -= dt * 1.8f;
        _cooldown -= dt;
        Position = Vector2.FromAngle(_angle) * OrbitRadius;
        Rotation = _angle + Mathf.Pi / 2f;
        ZIndex = Position.Y > 0 ? 3 : -1;
        if (_cooldown <= 0f)
        {
            var s = PlayerController.Instance?.Stats;
            bool hitAny = false;
            foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Foes))
            {
                if (n is not BaseEnemy e || e.Dead || e.GlobalPosition.DistanceTo(GlobalPosition) > 32f) continue;
                hitAny = true;
                CombatPipeline.HitEnemy(e, new HitContext
                {
                    Damage = (s?.Damage ?? 3.5f) * 0.8f, Source = HitSource.Proc, Direction = (e.GlobalPosition - GlobalPosition).Normalized(),
                    Knockback = 120f, ProcCoefficient = 0.5f, ProcDepth = 1
                });
            }
            if (hitAny) _cooldown = 0.6f;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var blade = new Color(0.60f, 0.92f, 1f, 0.85f);
        DrawColoredPolygon(new[] { new Vector2(0, -14), new Vector2(3, -3), new Vector2(0, 6), new Vector2(-3, -3) }, blade);
        DrawLine(new Vector2(-5, 6), new Vector2(5, 6), new Color(0.85f, 0.95f, 1f, 0.9f), 2f);
        DrawLine(new Vector2(0, 6), new Vector2(0, 11), new Color(0.45f, 0.55f, 0.75f, 0.9f), 2f);
    }
}

/// <summary>Stormcantor's static dash: foes the dash passes through are stunned.</summary>
public partial class StaticDashField : Node2D
{
    private float _t;
    private readonly HashSet<ulong> _hit = new();

    public override void _Process(double delta)
    {
        _t += (float)delta;
        if (GetParent() is Node2D p)
        {
            foreach (Node n in GetTree().GetNodesInGroup(Systems.Names.Foes))
            {
                if (n is not BaseEnemy e || e.Dead || _hit.Contains(e.GetInstanceId())) continue;
                if (e.GlobalPosition.DistanceTo(p.GlobalPosition) > 30f) continue;
                _hit.Add(e.GetInstanceId());
                e.StatusManager?.ApplyEffect(StatusEffectType.Freeze, 0.8f, 0f);
                GetTree().CurrentScene?.AddChild(new LightningBolt(p.GlobalPosition, e.GlobalPosition));
            }
        }
        if (_t >= (float)PlayerController.DashDuration + 0.05f) QueueFree();
    }
}
