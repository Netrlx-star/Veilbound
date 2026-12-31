using System.Collections.Generic;
using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// A stone the Quenched Goliath raises. After a mark on the floor it stands: solid for the hero and for shots, not for him, who crushes it by walking.
/// One slash, one explosion or three tears break it and feed his Break meter. His slabs and shards stop at it. It never hurts anybody itself.
/// </summary>
public partial class StoneBlock : Area2D, IBreakable
{
    public const string Group = "boss_stones";
    public const float Radius = 22f, RiseTime = 0.5f, Lifetime = 10f, LastSigns = 1.5f;
    public const int Shots = 3;
    private static readonly Vector2 HeroHalf = new(12f, 14f);
    private static readonly Color Edge = new(0.07f, 0.08f, 0.12f), Side = new(0.27f, 0.31f, 0.39f), Face = new(0.37f, 0.42f, 0.51f), Top = new(0.55f, 0.61f, 0.70f),
        Warned = new(0.74f, 0.50f, 1.0f);
    // How far it reaches to the left and to the right, row by row from the top, on the art's 2 px grid: a broken-off block
    private static readonly int[] LeftOf = { 2, 6, 8, 14, 16, 16, 18, 18, 18, 20, 20, 18, 20, 22, 22, 22, 22, 22, 20, 16 },
        RightOf = { 8, 10, 10, 10, 12, 14, 14, 18, 20, 20, 18, 20, 20, 20, 22, 22, 20, 22, 20, 18 };

    public BossEnemy Mother { get; set; }
    public float BreakRadius => Radius;
    public bool IsGone { get; private set; }
    /// <summary>It has risen: blows find it and it stops things.</summary>
    public bool Standing => !IsGone && _age >= RiseTime;
    /// <summary>Nobody stood in it any more, so it became solid.</summary>
    public bool Solid => !IsGone && _body?.CollisionLayer != 0u;
    /// <summary>0..1: his next landing will shatter it.</summary>
    public float Glow { get; set; }

    private StaticBody2D _body;
    /// <summary>Seconds since its mark appeared.</summary>
    public float Age { get => _age; set => _age = value; }
    private float _age, _shake;
    private int _hits;

    public override void _Ready()
    {
        AddToGroup(Group);
        AddToGroup(Breakables.Group);
        Material = Systems.RoomLighting.Unlit;   // cover has to be seen in every corner
        CollisionLayer = 16u;   // enemy bullets: what a blade's sweep looks for
        CollisionMask = 0u;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        _body = new StaticBody2D { CollisionLayer = 0u, CollisionMask = 0u };
        _body.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        AddChild(_body);
        Mother?.AddCollisionExceptionWith(_body);
    }

