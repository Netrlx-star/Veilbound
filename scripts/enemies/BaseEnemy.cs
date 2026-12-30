using Godot;

namespace Veilbound.Enemies;

public enum ChampionType
{
    None,
    Crimson, // +60% HP, deals 2 damage, drops guaranteed Red Heart
    Zephyr,  // +40% Speed, agile pursuit, drops guaranteed Coin
    Plague,  // Leaves a poison cloud, drops guaranteed Bomb
    Volatile // Its body swells, then bursts into 6 projectiles, drops guaranteed Key
}

/// <summary>
/// Base class for all enemies. Provides health, damage, knockback,
/// and death handling. Specific enemy types inherit from this.
/// Supports randomized Champion variants (Crimson, Zephyr, Plague, Volatile).
/// </summary>
public partial class BaseEnemy : CharacterBody2D
{
    // ── Stats ──
    [Export] public float MaxHealth { get; set; } = 10.0f;
    [Export] public float ContactDamage { get; set; } = 1.0f;
    [Export] public float MoveSpeed { get; set; } = 80.0f;
    public ChampionType Champion { get; set; } = ChampionType.None;
    public ChampionType SecondaryChampion { get; set; } = ChampionType.None;
    public bool ForceChampion { get; set; } = false;
    /// <summary>
    /// Called up by a boss during its fight (set before adding it to the scene). It is never a champion,
    /// drops nothing and is not counted as a kill, so a boss's brood can't be farmed for score, healing
    /// or loot.
    /// </summary>
    public bool IsSummon { get; set; } = false;
    /// <summary>Set by the room before adding the enemy to the scene: champion, start values and drop come
    /// from it, so the same run seed gives the same enemy. 0: not seeded.</summary>
    public ulong SpawnSeed { get; set; } = 0;
    private System.Random _dice;
    /// <summary>This foe's own dice for how it moves and when it shoots. Never Godot's global ones: decoration rolls those too, so other art would mean other fights.</summary>
    protected double Roll(double from, double to) => from + _dice.NextDouble() * (to - from);
    /// <summary>Seconds in which its touch doesn't hurt yet. The room sets it: enemies stand anywhere when the hero comes in.</summary>
    public float HarmlessFor { get; set; }
    /// <summary>The enemy's own generator. Only valid during _Ready (use it in EnemyReady).</summary>
    protected RandomNumberGenerator SpawnRng { get; private set; }
    private float _dropRoll, _coinRoll;
    public int SpawnFloor { get; set; } = 0;
    public Systems.DifficultyMode? SpawnDifficulty { get; set; } = null;
    public Color BaseSpriteTint { get; private set; } = Colors.White;
    public bool IsScaled { get; private set; } = false;

    protected int EffectiveFloor => SpawnFloor > 0 ? SpawnFloor : Systems.DifficultyScaler.CurrentFloor;
    protected Systems.DifficultyMode EffectiveDifficulty => SpawnDifficulty ?? Systems.DifficultyScaler.CurrentMode;

    protected float CurrentHealth;
    protected bool IsDead = false;
    /// <summary>True once the enemy has died (the corpse may still be fading out).</summary>
    public bool Dead => IsDead;
    /// <summary>Current health (read-only; for UI, items and tests).</summary>
    public float Health => CurrentHealth;

    /// <summary>A target that lasts (debug/test helper).</summary>
    public void DebugSetHealth(float hp) => MaxHealth = CurrentHealth = hp;
    private bool _championRolled = false;

    // ── Knockback ──
    private Vector2 _knockbackVelocity = Vector2.Zero;
    private const float KnockbackFriction = 600.0f;

    // ── References ──
    protected Sprite2D Sprite;
    protected CollisionShape2D CollisionShape;
    public StatusEffectManager StatusManager { get; private set; }

    // ── Pack art (optional) ──
    /// <summary>Art manifest id for this enemy type ("enemy_slime", ...); null = procedural art only.</summary>
    protected virtual string ArtActorId => null;
    private Systems.ActorVisual _visual;
    private Systems.BodyMotion _motion;   // bosses have none: their rigs move the picture
    private bool _arrived;
    private Vector2 _walk;
    private float _dustTimer;
    /// <summary>The way an enemy appears: high and narrow, then normal. It is dangerous and fully visible from the first frame.</summary>
    private const float ArriveTime = 0.2f;

    /// <summary>What the player sees of this enemy: the pack art, or the drawn sprite without it.</summary>
    protected Node2D Picture => _visual != null ? _visual : Sprite;
    /// <summary>How far the picture leans into its walk, in degrees, and how high it hovers, in units.</summary>
    protected virtual float Lean => 0f;
    protected virtual float Hover => 0f;
    /// <summary>Seconds between two puffs of dust while it walks; 0: none.</summary>
    protected virtual float DustEvery => 0f;
    /// <summary>Where the feet stand.</summary>
    public Vector2 Feet => GlobalPosition + new Vector2(0f, HalfWidth * 1.3f * Scale.Y);

    protected void KickDust(Vector2 way, int puffs) => Systems.GameEvents.RaiseDustKicked(Feet, way, puffs);
    private Node2D _artTarget;

    /// <summary>True when animated pack art replaced the procedural sprite (debug/test helper).</summary>
    public bool HasAnimatedArt => _visual != null;

    /// <summary>Animation currently playing on the pack art, or "" (debug/test helper).</summary>
    public string CurrentArtAnimation => _visual?.Animation.ToString() ?? "";

    /// <summary>Current value of an art shader parameter such as "flash" or "dissolve", -1 without art (debug/test helper).</summary>
    public float ArtShaderValue(string name) => _visual?.ShaderValue(name) ?? -1.0f;

    // ── Signals ──
    [Signal] public delegate void EnemyDiedEventHandler();

    /// <summary>Physics layer 8: invisible blocks in door gaps that only enemies collide with.</summary>
    public const uint EnemyBarrierLayer = 1u << 7;

