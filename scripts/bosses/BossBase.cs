using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Shared base for every floor boss (Veil Goliath, Shadow Weaver, ...).
/// Bosses skip Champion rolls, use boss HP scaling, and report their health to the HUD boss bar.
/// </summary>
public partial class BossBase : Enemies.BaseEnemy
{
    [Signal] public delegate void BossHealthUpdatedEventHandler(float current, float max);

    /// <summary>The boss's name, the same whatever its form: achievements and records know it by this.</summary>
    public virtual string DisplayName => "VEIL BOSS";

    /// <summary>Which face it wears (<see cref="Systems.BossForms"/>), "" for the known one. Set before it enters the room.</summary>
    public string Form { get; set; } = "";
    /// <summary>Its name on the screen. A form has one of its own; everything that counts and remembers bosses uses <see cref="DisplayName"/>.</summary>
    public virtual string ScreenName => DisplayName;

    /// <summary>Subtitle shown under the name on the boss intro splash, by attack tier (0-2).</summary>
    public virtual string GetIntroSubtitle(int attackTier) => "Guardian of the Veil";

    /// <summary>Colour of the boss's death burst.</summary>
    protected virtual Color DeathColor => new(1.0f, 0.45f, 0.35f);

    /// <summary>Colour of the glow light around the boss (and its default ambient particles).</summary>
    protected virtual Color AuraColor => DeathColor;

    /// <summary>Pixel outline drawn around the boss sprite (actor shader); a rim in the boss's colour.</summary>
    protected virtual Color OutlineColor => AuraColor.Darkened(0.15f);

    /// <summary>
    /// The boss's signature ambient effect, emitted continuously around it. Return null for none.
    /// Kept small (a couple of dozen particles) for low-end laptops.
    /// </summary>
    protected virtual CpuParticles2D CreateAmbientFx() => null;

    private PointLight2D _aura;
    private CpuParticles2D _ambientFx;

    // ── Fight timing, intro gate and seeded randomness ──

    /// <summary>Length of the boss intro splash (HUD). The boss neither acts nor takes damage before it ends.</summary>
    public const double IntroSeconds = 2.4;

    /// <summary>Seconds since the boss spawned, counted on the physics tick (scaled with the game).</summary>
    public double FightTime { get; private set; }

    /// <summary>True during the intro splash.</summary>
    public bool InIntro => FightTime < IntroSeconds;

    private BossRng _rng;
    /// <summary>This fight's seeded random streams (never use GD.Randf in boss code).</summary>
    protected BossRng Rng => _rng ??= new BossRng(Form == "" ? GetType().Name : $"{GetType().Name}:{Form}", Systems.DifficultyScaler.CurrentFloor);

    private readonly System.Collections.Generic.List<string> _attackLog = new();
    private double _lastImmuneText = -1;

    /// <summary>Records an attack as it starts (tests and debugging).</summary>
    protected void LogAttack(string id) => _attackLog.Add(id);

    /// <summary>Attacks started so far, comma-separated (debug/test helper).</summary>
    public string DebugAttackLog() => string.Join(",", _attackLog);

    /// <summary>Kills the boss at once, ignoring phase locks (debug/test helper).</summary>
    public virtual void DebugKill()
    {
        DebugEndIntro();
        TakeHit(CurrentHealth + 999999f, new(Systems.HitWeight.Light, Systems.DamageSource.None, ShowNumber: false));
    }

    /// <summary>Skips the intro wait (debug/test helper).</summary>
    public void DebugEndIntro() => FightTime = System.Math.Max(FightTime, IntroSeconds);