    public override void _ExitTree()
    {
        if (Mother != null && IsInstanceValid(Mother)) Mother.RemoveCollisionExceptionWith(_body);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsGone) return;
        float dt = (float)delta;
        _age += dt;
        _shake = Mathf.Max(0f, _shake - dt);
        if (Standing && !Solid && !HeroInside()) _body.CollisionLayer = 1u;
        // Cover doesn't go away while a slab is aimed or flies
        if (_age >= RiseTime + Lifetime && !SlabAbout()) Fade(0.4f);
        QueueRedraw();
    }

    private bool SlabAbout()
    {
        foreach (var n in GetTree().GetNodesInGroup(StoneSlab.Group))
            if (n is StoneSlab { IsGone: false }) return true;
        return false;
    }

    private bool HeroInside()
    {
        if (GetTree().GetFirstNodeInGroup("player") is not Node2D hero) return false;
        Vector2 to = GlobalPosition - hero.GlobalPosition;
        return to.DistanceTo(to.Clamp(-HeroHalf, HeroHalf)) < Radius + 1f;
    }

    /// <summary>A shot of the hero ended at it.</summary>
    public void HitByShot()
    {
        if (!Standing) return;
        _shake = 0.12f;
        if (++_hits >= Shots) Break();
    }

    public void Break()
    {
        if (!Standing) return;
        Crumble();
        if (Mother != null && IsInstanceValid(Mother)) Mother.OnStoneBroken();
    }

    /// <summary>It falls to pieces without feeding the meter: he walked into it, or a slab struck it.</summary>
    public void Crumble()
    {
        if (IsGone) return;
        SilkFx.Puff(this, GlobalPosition + new Vector2(0, -8), 12, 16f, Top);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.RockBreak, 0.04f, -3f);
        Fade(0.1f);
    }

    public void Fade(float seconds)
    {
        if (IsGone) return;
        IsGone = true;
        _body.SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0u);
        SetDeferred(Area2D.PropertyName.Monitorable, false);
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, seconds);
        t.TweenCallback(Callable.From(QueueFree));
    }

    /// <summary>The stones still there; with <paramref name="standing"/> only those that have risen.</summary>
    public static List<StoneBlock> All(SceneTree tree, bool standing = false)
    {
        var list = new List<StoneBlock>();
        if (tree != null)
            foreach (var n in tree.GetNodesInGroup(Group))
                if (n is StoneBlock { IsGone: false } s && !s.IsQueuedForDeletion() && (!standing || s.Standing)) list.Add(s);
        return list;
    }

    public override void _Draw()
    {
        float up = Mathf.Clamp(_age / RiseTime, 0f, 1f);
        if (up < 1f)
        {
            // Where it will stand: a grey ring that fills. Red is for what hurts
            DrawCircle(Vector2.Zero, Radius * up, new Color(Face, 0.35f));
            DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 24, new Color(Top, 0.9f), 2f);
        }
        DrawRect(new Rect2(-20, 10, 40, 8), new Color(0f, 0f, 0f, 0.3f));
        int shown = Mathf.RoundToInt(LeftOf.Length * up * up);
        float x = _shake > 0f ? (Mathf.PosMod(_shake * 40f, 2f) < 1f ? -2f : 2f) : 0f;
        bool going = _age > RiseTime + Lifetime - LastSigns;   // it trembles and cracks before it goes
        if (going) x = Mathf.PosMod(_age * 14f, 2f) < 1f ? -1f : 1f;
        float y0 = 16f - shown * 2f;   // the top comes out of the ground first
        Color Lit(Color c) => c.Lerp(Warned, Glow * 0.55f);
        for (int i = 0; i < shown; i++)
        {
            int l = LeftOf[i], r = RightOf[i];
            float y = y0 + i * 2f;
            DrawRect(new Rect2(x - l - 2, y, l + r + 4, 2), Glow > 0f ? Edge.Lerp(Warned, Glow) : Edge);
            // A light top that slants to the right, a face, and a side in shadow
            int ridge = Mathf.Min(r, i - 4);
            DrawRect(new Rect2(x - l, y, l + r, 2), Lit(i < 7 ? Top : Face));
            if (i is >= 4 and < 7) DrawRect(new Rect2(x - l, y, l - 10 + 2 * (i - 4), 2), Lit(Face));
            if (i >= 3) DrawRect(new Rect2(x + ridge, y, r - ridge, 2), Lit(i < 7 ? Face : Side));
            if (i == 11) DrawRect(new Rect2(x - l + 4, y, 10, 2), Lit(Side));
            if (i == 15) DrawRect(new Rect2(x - 6, y, 8, 2), Lit(Side));
        }
        if (up < 1f) return;
        // Cracks: one for each shot it took, all of them when it is about to burst
        int cracks = Mathf.Max(going ? 2 : _hits, Glow > 0f ? 1 + (int)(Glow * 2f) : 0);
        var crack = Glow > 0f ? new Color(1f, 0.92f, 1f) : Edge;
        for (int c = 0; c < cracks; c++)
        {
            float cx = x - 10 + c * 9;
            for (int k = 0; k < 6; k++) DrawRect(new Rect2(cx + (k * 5 + c * 3) % 6 - 2, -16 + c * 4 + k * 4, 2, 4), crack);
        }
    }
}
