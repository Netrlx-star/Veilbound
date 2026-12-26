using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// Veilbound's typefaces and the reader-comfort settings built on them:
///  - The project UI font is <c>assets/ui/ui_font.tres</c>, a FontVariation whose base font is
///    swapped live between Tiny5 (pixel, OFL, has Cyrillic) and the system UI font (Settings → Font).
///    Tiny5 was chosen over Pixelify Sans because Pixelify's small "5"/"S" and "B"/"G"/"6" look alike.
///  - Jacquard 12: gothic blackletter pixel font for big titles, boss names and banners.
///  - Text size (Settings → Text Size) scales every UI label/button/field; titles keep their crisp
///    12-px-grid sizes.
/// If a font file is missing, labels simply keep the default font.
/// </summary>
public static class UiFonts
{
    public enum FontChoice { Pixel, Clear }
    public enum TextSize { Small, Normal, Large }

    private const string TitlePath = "res://assets/third_party/fonts/Jacquard12-Regular.ttf";
    private const string PixelPath = "res://assets/third_party/fonts/Tiny5.ttf";
    private const string UiFontPath = "res://assets/ui/ui_font.tres";

    private static Font _title;
    private static bool _titleLoaded;
    private static FontVariation _uiFont;
    private static Font _pixel;
    private static SystemFont _clear;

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

    /// <summary>The system UI font used by the "Clear" setting (Segoe UI on Windows).</summary>
    private static SystemFont Clear => _clear ??= new SystemFont
    {
        FontNames = new[] { "Segoe UI", "Arial", "Noto Sans", "DejaVu Sans", "Liberation Sans" },
        FontWeight = 600,
        Antialiasing = TextServer.FontAntialiasing.Gray,
        Hinting = TextServer.Hinting.Light,
        AllowSystemFallback = false   // emoji must reach the pixel icon font, not the system emoji font
    };

    /// <summary>
    /// Called once at startup: packs the pixel icons into a font and adds it as the first fallback of
    /// every UI font (so emoji in any label are drawn as pixel icons, see UiIcons), then applies the
    /// saved font choice.
    /// </summary>
    public static void InstallIcons()
    {
        _pixel = ResourceLoader.Exists(PixelPath) ? GD.Load<Font>(PixelPath) : null;
        if (_pixel == null) return; // without the pixel font, keep Godot's default font + system emoji
        _uiFont = ResourceLoader.Exists(UiFontPath) ? GD.Load<FontVariation>(UiFontPath) : null;

        var fonts = new List<Font> { _pixel, Clear };
        if (_uiFont != null) fonts.Add(_uiFont);
        if (ThemeDB.FallbackFont is Font themeFont && !fonts.Contains(themeFont) && themeFont != Title) fonts.Add(themeFont);
        UiIcons.Install(fonts.ToArray());

        // Titles: icons first, then the UI font (covers Cyrillic and "½" that Jacquard 12 lacks).
        // Only the title font gets the UI font as a fallback: the others would form a loop.
        if (Title != null) UiIcons.Install(new[] { Title }, new[] { (Font)_uiFont ?? _pixel });
    }

    /// <summary>Swaps the UI font's base between the pixel font and the clear system font, live.</summary>
    public static void ApplyFontChoice(FontChoice choice, SceneTree tree)
    {
        if (_uiFont == null || _pixel == null) return;
        Font target = choice == FontChoice.Clear ? Clear : _pixel;
        if (_uiFont.BaseFont == target) return;
        _uiFont.BaseFont = target;
        RefreshAll(tree);
    }

    // ── Text size ──────────────────────────────────────────────────────────

    public const int SmallestText = 12;
    private const string BaseMeta = "vb_base_font_size";
    private const string ScaledMeta = "vb_scaled_font_size";

    /// <summary>Current text size factor (Small 0.85, Normal 1, Large 1.25).</summary>
    public static float TextScale { get; private set; } = 1f;

    public static float FactorFor(TextSize size) => size switch
    {
        TextSize.Small => 0.85f,
        TextSize.Large => 1.25f,
        _ => 1f
    };

    /// <summary>Hooks the scene tree so every UI control entering it gets the current text size.</summary>
    public static void InstallTextScaling(SceneTree tree)
    {
        if (tree == null) return;
        tree.NodeAdded += node =>
        {
            // Deferred: scene scripts often set their font sizes in _Ready, right after entering
            if (node is Control c) Callable.From(() => ApplyTextScale(c)).CallDeferred();
        };
    }

    /// <summary>Sets the text size for the whole UI, live.</summary>
    public static void SetTextSize(TextSize size, SceneTree tree)
    {
        TextScale = FactorFor(size);
        RefreshAll(tree);
    }

    /// <summary>Re-applies text size to every control and makes all text re-shape (font swaps).</summary>
    private static void RefreshAll(SceneTree tree)
    {
        if (tree?.Root == null) return;
        foreach (var c in AllControls(tree.Root)) ApplyTextScale(c);
        tree.Root.PropagateNotification((int)Control.NotificationThemeChanged);
    }

    private static IEnumerable<Control> AllControls(Node n)
    {
        if (n is Control c) yield return c;
        foreach (Node child in n.GetChildren())
            foreach (var cc in AllControls(child)) yield return cc;
    }

    /// <summary>
    /// Scales one control's font size by <see cref="TextScale"/>, remembering the size its own code
    /// asked for, so changing the setting (or the code changing the size later) never compounds.
    /// </summary>
    public static void ApplyTextScale(Control c)
    {
        if (c == null || !GodotObject.IsInstanceValid(c)) return;
        string key = c switch
        {
            RichTextLabel => "normal_font_size",
            Label or Button or LineEdit or TextEdit => "font_size",
            _ => null
        };
        if (key == null) return;
        // Gothic titles keep their sizes: Jacquard 12 is only crisp on its 12 px grid
        if (Title != null && c.HasThemeFontOverride("font") && c.GetThemeFont("font") == Title) return;

        int current = c.GetThemeFontSize(key);
        if (current <= 0) return;
        int baseSize = current;
        if (c.HasMeta(ScaledMeta) && (int)c.GetMeta(ScaledMeta) == current)
            baseSize = (int)c.GetMeta(BaseMeta); // unchanged since we scaled it: keep the original

        // 12 px on the 1280x720 canvas is 18 px at 1080p, the smallest size that is easy to read; Small is the player's own choice
        int scaled = Mathf.Max(TextScale >= 1f ? SmallestText : 6, Mathf.RoundToInt(baseSize * TextScale));
        c.SetMeta(BaseMeta, baseSize);
        c.SetMeta(ScaledMeta, scaled);
        if (scaled != current) c.AddThemeFontSizeOverride(key, scaled);
    }

    // ── Titles ─────────────────────────────────────────────────────────────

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
        // Measure from the size the label's code asked for, not a text-size-scaled one
        int size = label.HasMeta(BaseMeta) ? (int)label.GetMeta(BaseMeta)
            : label.HasThemeFontSizeOverride("font_size") ? label.GetThemeFontSize("font_size")
            : label.GetThemeDefaultFontSize();
        label.AddThemeFontOverride("font", Title);
        if (size <= 0) return;

        int snapped = Mathf.Max(TitleGrid * 2, Mathf.RoundToInt(size * sizeScale / TitleGrid) * TitleGrid);
        label.AddThemeFontSizeOverride("font_size", snapped);
    }
}
