using Godot;

namespace Veilbound.UI;

/// <summary>
/// Veilbound's typefaces (OFL, in assets/third_party/fonts):
///  - Tiny5: default UI font, set project-wide (gui/theme/custom_font), has Cyrillic. Chosen over
///    Pixelify Sans for readability: Pixelify's small "5"/"S" and "B"/"G"/"6" look alike.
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

    private const string BodyPath = "res://assets/third_party/fonts/Tiny5.ttf";

    /// <summary>
    /// Called once at startup: packs the manifest's UI icons into a font and adds it as a fallback
    /// of both UI fonts, so emoji in any label are drawn as pixel icons (see UiIcons).
    /// </summary>
    public static void InstallIcons()
    {
        Font body = ResourceLoader.Exists(BodyPath) ? GD.Load<Font>(BodyPath) : null;
        if (body == null) return; // without the pixel font, keep Godot's default font + system emoji

        // The project theme normally holds this same cached body-font instance; cover it if not.
        var fonts = new System.Collections.Generic.List<Font> { body, Title };
        if (ThemeDB.FallbackFont is Font themeFont && !fonts.Contains(themeFont)) fonts.Add(themeFont);

        // Icons first, then the body font (covers Cyrillic and "½" that Jacquard 12 lacks)
        UiIcons.Install(fonts.ToArray(), new[] { body });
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
