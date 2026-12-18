using Godot;

namespace Veilbound.UI;

/// <summary>
/// Veilbound's typefaces (OFL, in assets/third_party/fonts):
///  - Pixelify Sans: default UI font, set project-wide (gui/theme/custom_font), has Cyrillic
///  - Jacquard 12: gothic blackletter pixel font for big titles, boss names and banners
/// If a font file is missing, labels simply keep the default font.
/// </summary>
public static class UiFonts
{
    private const string TitlePath = "res://assets/third_party/fonts/Jacquard12-Regular.ttf";
    private static Font _title;
    private static bool _titleLoaded;

    /// <summary>The gothic title font, or null if it isn't installed.</summary>
    public static Font Title
    {
        get
        {
            if (!_titleLoaded)
            {
                _titleLoaded = true;
                _title = ResourceLoader.Exists(TitlePath) ? GD.Load<Font>(TitlePath) : null;
            }
            return _title;
        }
    }

    /// <summary>Jacquard 12 is drawn on a 12-pixel grid: only multiples of 12 render crisp.</summary>
    private const int TitleGrid = 12;

    /// <summary>
    /// Switches a label to the gothic title font. Blackletter reads smaller than the default font,
    /// so the size is scaled up (<paramref name="sizeScale"/>) and snapped to a multiple of 12
    /// (minimum 24) so the pixel letters stay sharp.
    /// </summary>
    public static void ApplyTitle(Label label, float sizeScale = 1.25f)
    {
        if (label == null || Title == null) return;
        label.AddThemeFontOverride("font", Title);

        int size = label.HasThemeFontSizeOverride("font_size")
            ? label.GetThemeFontSize("font_size")
            : label.GetThemeDefaultFontSize();
        if (size <= 0) return;

        int snapped = Mathf.Max(TitleGrid * 2, Mathf.RoundToInt(size * sizeScale / TitleGrid) * TitleGrid);
        label.AddThemeFontSizeOverride("font_size", snapped);
    }
}
