using Godot;

namespace Veilbound.Enemies;

/// <summary>
/// Horned Charger: plods around until it lines up with the player on a straight row or column,
/// paws the ground (a red "!" telegraph), then charges in a straight line until it slams into a wall
/// or rock, leaving it dazed for a moment and open to punishment. From floor 3 on, a rush that never
/// touched the hero is followed by a second one, warned as fully as the first, and then a longer daze.
/// </summary>
public partial class ChargerEnemy : BaseEnemy
{
    private enum ChargerState { Wander, Telegraph, Charging, Dazed }

    private const float AlignTolerance = 26.0f;
    private const float ChargeSpeedBase = 430.0f;
    private const double TelegraphTime = 0.45;
    private const double MaxChargeTime = 1.4;
    private const double DazedTime = 0.9;
    private const double ChargeCooldown = 1.1;
    private const int SecondRushFrom = 3;
    private const double SecondMaxTime = 0.98, SecondDazedTime = 1.1;
    private bool _second, _touched;

    private ChargerState _state = ChargerState.Wander;
    private double _stateTimer = 0.0;
    private double _cooldown = 0.8;
    private Vector2 _wanderDir = Vector2.Right;
    private double _wanderTimer = 0.0;
    private Vector2 _chargeDir;
    private float _chargeSpeed = ChargeSpeedBase;
    private Node2D _player;
    private Label _alert;

    protected override Player.HurtCause TouchCause => _state == ChargerState.Charging ? Player.HurtCause.ChargerRush : Player.HurtCause.Charger;
    protected override bool AnnouncedTouch => _state == ChargerState.Charging;
    protected override string ArtActorId => "enemy_charger";
    protected override float Lean => _state == ChargerState.Charging ? 5f : 0f;
    protected override float DustEvery => _state == ChargerState.Charging ? 0.05f : 0.35f;

    protected override bool WindingUp => _state == ChargerState.Telegraph;

    /// <summary>"Wander", "Telegraph", "Charging" or "Dazed"; whether it is the second rush (debug/test helpers).</summary>
    public string DebugState => _state.ToString();
    public bool DebugSecond => _second;

    protected override void EnemyReady()
    {
        MaxHealth = 18.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 55.0f;
        ContactDamage = 1.0f;
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
    {
        _chargeSpeed = ChargeSpeedBase * Systems.DifficultyScaler.GetEnemySpeedMultiplier(floor, mode);
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;
        _stateTimer -= delta;
        _cooldown -= delta;

        switch (_state)
        {
            case ChargerState.Wander:    HandleWander(delta); break;
            case ChargerState.Telegraph: HandleTelegraph(); break;
            case ChargerState.Charging:  HandleCharging(); break;
            case ChargerState.Dazed:     HandleDazed(); break;
        }
    }

    protected override void OnFrozen()
    {
        if (_state == ChargerState.Telegraph) _stateTimer = TelegraphTime;
        if (_state != ChargerState.Charging) return;
        _state = ChargerState.Dazed;
        _stateTimer = DazedTime * 0.5;
    }

    private void HandleWander(double delta)
    {
        _wanderTimer -= delta;
        if (_wanderTimer <= 0)
        {
            // Drift loosely toward the player so it eventually lines up
            Vector2 toward = _player != null ? (_player.GlobalPosition - GlobalPosition).Normalized() : Vector2.Zero;
            var random = new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)).Normalized();
            _wanderDir = (toward * 0.6f + random * 0.4f).Normalized();
            _wanderTimer = GD.RandRange(0.8, 1.6);
        }
        Velocity = _wanderDir * MoveSpeed;
        if (Sprite != null && Velocity.X != 0) Sprite.FlipH = Velocity.X < 0;

        if (_player == null || _cooldown > 0) return;

