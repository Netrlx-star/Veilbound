using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// The floor signs of Verdict Wall: the white lane where each wave of feathers leaves room to stand.
/// While the Sovereign gathers, the first lane glows, the floor outside it reddens, and the second lane is
/// only an outline. Once a wave has left the wall, its lane is shown only ahead of the wave, and behind it
/// the next one lights up: whatever glows where the hero stands is where the next wave will miss them.
/// The waves fly in real time, so this node keeps their time itself after <see cref="Launch"/>.
/// </summary>
public partial class VerdictLanes : Node2D
{
    /// <summary>The room's floor, global.</summary>
    public Rect2 Area { get; set; }
    /// <summary>The waves come from the left wall (else from the right one).</summary>
    public bool FromLeft { get; set; }
    /// <summary>Global y of the middle of each wave's lane.</summary>
    public float[] Lanes { get; set; } = System.Array.Empty<float>();
    public float LaneWidth { get; set; } = 110f;
    /// <summary>Speed of the feathers (px/s).</summary>
    public float Speed { get; set; } = 220f;
    /// <summary>0..1 how close the first wave is.</summary>
    public float Charge { get; set; }

    /// <summary>Waves that have left the wall.</summary>
    public int Launched { get; private set; }
    private readonly float[] _front = new float[4];
    private float _time;
    private bool _finishing;
    private static readonly Color Safe = new(0.93f, 0.97f, 1.0f), Danger = new(1.0f, 0.34f, 0.18f);

    public override void _Ready()
    {
        Name = "VerdictLanes";
        ZIndex = 14;
        Material = Systems.RoomLighting.Unlit;
        AddToGroup("boss_lanes");
    }

    /// <summary>How far from the wall the feathers start.</summary>
    public const float StartInset = 12f;

    /// <summary>The next wave leaves the wall now.</summary>
    public void Launch() { if (Launched < _front.Length) _front[Launched++] = StartInset; }

    /// <summary>The last wave has gone by a hero standing at <paramref name="at"/>.</summary>
    public bool HasPassed(Vector2 at) =>
        Launched >= Lanes.Length && Launched > 0 && _front[Launched - 1] > (FromLeft ? at.X - Area.Position.X : Area.End.X - at.X) + 40f;

    /// <summary>No more waves are coming (the move was cut short): only the ones in the air keep their lanes.</summary>
    public void DropRest()
    {
        if (Launched == 0) Finish();
        else Lanes = Lanes[..Mathf.Min(Launched, Lanes.Length)];
    }

    public void Finish()
    {
        if (_finishing || !IsInsideTree()) return;
        _finishing = true;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.2);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += (float)delta;
        for (int i = 0; i < Launched; i++) _front[i] += Speed * (float)delta;
        if (Launched >= Lanes.Length && Launched > 0 && _front[Launched - 1] >= Area.Size.X) Finish();
        QueueRedraw();
    }

    /// <summary>The strip of the room between two distances from the wall, at a lane's height.</summary>
    private Rect2 Strip(float from, float to, float top, float bottom)
    {
        from = Mathf.Clamp(from, 0f, Area.Size.X);
        to = Mathf.Clamp(to, 0f, Area.Size.X);
        float x = FromLeft ? Area.Position.X + from : Area.End.X - to;
        return new Rect2(ToLocal(new Vector2(x, top)), new Vector2(to - from, bottom - top));
    }

    public override void _Draw()
    {
        for (int i = 0; i < Lanes.Length; i++)
        {
            float top = Lanes[i] - LaneWidth / 2f, bottom = Lanes[i] + LaneWidth / 2f;
            // Where this lane counts: ahead of its own wave, behind the one before it
            float near = i < Launched ? _front[i] : 0f;
            float far = i == 0 ? Area.Size.X : i <= Launched ? _front[i - 1] : 0f;
            if (i == 0 && Launched == 0)
            {
                var red = new Color(Danger, 0.05f + 0.13f * Charge);
                DrawRect(Strip(0f, Area.Size.X, Area.Position.Y, top), red);
                DrawRect(Strip(0f, Area.Size.X, bottom, Area.End.Y), red);
            }
            if (far > near) DrawLane(Strip(near, far, top, bottom), 0.5f + 0.5f * (Launched > 0 ? 1f : Charge));
            if (far < Area.Size.X && i >= Launched)
            {
                // Still to come: a dashed outline
                var next = Strip(far, Area.Size.X, top, bottom);
                for (float x = 0f; x < next.Size.X; x += 22f)
                    foreach (float y in new[] { next.Position.Y, next.End.Y })
                        DrawRect(new Rect2(next.Position.X + x, y - 1f, Mathf.Min(10f, next.Size.X - x), 2f), new Color(Safe, 0.5f));
            }
        }
    }

    private void DrawLane(Rect2 lane, float strength)
    {
        float pulse = 0.85f + 0.15f * Mathf.Sin(_time * 9f);
        DrawRect(lane, new Color(Safe, 0.20f * strength * pulse));
        foreach (float y in new[] { lane.Position.Y, lane.End.Y })
            DrawRect(new Rect2(lane.Position.X, y - 1.5f, lane.Size.X, 3f), new Color(Safe, 0.9f * strength));
    }
}
