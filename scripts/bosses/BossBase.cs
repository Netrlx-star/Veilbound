using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Shared base for every floor boss (Veil Goliath, Shadow Weaver, ...).
/// Bosses skip Champion rolls, use boss HP scaling, and report their health to the HUD boss bar.
/// </summary>
public partial class BossBase : Enemies.BaseEnemy
{
    [Signal] public delegate void BossHealthUpdatedEventHandler(float current, float max);

    /// <summary>Name shown on the boss intro splash and the boss health bar.</summary>
    public virtual string DisplayName => "VEIL BOSS";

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
        GetTree().CreateTimer(1.2).Timeout += () => { if (IsInstanceValid(dust)) dust.QueueFree(); };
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

    protected void EmitBossHealth()
    {
        EmitSignal(SignalName.BossHealthUpdated, CurrentHealth, MaxHealth);
    }

    protected override void Die()
    {
        var tree = GetTree();
        var scene = tree?.CurrentScene;

        // Fairness: a dying boss's bullets vanish with it
        foreach (Node p in tree.GetNodesInGroup("enemy_projectiles")) p.QueueFree();

        // Big burst in the boss's colour
        if (scene != null)
        {
            var burst = new CpuParticles2D
            {
                GlobalPosition = GlobalPosition,
                OneShot = true,
                Explosiveness = 0.95f,
                Amount = 70,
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
            tree.CreateTimer(1.6, true, false, true).Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); };
        }

        // The aura dims and the ambient effect stops as the boss dissolves
        if (_ambientFx != null) _ambientFx.Emitting = false;
        if (_aura != null) CreateTween().TweenProperty(_aura, "energy", 0.0f, 0.9);

        Systems.CameraShaker.Shake(0.75f);

        // Brief dramatic slow-motion, restored on a real-time timer
        Engine.TimeScale = 0.35;
        tree.CreateTimer(0.7, true, false, true).Timeout += () => Engine.TimeScale = 1.0;

        base.Die();
    }
}