    public override void _Ready()
    {
        AddToGroup("enemies");
        // Godot's default is for platform games: a corner touched from above counts as floor, and the body stops on it
        if (this is not Bosses.BossBase) MotionMode = MotionModeEnum.Floating;
        CollisionMask |= EnemyBarrierLayer; // enemies can't leave the room through an open doorway

        Sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        CollisionShape = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");

        AttachPackArt();
        if (this is not Bosses.BossBase)
        {
            _motion = new Systems.BodyMotion(Sprite, _visual);
            _motion.Spring(new Vector2(0.8f, 1.2f), ArriveTime);
        }

        using var rng = new RandomNumberGenerator { Seed = SpawnSeed != 0 ? SpawnSeed : GD.Randi() };
        _dice = new System.Random((int)(rng.Seed ^ (rng.Seed >> 32)));
        SpawnRng = rng;
        _dropRoll = rng.Randf();

        // 1. Subclass sets baseline enemy stats first so Champions & Scaling never get overwritten
        EnemyReady();
        CurrentHealth = MaxHealth;

        int floor = EffectiveFloor;
        var mode = EffectiveDifficulty;

        // 2. Champion & Elite dual-modifier roll (excluding bosses)
        if (!(this is Bosses.BossBase) && !IsSummon && !_championRolled)
        {
            if (Champion != ChampionType.None)
            {
                ApplyChampionVariant(Champion, SecondaryChampion);
            }
            else if (ForceChampion || rng.Randf() < Systems.DifficultyScaler.GetChampionChance(floor, mode))
            {
                var champions = new ChampionType[] {
                    ChampionType.Crimson,
                    ChampionType.Zephyr,
                    ChampionType.Plague,
                    ChampionType.Volatile
                };
                var primary = champions[rng.RandiRange(0, champions.Length - 1)];
                var secondary = ChampionType.None;

                if (rng.Randf() < Systems.DifficultyScaler.GetEliteDualModChance(floor, mode))
                {
                    var secondPool = new ChampionType[champions.Length - 1];
                    int idx = 0;
                    foreach (var c in champions)
                    {
                        if (c != primary) secondPool[idx++] = c;
                    }
                    secondary = secondPool[rng.RandiRange(0, secondPool.Length - 1)];
                }

                ApplyChampionVariant(primary, secondary);
            }
        }

        // 3. Apply hybrid floor + difficulty multipliers cleanly after Champion boosts
        ApplyFloorScaling(floor, mode);

        // 4. Create StatusManager last so it caches the final scaled MoveSpeed
        StatusManager = new StatusEffectManager();
        AddChild(StatusManager);
        if (Sprite != null) _restScale = Sprite.Scale;
        _coinRoll = rng.Randf();
        SpawnRng = null;
    }

    /// <summary>
    /// Puts animated pack art under the procedural sprite when it is installed, and resizes the
    /// circle hitbox to the art's body (manifest "hitboxRadius"). Without the art nothing changes.
    /// </summary>
    private void AttachPackArt()
    {
        _visual = Systems.ActorVisual.TryAttach(Sprite, ArtActorId);
        if (_visual == null) return;

        float radius = Systems.ArtLibrary.GetActor(ArtActorId)?.HitboxRadius ?? 0.0f;
        if (radius > 0.0f && CollisionShape?.Shape is CircleShape2D)
        {
            // New shape per enemy: the scene's shape resource is shared by every instance
            CollisionShape.Shape = new CircleShape2D { Radius = radius };
        }
    }

    /// <summary>The picture jumps back from a shot.</summary>
    protected void Recoil(Vector2 offset) => _motion?.Recoil(offset);
    /// <summary>The picture goes to a shape and keeps it, or springs back from one.</summary>
    protected void SquashTo(float size, float time) => _motion?.SquashTo(Vector2.One * size, time);
    protected void Spring(float size, float time) => _motion?.Spring(Vector2.One * size, time);

    /// <summary>What the picture shows (debug/test helper).</summary>
    public Godot.Collections.Dictionary DebugPicture() => new()
    {
        ["anim"] = CurrentArtAnimation, ["column"] = _visual?.DebugColumn ?? -1, ["one_shot"] = _visual?.IsPlayingOneShot == true,
        ["offset"] = _visual?.Position ?? Sprite?.Offset ?? Vector2.Zero, ["scale"] = _visual?.Scale ?? Sprite?.Scale ?? Vector2.One,
        ["tilt"] = Mathf.RadToDeg(_visual?.Rotation ?? 0f), ["glow"] = Picture?.SelfModulate ?? Colors.White, ["old_sprite"] = _visual != null && Sprite.SelfModulate.A > 0f
    };

    /// <summary>Plays the art's attack animation toward a direction (no-op without pack art).</summary>
    protected void PlayArtAttack(Vector2 direction, string state = "attack")
    {
        EndHold();   // an attack never waits for the victim's hold
        _visual?.PlayOneShot(state, direction);
    }

    /// <summary>The colour goes to what the player sees: the drawn sprite is hidden under the pack art.</summary>
    protected void Glow(Color colour, double time)
    {
        if (Picture == null) return;
        _glowTween?.Kill();
        _glowTween = CreateTween();
        _glowTween.TweenProperty(Picture, "self_modulate", colour, time);
    }
    private Tween _glowTween;

    public void ApplyChampionVariant(ChampionType type, ChampionType secondary = ChampionType.None)
    {
        Champion = type;
        SecondaryChampion = (secondary != type) ? secondary : ChampionType.None;
        _championRolled = true;

        ApplyChampionTrait(Champion, isPrimary: true);

        if (SecondaryChampion != ChampionType.None)
        {
            ApplyChampionTrait(SecondaryChampion, isPrimary: false);
            Scale = new Vector2(1.22f, 1.22f);
            BaseSpriteTint = new Color(0.96f, 0.55f, 1.0f); // Arcane Elite aura tint
            if (Sprite != null) Sprite.Modulate = BaseSpriteTint;

            var eliteBadge = new Label
            {
                Text = "★ ELITE",
                HorizontalAlignment = HorizontalAlignment.Center,
                Position = new Vector2(-36, -34),
                Size = new Vector2(72, 16),
                ZIndex = 22
            };
            eliteBadge.AddThemeFontSizeOverride("font_size", 9);
            eliteBadge.AddThemeColorOverride("font_color", new Color(1.0f, 0.85f, 0.30f));
            eliteBadge.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
            eliteBadge.AddThemeConstantOverride("shadow_offset_x", 1);
            eliteBadge.AddThemeConstantOverride("shadow_offset_y", 1);
            AddChild(eliteBadge);
        }
    }

