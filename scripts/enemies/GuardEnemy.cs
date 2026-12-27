using Godot;
using Veilbound.Bosses;

namespace Veilbound.Enemies;

/// <summary>
/// Grave Guard: a bell-helmed gravedigger that nothing pushes back or interrupts. Close to the hero it lifts its spade, shows the arc it
/// will strike, and strikes over stones and all. Afterwards it has to rest, and that is the moment to hit it: walk out of the arc, walk back in.
/// </summary>
public partial class GuardEnemy : BaseEnemy
{
    private enum State { Walk, Warn, Rest }

    public const float StartsAt = 84f, Reach = 100f, HalfAngleDeg = 40f;   // a step straight to the side is enough from any distance
    /// <summary>The whole warning, and how long before the blow its aim stands still.</summary>
    public const double WarnTime = 0.65, LockTime = 0.35;
    public const double RestTime = 0.9;
    public const float RestingDamage = 1.5f;

    private State _state = State.Walk;
    private double _timer;
    private Vector2 _aim = Vector2.Down;
    private int _blow = 1;
    private TelegraphDecal _decal;
    private Player.PlayerController _player;

    protected override Player.HurtCause TouchCause => Player.HurtCause.Guard;
    public override Systems.HitMaterial Material => Systems.HitMaterial.Metal;
    protected override float KnockbackResist => 1f;
    protected override bool Braces => true;
    protected override bool WindingUp => _state == State.Warn;
    protected override float Lean => 2f;
    protected override float DustEvery => 0.5f;

    public override void _Ready()
    {
        // Its picture is always the drawn one: beside the art packs' figures it stands as tall as they do
        if (GetNodeOrNull<Sprite2D>("Sprite2D") is { } picture && Systems.ArtLibrary.GetActor("enemy_chaser") != null) picture.Scale = new Vector2(2f, 2f);
        base._Ready();
    }

    protected override void EnemyReady()
    {
        MaxHealth = 40.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 65.0f;
        ContactDamage = 1.0f;
    }

    protected override void OnDifficultyScaled(int floor, Systems.DifficultyMode mode)
        => _blow = Systems.DifficultyScaler.AnnouncedDamage(Systems.DifficultyScaler.ScaleIntegerDamage(1.0f, floor, mode), mode);

    protected override float ModifyIncomingDamage(float damage) => _state == State.Rest ? damage * RestingDamage : damage;

    /// <summary>"Walk", "Warn" or "Rest"; whether the aim is final; what the blow costs (debug/test helpers).</summary>
    public string DebugState => _state.ToString();
    public bool DebugAimFinal => _state == State.Warn && _timer <= LockTime;
    public Vector2 DebugAim => _aim;
    public int DebugBlow => _blow;

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup(Systems.Names.Player) as Player.PlayerController;
        Velocity = Vector2.Zero;
        if (_player == null) return;

        _timer -= delta;
        switch (_state)
        {
            case State.Walk:
                if (GlobalPosition.DistanceTo(_player.GlobalPosition) <= StartsAt) { Warn(); break; }
                Velocity = Toward(_player.GlobalPosition, delta) * MoveSpeed;
                if (Sprite != null && Velocity.X != 0) Sprite.FlipH = Velocity.X < 0;
                break;
            case State.Warn:
                Aim();
                if (_timer <= 0) Strike();
                break;
            case State.Rest when _timer <= 0:
                _state = State.Walk;
                Glow(Colors.White, 0.15);
                break;
        }
    }

    private void Warn()
    {
        _state = State.Warn;
        _timer = WarnTime;
        _decal = TelegraphDecal.Spawn(this, TelegraphDecal.Shape.Cone, GlobalPosition, (float)WarnTime);
        _decal.ConeHalfAngleDeg = HalfAngleDeg;
        _decal.Length = Reach;
        _decal.Fills = true;
        _decal.ExternalProgress = 0f;
        Aim();
        PlayArtAttack(_aim, "windup");
        Glow(new Color(1.35f, 1.1f, 1.0f), WarnTime);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.GuardWarn);
    }

    /// <summary>Follows the hero until the last moments, then stands still, so a step to the side is enough.</summary>
    private void Aim()
    {
        bool final = _timer <= LockTime;
        if (!final && _player.GlobalPosition != GlobalPosition) _aim = GlobalPosition.DirectionTo(_player.GlobalPosition);
        if (Sprite != null && _aim.X != 0) Sprite.FlipH = _aim.X < 0;
        if (!IsInstanceValid(_decal)) return;
        _decal.Direction = _aim;
        _decal.Locked = final;
        _decal.ExternalProgress = 1f - (float)(_timer / WarnTime);
    }

    private void Strike()
    {
        EndWarning();
        _state = State.Rest;
        _timer = RestTime;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.GuardBlow, 0.04f);
        Systems.CameraShaker.Shake(0.14f);
        PlayArtAttack(_aim);
        Recoil(_aim * 9f);
        KickDust(_aim, 5);
        Glow(new Color(0.68f, 0.70f, 0.82f), 0.12);   // spent: the moment to hit it
        Vector2 to = _player.GlobalPosition - GlobalPosition;
        if (to.Length() <= Reach && Mathf.Abs(_aim.AngleTo(to)) <= Mathf.DegToRad(HalfAngleDeg))
            _player.HurtBy(_blow, Player.HurtCause.GuardBlow);
    }

    private void EndWarning()
    {
        if (IsInstanceValid(_decal)) _decal.Finish();
        _decal = null;
    }

    /// <summary>Freeze takes the blow back: afterwards it warns anew, in full.</summary>
    protected override void OnFrozen()
    {
        if (_state != State.Warn) return;
        EndWarning();
        _state = State.Walk;
        Glow(Colors.White, 0.1);
    }

    protected override void Die()
    {
        EndWarning();
        base.Die();
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_decal)) _decal.QueueFree();
        _decal = null;
    }
}
