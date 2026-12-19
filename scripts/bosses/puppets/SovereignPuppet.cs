using Godot;

namespace Veilbound.Bosses.Puppets;

/// <summary>
/// The Veil Sovereign's wings and hover: two feathered wing sprites pivoting at the shoulders behind
/// the body (the body texture is drawn without wings), flapping slowly while it glides, plus a gentle
/// hovering bob of the whole figure.
/// Poses: Spread (wings raised wide, beating fast: rings, ascending, sweep windup) and Folded (swept
/// down and back for a charge). The wings use the boss sprite's shader, so they share its gold
/// outline, hit flash and death dissolve.
/// </summary>
public partial class SovereignPuppet : Node2D
{
    public enum Pose { Normal, Spread, Folded }

    // Shoulder joints in body-texture pixels (64x64, centred)
    private static readonly Vector2 LeftShoulder = new(26 - 32, 24 - 32);
    private static readonly Vector2 RightShoulder = new(37 - 32, 24 - 32);

    private Sprite2D _left, _right, _body;
    private float _time;
    private float _spread, _folded;
    private Pose _pose = Pose.Normal;
    private float _poseTimer;

    /// <summary>Holds a pose for <paramref name="seconds"/>, then eases back to Normal.</summary>
    public void SetPose(Pose pose, float seconds)
    {
        _pose = pose;
        _poseTimer = seconds;
    }

    public override void _Ready()
    {
        _body = GetParent() as Sprite2D;
        UseParentMaterial = true; // wings go through the body's actor shader (outline, flash, dissolve)
        var tex = Systems.AssetGenerator.SovereignWingTexture;

        // Left wing: its shoulder is the image's top-right corner (31, 1)
        _left = new Sprite2D
        {
            Name = "WingLeft", Texture = tex, Centered = false, Offset = new Vector2(-31, -1),
            Position = LeftShoulder, UseParentMaterial = true, TextureFilter = TextureFilterEnum.Nearest
        };
        // Right wing: the same image flipped; its shoulder is then the top-left corner (0, 1)
        _right = new Sprite2D
        {
            Name = "WingRight", Texture = tex, Centered = false, FlipH = true, Offset = new Vector2(0, -1),
            Position = RightShoulder, UseParentMaterial = true, TextureFilter = TextureFilterEnum.Nearest
        };
        AddChild(_left);
        AddChild(_right);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;

        if (_poseTimer > 0f) { _poseTimer -= dt; if (_poseTimer <= 0f) _pose = Pose.Normal; }
        _spread = Mathf.MoveToward(_spread, _pose == Pose.Spread ? 1f : 0f, dt * 5f);
        _folded = Mathf.MoveToward(_folded, _pose == Pose.Folded ? 1f : 0f, dt * 7f);

        // Flap: slow glide beat normally, fast and wide when spread, almost still when folded
        float rate = Mathf.Lerp(3.0f, 10.0f, _spread);
        float amp = Mathf.Lerp(0.14f, 0.30f, _spread) * (1f - 0.85f * _folded);
        float baseAngle = 0.38f * _spread - 0.55f * _folded;  // + raises the wings, - sweeps them down
        float angle = baseAngle + Mathf.Sin(_time * rate) * amp;
        float scaleX = 1f + 0.15f * _spread - 0.25f * _folded;

        // Positive rotation raises the left wing (its tip points left); the right wing mirrors it
        _left.Rotation = angle;
        _right.Rotation = -angle;
        _left.Scale = _right.Scale = new Vector2(scaleX, 1f);

        // Hover: the whole figure bobs; the wings follow the body's drawn offset
        if (_body != null)
        {
            float bob = Mathf.Round(Mathf.Sin(_time * 2.2f) * 2f * (1f - _folded));
            _body.Offset = new Vector2(0, bob + Mathf.Round(EntranceOffset));
            Position = _body.Offset;
        }
    }

    /// <summary>Extra height above the floor, animated by the boss's entrance (0 = landed).</summary>
    [Export] public float EntranceOffset { get; set; }
}
