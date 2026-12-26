using Godot;

namespace Veilbound.UI;

/// <summary>During a run the pointer is a slim light cross with a dark edge; menus keep the arrow.
/// It is the system's own pointer with another picture, so it never lags behind the hand.</summary>
public static class AimCursor
{
    private const int Size = 25, Middle = Size / 2, From = 4, To = 10;   // the arms leave the middle free
    private static bool _shown;
    private static ImageTexture _cross;

    public static void Show(bool on)
    {
        if (on == _shown || DisplayServer.GetName() == "headless") { _shown = on; return; }
        _shown = on;
        if (on) Input.SetCustomMouseCursor(_cross ??= Draw(), Input.CursorShape.Arrow, new Vector2(Middle, Middle));
        else
        {
            Input.SetCustomMouseCursor(null);
            _cross = null;   // nothing may be left when the game closes
        }
    }

    /// <summary>For tests, which have no pointer.</summary>
    public static bool Shown => _shown;

    private static ImageTexture Draw()
    {
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        foreach (var way in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
            for (int i = From - 1; i <= To + 1; i++)
                for (int side = -1; side <= 1; side++)
                    image.SetPixelv(new Vector2I(Middle, Middle) + way * i + new Vector2I(way.Y, way.X) * side, new Color(0.04f, 0.02f, 0.07f, 0.9f));
        foreach (var way in new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right })
            for (int i = From; i <= To; i++) image.SetPixelv(new Vector2I(Middle, Middle) + way * i, new Color(0.97f, 0.95f, 1f));
        image.SetPixel(Middle, Middle, new Color(0.97f, 0.95f, 1f));
        return ImageTexture.CreateFromImage(image);
    }
}