    /// <summary>A draw from this fight's deck stream (debug/test helper for determinism checks).</summary>
    public float DebugDeckDraw() => Rng.Deck.Randf();
    /// <summary>Whether this fight has drawn nothing from its params stream yet (debug/test helper).</summary>
    public bool DebugParamsUntouched()
    {
        using var fresh = new BossRng(Form == "" ? GetType().Name : $"{GetType().Name}:{Form}", Systems.DifficultyScaler.CurrentFloor);
        return fresh.Params.State == Rng.Params.State;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsDead)
        {
            FightTime += delta;
            if (InIntro) EmitBossHealth();
        }
        base._PhysicsProcess(delta);
    }

    protected override bool CanAct => !InIntro;
    protected override bool StopsWhenFrozen => false;
    public override bool IsInvulnerable => InIntro;
    protected override float KnockbackResist => 0.85f;
    protected override bool HitstopOnHit => false;
    /// <summary>A boss moves the camera itself, so only heavy hits do, and never during a warning.</summary>
    protected override float KickFor(Systems.HitWeight weight) => weight == Systems.HitWeight.Heavy && !ShowingWarning ? 1f : 0f;
    /// <summary>A warning the player must read is running.</summary>
    protected virtual bool ShowingWarning => false;
    public override bool ShowsDamageNumbers => Systems.SettingsManager.Instance?.BossDamageNumbers ?? true;
    protected override bool UsesShaderHitFlash => true;

    protected override void OnHitWhileInvulnerable()
    {
        if (_lastImmuneText >= 0 && FightTime - _lastImmuneText < 0.5) return;
        _lastImmuneText = FightTime;
        UI.FloatingCombatText.Spawn(GetTree().CurrentScene, GlobalPosition + new Vector2(0, -28), "IMMUNE",
            new Color(0.75f, 0.70f, 0.95f));
    }

    public override void _ExitTree()
    {
        _rng?.Dispose();
        _rng = null;
        base._ExitTree();
    }

    public override void _Ready()
    {
        base._Ready();
        DressBoss();
    }

    /// <summary>
    /// Week 8 boss upgrade for the code-drawn bosses: actor shader (coloured pixel outline, death
    /// dissolve), a coloured glow light, a ground shadow and the boss's ambient particles.
    /// </summary>
    private void DressBoss()
    {
        if (Sprite != null && !HasAnimatedArt)
        {
            const string shaderPath = "res://shaders/actor_sprite.gdshader";
            if (ResourceLoader.Exists(shaderPath))
            {
                var mat = new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) };
                mat.SetShaderParameter("outline_color", OutlineColor);
                mat.SetShaderParameter("dissolve_edge_color", AuraColor.Lightened(0.3f));
                Sprite.Material = mat;
            }
            Sprite.TextureFilter = TextureFilterEnum.Nearest;
        }

        float radius = (CollisionShape?.Shape as CircleShape2D)?.Radius ?? 24f;

        // Ground shadow, flattened, under everything the boss owns
        var shadow = new Sprite2D
        {
            Name = "BossShadow",
            Texture = Systems.PlaceholderSprite.CreateCircleTexture(16, new Color(0, 0, 0, 1)),
            Modulate = new Color(1, 1, 1, 0.42f),
            Position = new Vector2(0, radius * 0.75f),
            Scale = new Vector2(radius * 1.5f / 16f, radius * 0.55f / 16f),
            ZIndex = -1,
            ShowBehindParent = true
        };
        AddChild(shadow);

        _aura = Systems.RoomLighting.CreateLight(AuraColor, 210f, 0.85f);
        _aura.Name = "BossAura";
        AddChild(_aura);

        _ambientFx = CreateAmbientFx();
        if (_ambientFx != null)
        {
            _ambientFx.Name = "BossAmbientFx";
            _ambientFx.Modulate = Systems.RoomLighting.EmissiveBoost(1.0f); // true colour through the room's darkness
            AddChild(Systems.GraphicsQuality.Optional(_ambientFx)); // decorative: hidden in Low graphics
            _ambientFx.Emitting = true;
        }

        PlayEntrance();
    }

    /// <summary>
    /// The boss arriving in its room (purely visual: its hitbox, shadow and aura are already in place
    /// while the figure arrives). Default, for the Veil Goliath: it drops from above and slams down
    /// with a camera shake and a ring of dust. The Weaver and Sovereign override this.
    /// </summary>
    protected virtual void PlayEntrance()
    {
        if (Sprite == null) return;
        Sprite.Offset = new Vector2(0, -260);
        var drop = CreateTween();
        drop.TweenProperty(Sprite, "offset", Vector2.Zero, 0.45).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        drop.TweenCallback(Callable.From(() =>
        {
            Systems.CameraShaker.Shake(0.45f);
            SpawnLandingDust();
        }));
    }

    /// <summary>A ring of dust kicked up where the boss lands.</summary>
    protected void SpawnLandingDust()
    {
        float radius = (CollisionShape?.Shape as CircleShape2D)?.Radius ?? 24f;
        var dust = new CpuParticles2D
        {
            Name = "LandingDust",
            Position = new Vector2(0, radius * 0.6f),
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = 28,
            Lifetime = 0.7,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Ring,
            EmissionRingRadius = radius,
            EmissionRingInnerRadius = radius * 0.7f,
            Direction = new Vector2(0, -1),
            Spread = 180f,
            Gravity = new Vector2(0, 40),
            InitialVelocityMin = 40f,
            InitialVelocityMax = 110f,
            ScaleAmountMin = 2f,
            ScaleAmountMax = 4f,
            Color = new Color(0.55f, 0.50f, 0.58f, 0.8f),
            ZIndex = 4
        };
        AddChild(dust);
        dust.Emitting = true;
        GetTree().After(1.2, () => { if (IsInstanceValid(dust)) dust.QueueFree(); });
    }

    /// <summary>Stone thrown back into the room where the boss ran into a wall.</summary>
    protected void SpawnWallChips(Vector2 at, Vector2 away)
    {
        var chips = new CpuParticles2D
        {
            Name = "WallChips",
            OneShot = true,
            Explosiveness = 1f,
            Amount = 18,
            Lifetime = 0.55,
            Direction = away,
            Spread = 55f,
            Gravity = new Vector2(0, 260),
            InitialVelocityMin = 70f,
            InitialVelocityMax = 200f,
            ScaleAmountMin = 2f,
            ScaleAmountMax = 5f,
            Color = new Color(0.46f, 0.42f, 0.50f),
            ZIndex = 5
        };
        GetTree().CurrentScene?.AddChild(chips);
        chips.GlobalPosition = at;
        chips.Emitting = true;
        GetTree().After(1.0, () => { if (IsInstanceValid(chips)) chips.QueueFree(); });
    }

    /// <summary>Default ambient effect: slow motes rising in the aura colour.</summary>
    protected CpuParticles2D MakeMotes(Color color, Vector2 gravity, float spreadRadius, int amount = 18)
    {
        return new CpuParticles2D
        {
            Amount = amount,
            Lifetime = 2.2,
            Preprocess = 2.2,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = spreadRadius,
            Direction = new Vector2(0, -1),
            Spread = 25f,
            Gravity = gravity,
            InitialVelocityMin = 6f,
            InitialVelocityMax = 18f,
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 3f,
            Color = color,
            LocalCoords = false,
            ZIndex = 5
        };
    }

    private float _lastHealthSent = float.NaN, _lastMaxSent = float.NaN;

    /// <summary>Reports health to the HUD boss bar, only when it changed (the HUD rebuilds strings on each).</summary>
    protected void EmitBossHealth()
    {
        if (CurrentHealth == _lastHealthSent && MaxHealth == _lastMaxSent) return;
        _lastHealthSent = CurrentHealth;
        _lastMaxSent = MaxHealth;
        EmitSignal(SignalName.BossHealthUpdated, CurrentHealth, MaxHealth);
    }

    protected override void Die()
    {
        // Fairness: a dying boss's bullets vanish with it (pooled ones go back to their pool)
        Enemies.EnemyProjectile.ClearAll(GetTree());
        if (_ambientFx != null) _ambientFx.Emitting = false;
        DecideStaging();
        if (!StagesDeath)
        {
            // Both fell at once: the short death, the screen belongs to the hero's end
            if (_aura != null) CreateTween().TweenProperty(_aura, "energy", 0.0f, 0.9);
            Burst();
            Systems.ScreenFlash.Pulse(this);
            Systems.TimeScaleService.Push(this, 0.05f, 0.2f);
            Systems.TimeScaleService.Push(this, 0.35f, 1.2f);
        }
        base.Die();
    }

    private bool _staged, _decided;
    protected override bool StagesDeath => _staged;
    /// <summary>The kill is shown in full, unless the hero died in the same moment.</summary>
    protected void DecideStaging()
    {
        if (_decided) return;
        _decided = true;
        _staged = GetTree().GetFirstNodeInGroup("player") is not Player.PlayerController { Stats.CurrentHealth: <= 0 };
    }

    /// <summary>The kill is staged; <see cref="FinaleEnded"/> follows. Known when EnemyDied is raised.</summary>
    public bool HasFinale => _staged;
    /// <summary>The show is over and the room may open. Never raised if the room was left before.</summary>
    public event System.Action FinaleEnded;

    protected override void StageDeath() => BossFinale.Play(this, Sprite, DeathColor, FinaleEnded);

    /// <summary>What comes off the figure, in order; each call takes the part off. Asked once, when the freeze ends.</summary>
    public virtual System.Func<LoosePart[]>[] FinaleParts() => [];

    /// <summary>The end of the staged kill: the body bursts and its drop lies there.</summary>
    public void FinalBurst()
    {
        Burst();
        DropNow();
        QueueFree();
    }

    /// <summary>One large burst in the boss's colour, with the deep tone.</summary>
    private void Burst()
    {
        var tree = GetTree();
        if (tree?.CurrentScene is { } scene)
        {
            var burst = new CpuParticles2D
            {
                GlobalPosition = GlobalPosition,
                OneShot = true,
                Explosiveness = 0.95f,
                Amount = Systems.GraphicsQuality.FewerPieces ? 35 : 70,
                Lifetime = 1.0,
                Spread = 180.0f,
                Gravity = new Vector2(0, 60),
                InitialVelocityMin = 120.0f,
                InitialVelocityMax = 320.0f,
                ScaleAmountMin = 2.5f,
                ScaleAmountMax = 5.5f,
                Color = DeathColor,
                ZIndex = 30
            };
            scene.AddChild(burst);
            burst.Emitting = true;
            tree.After(1.6, () => { if (IsInstanceValid(burst)) burst.QueueFree(); }, realTime: true);
        }
        Systems.CameraShaker.Shake(0.75f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossDeath, 0.0f);
        BossWave.Spawn(this, GlobalPosition, DeathColor, 420f);
        BossWave.Spawn(this, GlobalPosition, DeathColor, 260f, 0.25f);
    }
}