    /// <summary>Makes an ordinary foe that is already in the room a champion that leaves nothing. It is as strong as one that came as a champion.</summary>
    public void BecomeChampion(ChampionType type)
    {
        LeavesNothing = true;
        ContactDamage = _contactBefore;   // a champion's bonus counts before the floor's
        ApplyChampionVariant(type);
        ContactDamage = Systems.DifficultyScaler.ScaleIntegerDamage(ContactDamage, EffectiveFloor, EffectiveDifficulty);
    }
    private float _contactBefore;

    private void ApplyChampionTrait(ChampionType trait, bool isPrimary)
    {
        switch (trait)
        {
            case ChampionType.Crimson:
                MaxHealth *= isPrimary ? 1.6f : 1.3f;
                CurrentHealth = MaxHealth;
                ContactDamage = Mathf.Max(ContactDamage + 1.0f, 2.0f);
                if (isPrimary)
                {
                    Scale = new Vector2(1.25f, 1.25f);
                    BaseSpriteTint = new Color(1.0f, 0.25f, 0.25f);
                }
                break;

            case ChampionType.Zephyr:
                MoveSpeed *= isPrimary ? 1.4f : 1.25f;
                if (isPrimary)
                {
                    Scale = new Vector2(0.9f, 0.9f);
                    BaseSpriteTint = new Color(1.0f, 0.95f, 0.25f);
                }
                break;

            case ChampionType.Plague:
                MaxHealth *= 1.2f;
                CurrentHealth = MaxHealth;
                if (isPrimary) BaseSpriteTint = new Color(0.35f, 1.0f, 0.35f);
                break;

            case ChampionType.Volatile:
                MaxHealth *= 1.2f;
                CurrentHealth = MaxHealth;
                if (isPrimary) BaseSpriteTint = new Color(1.0f, 0.55f, 0.15f);
                break;
        }

        if (isPrimary && Sprite != null)
        {
            Sprite.Modulate = BaseSpriteTint;
        }
        StatusManager?.RefreshBaseSpeed(MoveSpeed);
    }

    // ── Around a stone ──
    private const float GiveUpAfter = 0.5f, LongestWay = 600f, LostStone = 40f;   // seconds, pixels, pixels
    private KinematicCollision2D _touch;
    private float _pressing, _stuckDistance, _walked, _sinceTurn;
    private Vector2 _along, _intoStone, _walkedFrom, _stuckAt;   // _along zero: straight at the target
    private bool _holdsStone, _otherWay;

    /// <summary>The stone or pot in the way when this foe goes that far, or null.</summary>
    private Environments.RoomObstacle StoneAhead(Vector2 motion)
    {
        _touch ??= new KinematicCollision2D();
        return TestMove(GlobalTransform, motion, _touch) ? _touch.GetCollider() as Environments.RoomObstacle : null;
    }

    /// <summary>
    /// The direction to a target. Foes have no path finding: one that presses against a stone without getting anywhere for `patience`
    /// seconds keeps a hand on it and walks around its corners, until the way is free and it is nearer to the target than where it was
    /// stuck. Without this a hero behind any stone is safe.
    /// </summary>
    protected Vector2 Toward(Vector2 target, double delta, float patience = GiveUpAfter)
    {
        Vector2 want = GlobalPosition.DirectionTo(target);
        return _along != Vector2.Zero && KeepWalkingAround(want, target) ? _along
            : StartWalkingAround(want, target, delta, patience) ? _along : want;
    }

    private bool StartWalkingAround(Vector2 want, Vector2 target, double delta, float patience)
    {
        if (StoneAhead(want * 6f) == null) { _pressing = 0f; return false; }
        Vector2 normal = _touch.GetNormal();
        if (want.Slide(normal).Length() > 0.5f) { _pressing = 0f; return false; }   // it slides on by itself
        _pressing += (float)delta;
        if (_pressing < patience) return false;

        // Stones stand in rows with small gaps: along the row, not along the corner it touches
        bool upright = Mathf.Abs(normal.X) > Mathf.Abs(normal.Y);
        _intoStone = upright ? new Vector2(-Mathf.Sign(normal.X), 0) : new Vector2(0, -Mathf.Sign(normal.Y));
        Vector2 side = upright ? Vector2.Down : Vector2.Right;
        float lean = want.Dot(side);
        _along = Mathf.Abs(lean) > 0.05f ? side * Mathf.Sign(lean) : GetIndex() % 2 == 0 ? side : -side;
        if (_otherWay) _along = -_along;
        _stuckDistance = GlobalPosition.DistanceTo(target);
        _walkedFrom = _stuckAt = GlobalPosition;
        _walked = _sinceTurn = _pressing = 0f;
        _holdsStone = true;
        return true;
    }