        _second = false;
        if (Lane() is { } dir) StartTelegraph(dir);
    }

    /// <summary>The way of a rush that would meet the hero: on one row or column with it, and not too close.</summary>
    private Vector2? Lane()
    {
        if (_player == null) return null;
        Vector2 to = _player.GlobalPosition - GlobalPosition;
        if (Mathf.Abs(to.X) <= AlignTolerance && Mathf.Abs(to.Y) > 60.0f) return new Vector2(0, Mathf.Sign(to.Y));
        if (Mathf.Abs(to.Y) <= AlignTolerance && Mathf.Abs(to.X) > 60.0f) return new Vector2(Mathf.Sign(to.X), 0);
        return null;
    }

    private void StartTelegraph(Vector2 dir)
    {
        _state = ChargerState.Telegraph;
        _stateTimer = TelegraphTime;
        _chargeDir = dir;
        Velocity = Vector2.Zero;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ChargerWarn);
        PlayArtAttack(dir); // wind-up swing while the "!" shows
        if (Sprite != null && dir.X != 0) Sprite.FlipH = dir.X < 0;

        _alert = new Label
        {
            Text = "!",
            HorizontalAlignment = HorizontalAlignment.Center,
            Position = new Vector2(-10, -40),
            Size = new Vector2(20, 20),
            ZIndex = 20
        };
        _alert.AddThemeFontSizeOverride("font_size", 18);
        _alert.AddThemeColorOverride("font_color", new Color(1.0f, 0.25f, 0.2f));
        _alert.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.9f));
        AddChild(_alert);

        // Pawing the ground: quick side-to-side shudder
        if (Sprite != null)
        {
            var tween = CreateTween().SetLoops(3);
            tween.TweenProperty(Sprite, "position:x", 2.5f, 0.07);
            tween.TweenProperty(Sprite, "position:x", -2.5f, 0.07);
        }
    }

    private void HandleTelegraph()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        _alert?.QueueFree();
        _alert = null;
        if (Sprite != null) Sprite.Position = Vector2.Zero;

        _state = ChargerState.Charging;
        _touched = false;
        _stateTimer = _second ? SecondMaxTime : MaxChargeTime;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.EnemyDash);
    }

    private void HandleCharging()
    {
        bool hitSolid = false;
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            var hit = GetSlideCollision(i);
            var met = hit.GetCollider();
            // Only what it runs into: at a second rush it may still lean on the wall that ended the first
            if (met is StaticBody2D && hit.GetNormal().Dot(_chargeDir) < -0.25f) hitSolid = true;
            if (met is Player.PlayerController) _touched = true;
        }

        if (hitSolid || _stateTimer <= 0)
        {
            Vector2? again = !_second && !_touched && (EffectiveFloor >= SecondRushFrom || Systems.BurdenCatalog.Has(Systems.BurdenCatalog.HeavyBlows)) ? Lane() : null;
            _state = ChargerState.Dazed;
            _stateTimer = _second ? SecondDazedTime : hitSolid ? DazedTime : DazedTime * 0.5;
            Velocity = Vector2.Zero;
            if (hitSolid)
            {
                Systems.CameraShaker.Shake(0.18f);
                Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ChargerCrash);
                if (Sprite != null && again == null)
                {
                    var tween = CreateTween();
                    tween.TweenProperty(Sprite, "rotation", 0.35f, 0.08);
                    tween.TweenProperty(Sprite, "rotation", -0.25f, 0.18);
                    tween.TweenProperty(Sprite, "rotation", 0.0f, 0.2);
                }
            }
            if (again is { } dir)
            {
                _second = true;
                StartTelegraph(dir);
            }
            return;
        }

        Velocity = _chargeDir * _chargeSpeed;
    }

    private void HandleDazed()
    {
        Velocity = Vector2.Zero;
        if (_stateTimer > 0) return;

        _state = ChargerState.Wander;
        _cooldown = ChargeCooldown;
        _wanderTimer = 0;
    }

    protected override void Die()
    {
        _alert?.QueueFree();
        _alert = null;
        base.Die();
    }
}
