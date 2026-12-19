using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// Replaces emoji and symbols in every UI text with pixel glyphs, without touching any string:
/// the hand-drawn glyphs in <see cref="UiGlyphs"/> are packed into a bitmap font that is added as
/// the first fallback of the UI fonts. Anything Pixelify Sans / Jacquard 12 lack ("💀", "⚔", "✦",
/// "▸"...) is drawn from it in the text's own colour, at whole-pixel scales (1x up to 17 px text,
/// 2x up to 29 px, 3x above), so the icons stay as crisp as the font.
///
/// Godot only keeps glyph colours for real colour font files, so these icons are monochrome by
/// design; full-colour pack icons are shown as textures where colour matters (HUD, item cards).
/// </summary>
public static class UiIcons
{
    private const int FixedSize = 12;   // font units per glyph cell; glyph art is 11 px
    private const int Ascent = 10;      // rows above the text baseline
    private const int Descent = 2;
    private const int Gap = 1;          // spacing on each side of a glyph
    private const float ShadeAlpha = 0.5f;

    private static FontFile _font;

    /// <summary>The icon font, or null before <see cref="Install"/>.</summary>
    public static FontFile Font => _font;

    /// <summary>Number of characters the icon font covers (aliases included).</summary>
    public static int Count { get; private set; }

    /// <summary>
    /// Builds the icon font and puts it first in each UI font's fallbacks. System font fallback is
    /// switched off on those fonts: Godot otherwise sends emoji straight to the system emoji font,
    /// skipping the icons. Extra fallbacks (e.g. Pixelify Sans behind Jacquard) follow the icons.
    /// </summary>
    public static void Install(Font[] uiFonts, Font[] extraFallbacks = null)
    {
        _font ??= Build();

        foreach (var uiFont in uiFonts)
        {
            if (uiFont == null) continue;
            var fallbacks = new Godot.Collections.Array<Font> { _font };
            if (extraFallbacks != null)
                foreach (var extra in extraFallbacks)
                    if (extra != null && extra != uiFont) fallbacks.Add(extra);
            uiFont.Fallbacks = fallbacks;
            if (uiFont is FontFile ff) ff.AllowSystemFallback = false;
        }
        GD.Print($"[UiIcons] {Count} pixel icons installed as UI font fallback.");
    }

    private static FontFile Build()
    {
        // 1. Rasterise every glyph (trimmed to its used columns) into one atlas row by row
        var glyphImages = new Dictionary<int, Image>();
        foreach (var (key, rows) in UiGlyphs.Glyphs)
            glyphImages[char.ConvertToUtf32(key, 0)] = Rasterise(rows);

        const int atlasWidth = 256;
        int x = 1, y = 1;
        var rects = new Dictionary<int, Rect2I>();
        foreach (var (code, img) in glyphImages)
        {
            if (x + img.GetWidth() + 1 > atlasWidth) { x = 1; y += FixedSize; }
            rects[code] = new Rect2I(x, y, img.GetWidth(), img.GetHeight());
            x += img.GetWidth() + 1;
        }
        int atlasHeight = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)(y + FixedSize));
        var atlas = Image.CreateEmpty(atlasWidth, atlasHeight, false, Image.Format.Rgba8);
        foreach (var (code, rect) in rects)
            atlas.BlitRect(glyphImages[code], new Rect2I(Vector2I.Zero, rect.Size), rect.Position);

        // 2. A bitmap font: fixed 12-unit size, scaled only by whole numbers
        var font = new FontFile
        {
            FontName = "Veilbound Icons",
            FixedSize = FixedSize,
            FixedSizeScaleMode = TextServer.FixedSizeScaleMode.IntegerOnly,
            Antialiasing = TextServer.FontAntialiasing.None,
            Hinting = TextServer.Hinting.None,
            SubpixelPositioning = TextServer.SubpixelPositioning.Disabled,
            GenerateMipmaps = false,
            AllowSystemFallback = false
        };
        var size = new Vector2I(FixedSize, 0);
        font.SetCacheAscent(0, FixedSize, Ascent);
        font.SetCacheDescent(0, FixedSize, Descent);
        font.SetTextureImage(0, size, 0, atlas);

        void AddGlyph(int code, Rect2I rect)
        {
            font.SetGlyphTextureIdx(0, size, code, 0);
            font.SetGlyphUVRect(0, size, code, new Rect2(rect.Position, rect.Size));
            font.SetGlyphSize(0, size, code, rect.Size);
            font.SetGlyphOffset(0, size, code, new Vector2(Gap, -Ascent));
            font.SetGlyphAdvance(0, FixedSize, code, new Vector2(rect.Size.X + Gap * 2, 0));
        }

        foreach (var (code, rect) in rects) AddGlyph(code, rect);
        int count = rects.Count;
        foreach (var (alias, target) in UiGlyphs.Aliases)
        {
            if (!rects.TryGetValue(char.ConvertToUtf32(target, 0), out var rect)) continue;
            AddGlyph(char.ConvertToUtf32(alias, 0), rect);
            count++;
        }

        // Emoji variation selectors / joiners: zero-width, so "❤️" draws just the heart.
        foreach (int invisible in new[] { 0xFE0E, 0xFE0F, 0x200D })
        {
            font.SetGlyphTextureIdx(0, size, invisible, -1);
            font.SetGlyphAdvance(0, FixedSize, invisible, Vector2.Zero);
        }

        Count = count;
        return font;
    }

    private static Image Rasterise(string[] rows)
    {
        int width = 0;
        foreach (var row in rows) width = Mathf.Max(width, row.Length);

        // Trim empty columns on both sides
        int first = width, last = -1;
        foreach (var row in rows)
            for (int i = 0; i < row.Length; i++)
                if (row[i] != '.') { first = Mathf.Min(first, i); last = Mathf.Max(last, i); }
        if (last < first) { first = 0; last = 0; }

        int w = last - first + 1, h = rows.Length;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int ry = 0; ry < h; ry++)
            for (int rx = 0; rx < w; rx++)
            {
                int col = first + rx;
                char c = col < rows[ry].Length ? rows[ry][col] : '.';
                float a = c == '#' ? 1f : c == '+' ? ShadeAlpha : 0f;
                img.SetPixel(rx, ry, new Color(1, 1, 1, a));
            }
        return img;
    }
}