    private bool KeepWalkingAround(Vector2 want, Vector2 target)
    {
        float step = GlobalPosition.DistanceTo(_walkedFrom);
        _walkedFrom = GlobalPosition;
        _walked += step;
        _sinceTurn += step;
        bool beside = StoneAhead(_intoStone * 20f) != null;   // as wide as itself, or it would turn into the corner
        _holdsStone |= beside;

        float toBeat = Mathf.Max(_stuckDistance, _stuckAt.DistanceTo(target));   // the target may have stepped back since
        bool free = GlobalPosition.DistanceTo(target) < toBeat - 4f && StoneAhead(want * 20f) == null;
        bool lost = !_holdsStone && _sinceTurn > LostStone;   // a hop went far past the corner, or the pot is broken
        if (_walked > LongestWay) _otherWay = !_otherWay;
        if (free || lost || _walked > LongestWay) { _along = Vector2.Zero; return false; }

        if (!beside && _holdsStone)
        {
            (_along, _intoStone) = (_intoStone, -_along);   // around the corner
            _holdsStone = false;
            _sinceTurn = 0f;
        }
        // Only what faces it is a wall: in the gap between two stones it also touches the corner of the next one
        else if (TestMove(GlobalTransform, _along * 6f, _touch) && _touch.GetNormal().Dot(_along) < -0.7f) _along = -_along;
        return true;
    }

    /// <summary>
    /// Applies floor + difficulty multipliers cleanly once after enemy initialization.
    /// </summary>
    public void ApplyFloorScaling(int floor, Systems.DifficultyMode mode)
    {
        if (IsScaled) return;
        IsScaled = true;

        float hpMult = this is Bosses.BossBase
            ? Systems.DifficultyScaler.GetBossHpMultiplier(floor, mode)
            : Systems.DifficultyScaler.GetEnemyHpMultiplier(floor, mode);

        MaxHealth *= hpMult;
        CurrentHealth = MaxHealth;
        MoveSpeed *= Systems.DifficultyScaler.GetEnemySpeedMultiplier(floor, mode);
        _contactBefore = ContactDamage;
        ContactDamage = Systems.DifficultyScaler.ScaleIntegerDamage(ContactDamage, floor, mode);

        StatusManager?.RefreshBaseSpeed(MoveSpeed);
        OnDifficultyScaled(floor, mode);
    }

    /// <summary>
    /// Override in subclasses that adjust cadence, attack tiers, or projectile properties on scaling.
    /// </summary>
    protected virtual void OnDifficultyScaled(int floor, Systems.DifficultyMode mode) { }

    /// <summary>
    /// Override in subclasses for specific enemy initialization.
    /// </summary>
    protected virtual void EnemyReady() { }

    public override void _PhysicsProcess(double delta)
    {
        if (IsDead) return;

        // Apply knockback
        if (_knockbackVelocity.Length() > 10.0f)
        {
            _knockbackVelocity = _knockbackVelocity.MoveToward(Vector2.Zero, KnockbackFriction * (float)delta);
        }
        else
        {
            _knockbackVelocity = Vector2.Zero;
        }

        bool frozen = StopsWhenFrozen && StatusManager?.HasEffect(StatusEffectType.Freeze) == true;
        if (frozen && !_wasFrozen) OnFrozen();
        _wasFrozen = frozen;
        if (CanAct && !frozen) EnemyPhysicsProcess(delta);
        else Velocity = Vector2.Zero;

        // Combine movement velocity with knockback
        Vector2 own = Velocity;
        Velocity += _knockbackVelocity;
        MoveAndSlide();
        // Only its own steps: a wall may have taken the push out of Velocity already
        _walk = _knockbackVelocity == Vector2.Zero ? Velocity : own;

        // Contact damage with player
        if (HarmlessFor > 0f) HarmlessFor -= (float)delta;
        else CheckPlayerContact();

        MovePicture((float)delta);
        UpdateArtMotion();
    }

    /// <summary>Lean, hover and dust. A frozen or held enemy stays as it is.</summary>
    private void MovePicture(float delta)
    {
        if (_motion == null) return;
        if (!_arrived)
        {
            _arrived = true;
            KickDust(Vector2.Zero, 6);
        }
        if (_holdTween?.IsRunning() == true || StatusManager?.HasEffect(StatusEffectType.Freeze) == true) return;

        Vector2 walk = _walk;
        _motion.Move(delta, Mathf.DegToRad(Lean) * Mathf.Clamp(walk.X / Mathf.Max(1f, MoveSpeed), -1f, 1f), Hover);

        if (DustEvery <= 0f || walk.LengthSquared() < 400f) return;
        _dustTimer += delta;
        if (_dustTimer < DustEvery) return;
        _dustTimer = 0f;
        KickDust(-walk, Systems.HitEffects.StepPuffs);
    }

    /// <summary>Pack art faces the player (falls back to the movement direction) and walks/idles.</summary>
    private void UpdateArtMotion()
    {
        if (_visual == null) return;

        _artTarget ??= GetTree().GetFirstNodeInGroup(Systems.Names.Player) as Node2D;
        Vector2 facing = _artTarget != null && GodotObject.IsInstanceValid(_artTarget)
            ? _artTarget.GlobalPosition - GlobalPosition
            : Velocity;
        _visual.SetMotion(_walk, facing);
    }

    /// <summary>Contact damage. Items can change it (Ember Covenant) and strike back (Bramble Mail).</summary>
    /// <summary>What the end screen says when this enemy's touch killed the hero.</summary>
    protected virtual Player.HurtCause TouchCause => Player.HurtCause.Unknown;

    protected void TouchPlayer(Player.PlayerController player)
    {
        player.HurtBy(TouchDamage, TouchCause);
        Items.ItemEffects.OnEnemyContact(this);
    }

    /// <summary>Its body is part of an attack it announced: a rush, a leap.</summary>
    protected virtual bool AnnouncedTouch => false;

    /// <summary>What its shot costs, in half hearts; 0 for a foe that doesn't shoot.</summary>
    public virtual int ShotDamage => 0;

    /// <summary>What touching it costs now, in half hearts.</summary>
    public int TouchDamage
    {
        get
        {
            int touch = (int)ContactDamage;
            if (AnnouncedTouch) touch = Systems.DifficultyScaler.AnnouncedDamage(touch, EffectiveDifficulty);
            return Mathf.Max(1, (int)(touch * Items.ItemEffects.ContactDamageMultiplier(this)));
        }
    }

    /// <summary>Test helper: what items do when this enemy touches the player, without the damage.</summary>
    public void DebugTouchItems() => Items.ItemEffects.OnEnemyContact(this);

