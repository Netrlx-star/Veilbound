using Godot;

namespace Veilbound.Rooms;

/// <summary>
/// Subtle cracked-stone marker drawn on a wall that hides a secret room.
/// A bomb exploding nearby blows it open (see Room.TryRevealSecretNear).
/// </summary>
public partial class SecretWallCrack : Node2D
{
    public string Direction { get; set; } = "top";

    private float _shimmer;

    public override void _Ready()
    {
        ZIndex = 2;
        AddToGroup("secret_walls");
        _shimmer = (float)GD.RandRange(0.0, Mathf.Tau);
    }

    public override void _Process(double delta)
    {
        _shimmer += (float)delta * 1.6f;
        QueueRedraw();
    }

    public override void _Draw()
    {
        // Faint violet seep so observant players notice it, plus dark jagged cracks
        float glow = 0.10f + 0.06f * Mathf.Sin(_shimmer);
        DrawCircle(Vector2.Zero, 26.0f, new Color(0.55f, 0.30f, 0.85f, glow));

        var crack = new Color(0.05f, 0.03f, 0.06f, 0.85f);
        var highlight = new Color(0.75f, 0.70f, 0.80f, 0.35f);

        Vector2[] main = { new(-22, -8), new(-12, -2), new(-6, -10), new(2, -1), new(9, -7), new(16, 2), new(23, -3) };
        Vector2[] branch1 = { new(-6, -10), new(-3, -18) };
        Vector2[] branch2 = { new(2, -1), new(5, 9), new(1, 15) };
        Vector2[] branch3 = { new(16, 2), new(19, 12) };

        bool vertical = Direction == "left" || Direction == "right";
        foreach (var line in new[] { main, branch1, branch2, branch3 })
        {
            var pts = new Vector2[line.Length];
            for (int i = 0; i < line.Length; i++)
            {
                pts[i] = vertical ? new Vector2(line[i].Y, line[i].X) : line[i];
            }
            DrawPolyline(pts, crack, 2.2f);
            for (int i = 0; i < pts.Length; i++) pts[i] += new Vector2(1, 1);
            DrawPolyline(pts, highlight, 1.0f);
        }
    }
}
