using Godot;

namespace Veilbound.UI;

/// <summary>
/// Pixel shields next to the hearts, one per Ward the player has (a Ward absorbs one hit).
/// Hidden when the player has none and gains none from rooms. Added to the HUD by HudSkin.
/// </summary>
public partial class WardDisplay : Control
{
    private int _shown = -1, _regen = -1;
    private const int Size = 22;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(0, Size);
    }

    public override void _Process(double delta)
    {
        var s = Player.PlayerController.Instance?.Stats;
        int wards = s?.Wards ?? 0, regen = s?.RegenWards ?? 0;
        if (wards == _shown && regen == _regen) return;
        _shown = wards; _regen = regen;
        int slots = Mathf.Max(wards, regen);
        CustomMinimumSize = new Vector2(slots * (Size + 2), Size);
        Visible = slots > 0;
        QueueRedraw();
    }

    public override void _Draw()
    {
        int slots = Mathf.Max(_shown, _regen);
        for (int i = 0; i < slots; i++)
        {
            bool full = i < _shown;
            DrawShield(new Vector2(i * (Size + 2), 0), full);
        }
    }

    /// <summary>A 11×11 pixel shield at 2x: silver rim, pale blue face (empty = dark outline).</summary>
    private void DrawShield(Vector2 o, bool full)
    {
        string[] rows =
        {
            "..#######..",
            ".#.......#.",
            "#.........#",
            "#.........#",
            "#.........#",
            "#.........#",
            ".#.......#.",
            ".#.......#.",
            "..#.....#..",
            "...#...#...",
            "....###...."
        };
        var rim = full ? new Color(0.88f, 0.92f, 1f) : new Color(0.35f, 0.38f, 0.48f, 0.9f);
        var face = new Color(0.45f, 0.62f, 0.95f);
        var ink = new Color(0.03f, 0.02f, 0.05f, 0.9f);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                if (c == '#')
                {
                    DrawRect(new Rect2(o + new Vector2(x * 2 - 1, y * 2 - 1), new Vector2(4, 4)), ink); // outline
                }
            }
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                char c = rows[y][x];
                if (c == '#') DrawRect(new Rect2(o + new Vector2(x * 2, y * 2), new Vector2(2, 2)), rim);
                else if (full && IsInside(rows, x, y))
                {
                    var col = y < 3 ? face.Lightened(0.25f) : face;
                    DrawRect(new Rect2(o + new Vector2(x * 2, y * 2), new Vector2(2, 2)), col);
                }
            }
    }

    /// <summary>True for a '.' cell enclosed by '#' on its row.</summary>
    private static bool IsInside(string[] rows, int x, int y)
    {
        string row = rows[y];
        int left = row.IndexOf('#'), right = row.LastIndexOf('#');
        return row[x] == '.' && x > left && x < right;
    }
}