    private void CheckPlayerContact()
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var collision = GetSlideCollision(i);
            if (collision.GetCollider() is Player.PlayerController player)
            {
                TouchPlayer(player);

                // Melee lunge animation on contact (don't restart it every physics frame)
                if (_visual != null && !_visual.IsPlayingOneShot)
                    PlayArtAttack(player.GlobalPosition - GlobalPosition);
            }
        }
    }

    /// <summary>
    /// Override in subclasses for specific enemy movement/behavior.
    /// Set Velocity in this method (before knockback is added).
    /// </summary>
    protected virtual void EnemyPhysicsProcess(double delta) { }

    // ══════════════════════════════════════════════
    //  DAMAGE
    // ══════════════════════════════════════════════

    /// <summary>The element of the hit being dealt right now: its effect replaces the plain sparks (set by CombatPipeline, read by the Rupture).</summary>
    public Systems.HeroElement HitElement { get; set; }

    /// <summary>
    /// Every hit on an enemy ends here. Returns the damage really dealt: a boss's guard, openings and phase lock
    /// change it, and whoever draws their own number must show that one.
    /// </summary>
    public float TakeHit(float damage, Systems.HitInfo hit)
    {
        if (IsDead) return 0f;
        if (IsInvulnerable) { OnHitWhileInvulnerable(); return 0f; }
        damage = ModifyIncomingDamage(damage);
        if (damage <= 0f) return 0f;

        CurrentHealth -= damage;
        DebugHitWeights.Add((int)hit.Weight);
        bool killed = CurrentHealth <= 0f, heavy = hit.Weight == Systems.HitWeight.Heavy;
        if (killed || hit.Weight != Systems.HitWeight.Tick) LastBlow = hit.Direction.Normalized();

        if (hit.ShowNumber && ShowsDamageNumbers)
            UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition, damage, heavy ? UI.NumberKind.Heavy : UI.NumberKind.Normal);

        // A boss's death has its own sound
        Systems.AudioManager.Instance?.PlayHit(hit.Weight, Material, killed && HitstopOnHit, dull: Braces && !killed);

        // Burn and poison only hurt: a foe that burns must not make the game stutter
        if (hit.Weight != Systems.HitWeight.Tick)
        {
            // Bosses never pause on hits (they freeze on big moments instead)
            if (HitstopOnHit) Systems.HitstopManager.Hit(this, Systems.HitWeights.Pause(hit, killed));
            Systems.CameraShaker.Kick(hit.Direction, KickFor(hit.Weight));
            FlashHit(heavy);
        }
        Systems.GameEvents.RaiseHitLanded(this, hit, damage, killed);

        if (killed)
        {
            EndHold();
            Die();
        }
        else if (hit.Weight != Systems.HitWeight.Tick && !WindingUp)
        {
            _visual?.PlayOneShot("hurt");
            if (HitstopOnHit) Hold(hit.Weight, hit.Direction.Normalized());
        }
        return damage;
    }

    /// <summary>A plain light hit, for tests (the game states a weight and calls <see cref="TakeHit"/>).</summary>
    public float TakeDamage(float damage, bool spawnFct = true) => TakeHit(damage, new(Systems.HitWeight.Light, Systems.DamageSource.None, ShowNumber: spawnFct));

    /// <summary>A hit of a given weight, from a blade or not. It flashes fully, however soon it follows another (debug/test helper).</summary>
    public float DebugTakeHit(float damage, int weight, bool blade)
    {
        _fullFlashAfter = 0;
        return TakeHit(damage, new((Systems.HitWeight)weight, Systems.DamageSource.None, Vector2.Right, Source: blade ? Player.HitSource.Blade : Player.HitSource.Tear));
    }
    /// <summary>The weights of the hits taken so far (debug/test helper).</summary>
    public Godot.Collections.Array<int> DebugHitWeights { get; } = new();
    public void DebugClearHits() => DebugHitWeights.Clear();

    // ── The victim's hold: its picture stops for a moment and jumps along the blow; body and attack go on ──

    /// <summary>The way of the last hit (not of a burn or poison tick): the Rupture it sets off goes the same way.</summary>
    public Vector2 LastBlow { get; private set; }
    private Tween _holdTween;
    private Systems.HitWeight _holdWeight;
    private float _holdGone;   // how long the hold had run when a stronger hit lengthened it

    private void Hold(Systems.HitWeight weight, Vector2 way)
    {
        // Holds never add up: only a stronger hit lengthens one, to its own total
        if (_holdTween?.IsRunning() == true)
        {
            if (weight <= _holdWeight) return;
            _holdGone += (float)_holdTween.GetTotalElapsedTime();
        }
        else _holdGone = 0f;
        _holdTween?.Kill();
        _holdWeight = weight;
        float total = weight switch { Systems.HitWeight.Heavy => 0.100f, Systems.HitWeight.Medium => 0.070f, _ => 0.050f };
        float third = Mathf.Max(0.01f, total - _holdGone) / 3f;
        _visual?.Hold(true);
        Jump(way * 4f);
        _holdTween = CreateTween();
        _holdTween.TweenInterval(third);
        _holdTween.TweenCallback(Callable.From(() => Jump(way * 2f)));
        _holdTween.TweenInterval(third);
        _holdTween.TweenCallback(Callable.From(() => Jump(Vector2.Zero)));
        _holdTween.TweenInterval(third);
        _holdTween.TweenCallback(Callable.From(EndHold));
    }

    private void EndHold()
    {
        _holdTween?.Kill();
        _visual?.Hold(false);
        Jump(Vector2.Zero);
    }

    private void Jump(Vector2 offset) => _motion?.Jump(offset);

    /// <summary>How far the picture has jumped, and whether its hold runs (debug/test helpers).</summary>
    public Vector2 DebugJump => _motion?.Jumped ?? Vector2.Zero;
    public bool DebugHeld => _holdTween?.IsRunning() == true;

    /// <summary>Where a power's name stands: over the figure, so it doesn't hide what the power looks like.</summary>
    public Vector2 OverHead => GlobalPosition + new Vector2(0f, -HalfWidth - 32f);

    /// <summary>Half the width of its body.</summary>
    public float HalfWidth => CollisionShape?.Shape?.GetRect().Size.X / 2f ?? 12f;

    /// <summary>The colour it has when nothing flashes: a status, else the champion's tint.</summary>
    private Color RestColour => StatusManager?.Tint ?? BaseSpriteTint;

    /// <summary>A status began or ended. A running flash ends in the new colour by itself.</summary>
    public void RefreshTint()
    {
        if (Sprite != null && _tintFlash?.IsRunning() != true) Sprite.Modulate = RestColour;
    }

    /// <summary>Physics frames between two full flashes of one foe: at most three a second (WCAG 2.2). Hits in between only shimmer.</summary>
    public const ulong FlashPause = 21;
    /// <summary>A foe that stands firm takes every flash in the same place, so it rests longer: two a second.</summary>
    private ulong FlashRest => Braces ? 30ul : FlashPause;
    private const float ShimmerShare = 0.2f;
    /// <summary>Physics frames a full flash is seen (0.14 s).</summary>
    private const ulong FlashFrames = 9;
    private ulong _fullFlashAfter;
    /// <summary>Whether the last hit was allowed the full flash: its mark and its pieces follow the same pause.</summary>
    public bool FlashedFully { get; private set; } = true;

    private void FlashHit(bool heavy)
    {
        ulong now = Engine.GetPhysicsFrames();
        FlashedFully = now >= _fullFlashAfter;
        // Two shots together, or a power set off by the hit itself: the shimmer must not wipe out the flash that still runs
        bool keep = !FlashedFully && now + FlashRest < _fullFlashAfter + FlashFrames;
        if (FlashedFully) _fullFlashAfter = now + FlashRest;
        float share = FlashedFully ? 1f : ShimmerShare;
        if (!keep) _visual?.Flash((heavy ? 1.0f : 0.85f) * share);
        if (Sprite == null) return;
        float strength = share * Systems.SettingsManager.FlashStrength;   // 0: stays in its own colour (pieces and squash still show the hit)

        // Bosses flash through their shader (crisp, and their attack tweens own Sprite.Scale)
        if (UsesShaderHitFlash && Sprite.Material is ShaderMaterial bossMat)
        {
            float flash = (heavy ? 1.0f : 0.8f) * strength;
            if (keep || flash <= 0f || ShowingCueFlash) return;
            _shaderFlashTween?.Kill();
            bossMat.SetShaderParameter("flash", flash);
            _shaderFlashTween = CreateTween();
            _shaderFlashTween.TweenMethod(Callable.From<float>(v => bossMat.SetShaderParameter(Systems.Names.Flash, v)), flash, 0.0f, 0.12);
            return;
        }

        // White, then back to the resting colour of that moment
        if (!keep)
        {
            _tintFlash?.Kill();
            _tintFlash = CreateTween();
            var white = new Color(2.5f, 2.5f, 2.5f);
            _tintFlash.TweenMethod(Callable.From<float>(v => Sprite.Modulate = RestColour.Lerp(white, v)), strength, 0.0f, 0.14);
        }

        // Always back to the resting scale: hits in quick succession must not add up
        _stretchTween?.Kill();
        _stretchTween = CreateTween();
        _stretchTween.TweenProperty(Sprite, "scale", new Vector2(_restScale.X * 1.25f, _restScale.Y * 0.80f), 0.03);
        _stretchTween.TweenProperty(Sprite, "scale", _restScale, 0.14)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// Called by the Bladesmith's sword slash right before it deals damage.
    /// Bosses can override it for parry mechanics (e.g. the Veil Sovereign's stagger).
    /// </summary>
    public virtual void OnMeleeHit(Vector2 slashDirection) { }

    /// <summary>
    /// Apply knockback force to this enemy.
    /// </summary>
    public void ApplyKnockback(Vector2 direction, float force)
    {
        _knockbackVelocity = direction.Normalized() * force * (1f - Mathf.Clamp(KnockbackResist, 0f, 1f));
        if (!Braces || IsDead || direction == Vector2.Zero) return;
        KickDust(direction, 3);
        if (!WindingUp) _motion?.Recoil(direction.Normalized() * 5f, 0.16f);
    }

    // ── Hooks bosses override ──

    /// <summary>What its body is made of: how a hit on it sounds and how it falls.</summary>
    public virtual new Systems.HitMaterial Material => Systems.HitMaterial.Flesh;

    /// <summary>Share of knockback ignored (bosses resist most of it).</summary>
    protected virtual float KnockbackResist => 0f;

    /// <summary>It digs its feet in: the picture jolts, dust flies and the hit sounds dull, but the body stays (nearly) where it is.</summary>
    protected virtual bool Braces => false;

    /// <summary>Whether an ordinary hit freezes the game for a few frames.</summary>
    protected virtual bool HitstopOnHit => true;

    /// <summary>Flash through the sprite's shader "flash" uniform instead of a modulate tween + squash.</summary>
    protected virtual bool UsesShaderHitFlash => false;

    /// <summary>A flash the player must read is playing on the sprite: hits don't draw over it.</summary>
    public virtual bool ShowingCueFlash => false;

    /// <summary>It announces an attack right now: hits must not blur that.</summary>
    protected virtual bool WindingUp => false;

    /// <summary>Whether hits and status ticks pop up numbers.</summary>
    public virtual bool ShowsDamageNumbers => true;

    /// <summary>Adjusts a hit before it lands (bosses: Exposed/Broken multipliers, phase HP lock).</summary>
    protected virtual float ModifyIncomingDamage(float damage) => damage;

    /// <summary>True while hits do nothing (a boss's intro, a phase change).</summary>
    public virtual bool IsInvulnerable => false;

    /// <summary>Feedback when a hit lands during invulnerability.</summary>
    protected virtual void OnHitWhileInvulnerable() { }

    /// <summary>False while the enemy should stand still and not act (a boss's intro).</summary>
    protected virtual bool CanAct => true;

    /// <summary>A frozen foe does nothing and its timers wait. Bosses only slow down.</summary>
    protected virtual bool StopsWhenFrozen => true;
    /// <summary>Freeze has just begun: end what must not go on, and let a warning start anew.</summary>
    protected virtual void OnFrozen() { }
    private bool _wasFrozen;
    /// <summary>Whether it warns of a strike (debug/test helper).</summary>
    public bool DebugWindingUp => WindingUp;

    /// <summary>How far a hit of this weight kicks the camera.</summary>
    protected virtual float KickFor(Systems.HitWeight weight) => Systems.HitWeights.Kick(weight);

    private Tween _shaderFlashTween;
    private Tween _tintFlash;
    private Tween _stretchTween;
    private Vector2 _restScale = Vector2.One;

    /// <summary>Current knockback velocity (debug/test helper).</summary>
    public Vector2 DebugKnockbackVelocity => _knockbackVelocity;

    /// <summary>It takes care of its own end: the body stays, and it calls <see cref="DropNow"/> and frees itself later (a boss's kill).</summary>
    protected virtual bool StagesDeath => false;
    protected virtual void StageDeath() { }
    protected void DropNow() { if (!IsSummon) SpawnDrops(GetTree().GetFirstNodeInGroup("player") as Player.PlayerController); }

    protected virtual void Die()
    {
        IsDead = true;
        _motion?.Rest();
        if (_glowTween != null)
        {
            _glowTween.Kill();
            Picture.SelfModulate = Colors.White;   // the dead warn of nothing
        }
        bool open = Systems.RoomManager.Instance?.CurrentRoom?.IsCleared == false;
        EmitSignal(SignalName.EnemyDied);

        var player = GetTree().GetFirstNodeInGroup("player") as Player.PlayerController;
        if (!IsSummon)
        {
            if (player != null) player.Stats.EnemiesKilled++;
            Systems.GameEvents.RaiseEnemyKilled(this);

            // Drop system: Hearts, Coins, Bombs, Keys
            if (!StagesDeath) SpawnDrops(player);
        }

        // The last foe of a room leaves nothing dangerous behind. Asked only now: a power set off by this kill may have won the room
        if (!(open && Systems.RoomManager.Instance?.CurrentRoom?.IsCleared == true))
        {
            if (Champion == ChampionType.Volatile || SecondaryChampion == ChampionType.Volatile)
                LeaveBehind(new SwellingBody
                {
                    ShotSpeed = 220.0f * Systems.DifficultyScaler.GetProjectileSpeedMultiplier(EffectiveFloor, EffectiveDifficulty),
                    ShotDamage = Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, EffectiveFloor, EffectiveDifficulty)
                });
            if (Champion == ChampionType.Plague || SecondaryChampion == ChampionType.Plague) LeaveBehind(new PoisonCloud());
        }

        // Caustic Flame synergy: poisoned or burning foes burst on death, hurting their neighbours
        if (player != null && player.Stats.HasCausticFlame && StatusManager != null &&
            (StatusManager.HasEffect(StatusEffectType.Poison) || StatusManager.HasEffect(StatusEffectType.Burn)))
        {
            SpawnCausticBurst(player.Stats.Damage * 1.5f);
        }

        if (StagesDeath)
        {
            CollisionShape?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            RemoveFromGroup("enemies");
            StageDeath();
            return;
        }

        if (Material is Systems.HitMaterial.Slime or Systems.HitMaterial.Wings)
        {
            // Soft bodies burst: the pieces come from HitEffects
            CollisionShape?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            RemoveFromGroup("enemies");
            var burst = CreateTween().SetParallel();
            burst.TweenProperty(this, "scale", Scale * 1.45f, 0.13).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            burst.TweenProperty(this, "modulate:a", 0.0f, 0.13);
            burst.Chain().TweenCallback(Callable.From(QueueFree));
            return;
        }
        if (HitstopOnHit) SlideAway();

        if (_visual != null && _visual.DeathDuration > 0.0f)
        {
            // Pack art: play the real death animation, leave the body a moment, then fade out.
            // The corpse stops blocking movement and shots right away.
            CollisionShape?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            RemoveFromGroup("enemies"); // the lingering corpse no longer counts as a live enemy
            _visual.PlayDeath();
            var fade = CreateTween();
            fade.TweenInterval(_visual.DeathDuration + 0.15);
            if (_visual.Material is ShaderMaterial mat)
            {
                // Texel-by-texel dissolve with a glowing rim
                fade.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter(Systems.Names.Dissolve, v)), 0.0f, 1.0f, 0.45);
            }
            else
            {
                fade.TweenProperty(this, "modulate:a", 0.0f, 0.35);
            }
            fade.TweenCallback(Callable.From(QueueFree));
            return;
        }

        // Code-drawn sprite with the actor shader (bosses): texel-by-texel dissolve with a glowing rim
        if (Sprite?.Material is ShaderMaterial spriteMat && spriteMat.Shader != null &&
            spriteMat.Shader.ResourcePath.EndsWith("actor_sprite.gdshader"))
        {
            CollisionShape?.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
            RemoveFromGroup("enemies");
            var dissolve = CreateTween();
            dissolve.TweenMethod(Callable.From<float>(v => spriteMat.SetShaderParameter(Systems.Names.Dissolve, v)), 0.0f, 1.0f, 0.9);
            dissolve.TweenCallback(Callable.From(QueueFree));
            return;
        }

        // Simple death animation: shrink and fade
        var tween = CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(this, "scale", Vector2.Zero, 0.3);
        tween.TweenProperty(this, "modulate:a", 0.0f, 0.3);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }

    /// <summary>The body slides up to 10 units along the last blow, but not into a wall. What it drops stays where it died.</summary>
    private void SlideAway()
    {
        if (LastBlow == Vector2.Zero) return;
        Vector2 path = LastBlow * 10f;
        if (MoveAndCollide(path, testOnly: true) is { } hit) path = hit.GetTravel();
        CreateTween().TweenProperty(this, "global_position", GlobalPosition + path, 0.12)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    private const float CausticBurstRadius = 90.0f;

    private void SpawnCausticBurst(float damage)
    {
        var scene = GetTree().CurrentScene;
        if (scene == null) return;
        Vector2 origin = GlobalPosition;

        var fx = new CpuParticles2D
        {
            GlobalPosition = origin,
            OneShot = true,
            Explosiveness = 0.9f,
            Amount = 26,
            Lifetime = 0.45,
            Spread = 180.0f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 90.0f,
            InitialVelocityMax = 190.0f,
            ScaleAmountMin = 2.0f,
            ScaleAmountMax = 4.0f,
            Color = new Color(0.70f, 0.95f, 0.20f, 0.95f)
        };
        scene.AddChild(fx);
        fx.Emitting = true;
        GetTree().CreateTimer(0.7).Timeout += () => { if (IsInstanceValid(fx)) fx.QueueFree(); };
        Systems.CameraShaker.Shake(0.15f);

        // Damage neighbours a moment later so chain reactions ripple outward instead of resolving in one frame
        var tree = GetTree();
        tree.CreateTimer(0.08).Timeout += () =>
        {
            foreach (Node node in tree.GetNodesInGroup("enemies"))
            {
                if (node is BaseEnemy other && IsInstanceValid(other) && !other.IsDead && other != this &&
                    other.GlobalPosition.DistanceTo(origin) <= CausticBurstRadius)
                {
                    other.TakeHit(damage, new(Systems.HitWeight.Light, Systems.DamageSource.Relics, other.GlobalPosition - origin));
                    other.StatusManager?.ApplyEffect(StatusEffectType.Poison, 2.5f, damage * 0.25f);
                }
            }
        };
    }

    private void LeaveBehind(DeathRemains remains)
    {
        var parent = GetParent() ?? (Node)GetTree().CurrentScene;
        remains.Position = parent is Node2D p ? p.ToLocal(GlobalPosition) : GlobalPosition;
        parent.AddChild(remains);   // now: the same blow may win the room, and that must sweep it away
    }

    /// <summary>It was added for a promise or a dark floor: it leaves nothing, or the danger would pay for itself.</summary>
    public bool LeavesNothing { get; set; }

    private void SpawnDrops(Player.PlayerController player)
    {
        if (LeavesNothing) return;
        var targetParent = GetParent() ?? (Node)GetTree().CurrentScene;

        // Guaranteed thematic champion rewards (plus bonus drop for dual-trait Elites)
        if (TryGetChampionReward(Champion, out var rewardType, out int rewardVal))
        {
            SpawnConsumableDrop(targetParent, rewardType, rewardVal, Vector2.Zero);
            if (TryGetChampionReward(SecondaryChampion, out var eliteType, out int eliteVal))
            {
                SpawnConsumableDrop(targetParent, eliteType, eliteVal, new Vector2(18, 0));
            }
            return;
        }

        float roll = _dropRoll;

        // 1. Heart drop scaled by Difficulty (Hard -25%, Nightmare -50%). Ordinary foes: mostly when one is of use, and at most two a room
        bool boss = this is Bosses.BossBase;
        float baseHeartChance = boss ? (player != null && player.Stats.CurrentHealth < player.Stats.MaxHealth ? 0.45f : 0.30f)
            : player?.CanUseHeart() == true ? 0.30f : 0.10f;
        float heartChance = baseHeartChance * Systems.DifficultyScaler.GetHeartDropMultiplier(EffectiveDifficulty)
                            * Items.ItemEffects.HeartDropMultiplier();
        if (!boss && Systems.BurdenCatalog.Has(Systems.BurdenCatalog.ThinBlood)) heartChance = 0f;
        if (roll < heartChance)
        {
            if (!boss && Systems.RoomManager.Instance?.TakeHeartDrop() == false) return;
            SpawnConsumableDrop(targetParent, Items.ConsumableType.Heart, 1, Vector2.Zero);
            return;
        }

        // 2. Coin drop: 25% chance
        if (roll < heartChance + 0.25f)
        {
            SpawnConsumableDrop(targetParent, Items.ConsumableType.Coin, Items.ItemEffects.CoinDropValue(1, _coinRoll), Vector2.Zero);
            return;
        }

        // 3. Bomb drop: 8% chance
        if (roll < heartChance + 0.25f + 0.08f)
        {
            SpawnConsumableDrop(targetParent, Items.ConsumableType.Bomb, 1, Vector2.Zero);
            return;
        }

        // 4. Key drop: 8% chance
        if (roll < heartChance + 0.25f + 0.08f + 0.08f)
        {
            SpawnConsumableDrop(targetParent, Items.ConsumableType.Key, 1, Vector2.Zero);
        }
    }

    private static bool TryGetChampionReward(ChampionType champion, out Items.ConsumableType type, out int value)
    {
        switch (champion)
        {
            case ChampionType.Crimson:  type = Items.ConsumableType.Heart; value = 1; return true;
            case ChampionType.Zephyr:   type = Items.ConsumableType.Coin;  value = 2; return true;
            case ChampionType.Plague:   type = Items.ConsumableType.Bomb;  value = 1; return true;
            case ChampionType.Volatile: type = Items.ConsumableType.Key;   value = 1; return true;
            default:                    type = Items.ConsumableType.Coin;  value = 0; return false;
        }
    }

    private void SpawnConsumableDrop(Node targetParent, Items.ConsumableType type, int value, Vector2 offset)
    {
        var pickup = new Items.ConsumablePickup();
        targetParent.CallDeferred(Node.MethodName.AddChild, pickup);
        pickup.CallDeferred(nameof(Items.ConsumablePickup.Initialize), GlobalPosition + offset, (int)type, 0, value);
    }
}
