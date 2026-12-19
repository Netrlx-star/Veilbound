using Godot;

namespace Veilbound.UI;

/// <summary>
/// Pixel art for the HUD, drawn at exactly 2x so it stays crisp.
/// Hearts are 13x12 art pixels (26x24 on screen); each half can be red (health), gold (Blood Rally:
/// health you can win back) or empty.
/// </summary>
public static class HudArt
{
    // 'o' outline, 'f' fill, 'S' shine, 'd' shade
    private static readonly string[] HeartRows =
    {
        "..ooo...ooo..",
        ".oSSfo.offfo.",
        "oSSfffoffffdo",
        "oSffffffffddo",
        "offfffffffddo",
        "offfffffffddo",
        ".offfffffddo.",
        "..offfffddo..",
        "...offfddo...",
        "....offdo....",
        ".....odo.....",
        "......o......",
    };

    private enum Half { Empty, Red, Gold }

    private static readonly Color Outline = new(0.10f, 0.02f, 0.04f);
    private static readonly Color[] Red = { new(0.86f, 0.13f, 0.20f), new(1.0f, 0.62f, 0.66f), new(0.55f, 0.06f, 0.12f) };
    private static readonly Color[] Gold = { new(0.98f, 0.68f, 0.20f), new(1.0f, 0.90f, 0.55f), new(0.74f, 0.42f, 0.08f) };
    private static readonly Color[] Empty = { new(0.17f, 0.08f, 0.11f, 0.9f), new(0.22f, 0.11f, 0.15f, 0.9f), new(0.11f, 0.05f, 0.07f, 0.9f) };


    /// <summary>
    /// Heart for a HUD state: 0 empty, 1 left half red, 2 full red, 3 red + gold half,
    /// 4 full gold, 5 left half gold (the same states as before).
    /// </summary>
    public static Texture2D Heart(int state)
    {
        state = Mathf.Clamp(state, 0, 5);
        if (_hearts[state] != null) return _hearts[state];

        (Half left, Half right) = state switch
        {
            1 => (Half.Red, Half.Empty),
            2 => (Half.Red, Half.Red),
            3 => (Half.Red, Half.Gold),
            4 => (Half.Gold, Half.Gold),
            5 => (Half.Gold, Half.Empty),
            _ => (Half.Empty, Half.Empty)
        };

        const int s = 2, w = 13, h = 12;
        var img = Image.CreateEmpty(w * s, h * s, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char ch = HeartRows[y][x];
                if (ch == '.') continue;
                Color c;
                if (ch == 'o') c = Outline;
                else
                {
                    var pal = (x <= 6 ? left : right) switch { Half.Red => Red, Half.Gold => Gold, _ => Empty };
                    c = ch switch { 'S' => pal[1], 'd' => pal[2], _ => pal[0] };
                }
                img.FillRect(new Rect2I(x * s, y * s, s, s), c);
            }
        return _hearts[state] = ImageTexture.CreateFromImage(img);
    }

    // One texture per heart state, shared by every heart on screen
    private static readonly ImageTexture[] _hearts = new ImageTexture[6];

    /// <summary>
    /// Releases the cached textures at shutdown (GameManager._ExitTree), so Godot doesn't report them
    /// as leaked: C# wrappers of Godot resources are otherwise only released by the garbage collector.
    /// </summary>
    public static void ReleaseCache()
    {
        for (int i = 0; i < _hearts.Length; i++) { _hearts[i]?.Dispose(); _hearts[i] = null; }
    }
}
