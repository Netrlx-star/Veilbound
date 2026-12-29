using Godot;

namespace Veilbound.Player;

/// <summary>
/// The Sundered's Path, Left Behind: the form they leave stays where it was for a moment and repeats their next attacks at the foe nearest to it.
/// Foes don't see it, and what it does is no attack of the hero's: no relic, no mark, no power, no Rally. It belongs to the room.
/// </summary>
public partial class LeftBehind : Node2D
{
    public const float Time = 3f, Share = 0.3f;
    public const int Strikes = 3;
    /// <summary>The price: seconds between two dashes, instead of PlayerController.DashCooldown.</summary>
    public const double DashCooldown = 1.5;
    private static readonly Color Bone = new(0.80f, 0.75f, 0.63f);

    private Sprite2D _figure;
    private Systems.HeroElement _element;
    private bool _blade;
    private float _damage, _range, _speed, _sweep, _age;
    private PackedScene _tear;

    public int Left { get; private set; } = Strikes;

    /// <summary>The hero is about to change form: this one stays. There is only one at a time.</summary>
    public static void Stay(PlayerController hero, Sprite2D figure)
    {
        foreach (Node old in hero.GetTree().GetNodesInGroup("left_behind")) old.QueueFree();
        if (Systems.RoomManager.Instance?.CurrentRoom is not { } room) { figure?.QueueFree(); return; }
        var s = hero.Stats;
        bool blade = hero.InBodyForm;
        room.AddChild(new LeftBehind
        {
            Name = "LeftBehind", Position = hero.GlobalPosition - room.GlobalPosition, _figure = figure, _element = hero.Hero.Element, _blade = blade,
            _damage = s.Damage * (blade ? ShotShare.Blade(s.Multishot) : 1f) * Share, _range = s.ProjectileRange, _speed = s.ProjectileSpeed,
            _sweep = PlayerController.BladeSweepDegrees(s.Multishot), _tear = hero.ProjectileScene
        });
    }

    /// <summary>The hero has attacked.</summary>
    public static void Repeat(SceneTree tree)
    {
        foreach (Node n in tree.GetNodesInGroup("left_behind"))
            if (n is LeftBehind form && !form.IsQueuedForDeletion()) form.Strike();
    }

    public override void _Ready()
    {
        AddToGroup("left_behind");
        Material = Systems.RoomLighting.Unlit;
        if (_figure == null) return;
        AddChild(_figure);
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        QueueRedraw();
        if (_figure != null) _figure.Modulate = new Color(Bone, 0.80f * Mathf.Clamp((Time - _age) / 0.5f, 0.25f, 1f));
        if (_age >= Time) QueueFree();
    }

    private void Strike()
    {
        if (Left <= 0 || Items.ItemEffects.Nearest(GlobalPosition, 2000f) is not { } foe) return;
        Left--;
        Vector2 way = (foe.GlobalPosition - GlobalPosition).Normalized();
        if (way == Vector2.Zero) way = Vector2.Right;
        if (_blade)
            GetTree().CurrentScene.AddChild(new SwordSlashArc
            {
                IsEcho = true, From = Systems.DamageSource.Attack, Element = _element, SelfModulate = Bone, SlashDirection = way, Damage = _damage, KnockbackForce = 0f,
                SweepDegrees = _sweep, SlashRadius = PlayerController.BladeRadius(_range), GlobalPosition = GlobalPosition + way * 16f
            });
        else if (_tear != null)
        {
            var shot = _tear.Instantiate<Projectile>();
            shot.From = Systems.DamageSource.Attack;
            shot.Element = _element;
            shot.SelfTint = Bone;
            shot.Direction = way;
            shot.Speed = _speed;
            shot.Damage = _damage;
            shot.MaxRange = _range;
            shot.Knockback = 0f;
            shot.ProcCoefficient = 0f;
            shot.GlobalPosition = GlobalPosition + way * 10f;
            GetTree().CurrentScene.AddChild(shot);
        }
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BoneStrike);
        if (_figure != null)
        {
            _figure.FlipH = way.X < 0;
            var at = _figure.Position;
            var tween = CreateTween();
            tween.TweenProperty(_figure, "position", at + way * 6f, 0.05);
            tween.TweenProperty(_figure, "position", at, 0.12);
        }
        if (Left == 0) _age = Mathf.Max(_age, Time - 0.35f);   // done: it fades
    }

    /// <summary>A mark for each attack it still has, on a line that runs out with its time.</summary>
    public override void _Draw()
    {
        float k = Mathf.Clamp(1f - _age / Time, 0f, 1f);
        var bone = new Color(Bone, 0.75f);
        DrawLine(new Vector2(-15f * k, 31f), new Vector2(15f * k, 31f), new Color(Bone, 0.45f), 1.5f);
        for (int i = 0; i < Left; i++) DrawLine(new Vector2(-8f + 8f * i, 34f), new Vector2(-8f + 8f * i, 40f), bone, 2.5f);
    }
}
