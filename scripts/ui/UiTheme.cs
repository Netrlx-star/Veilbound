using Godot;
using System.Collections.Generic;

namespace Veilbound.UI;

/// <summary>
/// The game-wide gothic theme for every control that doesn't style itself: panels, buttons, check
/// boxes, sliders, option buttons and their popups, text fields, scroll bars and tooltips. Built in
/// code at startup (pixel icons included) and set on the root window, so menus, modals and the
/// HUD's CanvasLayers all inherit it. Controls with their own theme overrides keep them.
/// </summary>
public static class UiTheme
{
    // Palette (matches GothicStyleBox panels and the menu buttons)
    public static readonly Color Ink = new(0.06f, 0.04f, 0.09f, 0.96f);
    public static readonly Color Panel = new(0.09f, 0.07f, 0.13f, 0.96f);
    public static readonly Color Raised = new(0.13f, 0.10f, 0.18f, 0.95f);
    public static readonly Color Hover = new(0.20f, 0.15f, 0.28f, 0.98f);
    public static readonly Color Pressed = new(0.16f, 0.11f, 0.22f, 0.98f);
    public static readonly Color Border = new(0.44f, 0.37f, 0.56f, 0.90f);
    public static readonly Color Gold = new(0.92f, 0.76f, 0.34f, 1f);
    public static readonly Color GoldBright = new(1.0f, 0.88f, 0.45f, 1f);
    public static readonly Color Text = new(0.88f, 0.85f, 0.95f);
    public static readonly Color TextDim = new(0.56f, 0.52f, 0.64f);

    public static Theme Build()
    {
        var t = new Theme();

        // ── Panels & tooltips ──
        var panel = Frame(Panel, Border, 12, 10, ornate: true);
        t.SetStylebox("panel", "PanelContainer", panel);
        t.SetStylebox("panel", "Panel", panel);
        t.SetStylebox("panel", "TooltipPanel", Frame(Ink, Gold, 8, 5));
        t.SetColor("font_color", "TooltipLabel", Text);

        // ── Buttons (and everything built on them: CheckBox, OptionButton, MenuButton) ──
        var normal = Frame(Raised, Border, 12, 6);
        var hover = Frame(Hover, Gold, 12, 6);
        var pressed = Frame(Pressed, GoldBright, 12, 6);
        var disabled = Frame(new Color(0.08f, 0.07f, 0.10f, 0.8f), new Color(0.3f, 0.28f, 0.34f, 0.7f), 12, 6);
        foreach (var type in new[] { "Button", "OptionButton", "MenuButton" })
        {
            t.SetStylebox("normal", type, normal);
            t.SetStylebox("hover", type, hover);
            t.SetStylebox("pressed", type, pressed);
            t.SetStylebox("hover_pressed", type, pressed);
            t.SetStylebox("focus", type, Frame(new Color(0, 0, 0, 0), GoldBright, 12, 6)); // transparent fill: just the gold frame
            t.SetStylebox("disabled", type, disabled);
            t.SetColor("font_color", type, Text);
            t.SetColor("font_hover_color", type, GoldBright);
            t.SetColor("font_pressed_color", type, GoldBright);
            t.SetColor("font_focus_color", type, Text);
            t.SetColor("font_disabled_color", type, TextDim);
        }
        t.SetIcon("arrow", "OptionButton", Icon(DownArrow, Gold));
        t.SetConstant("arrow_margin", "OptionButton", 8);

        // CheckBox / CheckButton: flat rows with pixel tick boxes
        var empty = new StyleBoxEmpty { ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 2, ContentMarginBottom = 2 };
        var rowHover = new StyleBoxFlat { BgColor = new Color(0.20f, 0.15f, 0.28f, 0.45f), ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 2, ContentMarginBottom = 2 };
        foreach (var type in new[] { "CheckBox", "CheckButton" })
        {
            t.SetStylebox("normal", type, empty);
            t.SetStylebox("pressed", type, empty);
            t.SetStylebox("hover", type, rowHover);
            t.SetStylebox("hover_pressed", type, rowHover);
            t.SetStylebox("focus", type, new StyleBoxEmpty());
            t.SetColor("font_color", type, Text);
            t.SetColor("font_hover_color", type, GoldBright);
            t.SetColor("font_pressed_color", type, Text);
            t.SetColor("font_hover_pressed_color", type, GoldBright);
            t.SetConstant("h_separation", type, 8);
        }
        t.SetIcon("unchecked", "CheckBox", Icon(BoxUnchecked, Border, Ink));
        t.SetIcon("checked", "CheckBox", Icon(BoxChecked, Border, Ink, Gold));
        t.SetIcon("radio_unchecked", "CheckBox", Icon(RadioUnchecked, Border, Ink));
        t.SetIcon("radio_checked", "CheckBox", Icon(RadioChecked, Border, Ink, Gold));
        t.SetIcon("unchecked_disabled", "CheckBox", Icon(BoxUnchecked, TextDim, Ink));
        t.SetIcon("checked_disabled", "CheckBox", Icon(BoxChecked, TextDim, Ink, TextDim));

        // ── Popup menus (OptionButton lists) ──
        t.SetStylebox("panel", "PopupMenu", Frame(Ink, Gold, 6, 6));
        t.SetStylebox("hover", "PopupMenu", new StyleBoxFlat { BgColor = Hover, BorderColor = Gold, BorderWidthLeft = 2 });
        t.SetColor("font_color", "PopupMenu", Text);
        t.SetColor("font_hover_color", "PopupMenu", GoldBright);
        t.SetColor("font_disabled_color", "PopupMenu", TextDim);
        t.SetConstant("v_separation", "PopupMenu", 6);
        t.SetIcon("radio_checked", "PopupMenu", Icon(Diamond, Gold));
        t.SetIcon("radio_unchecked", "PopupMenu", Icon(Blank, Gold));
        t.SetIcon("checked", "PopupMenu", Icon(Diamond, Gold));
        t.SetIcon("unchecked", "PopupMenu", Icon(Blank, Gold));

        // ── Text fields ──
        foreach (var type in new[] { "LineEdit", "TextEdit" })
        {
            t.SetStylebox("normal", type, Frame(Ink, Border, 10, 6));
            t.SetStylebox("focus", type, Frame(Ink, Gold, 10, 6));
            t.SetStylebox("read_only", type, Frame(new Color(0.07f, 0.06f, 0.09f, 0.9f), TextDim, 10, 6));
            t.SetColor("font_color", type, Text);
            t.SetColor("font_placeholder_color", type, TextDim);
            t.SetColor("caret_color", type, GoldBright);
            t.SetColor("selection_color", type, new Color(0.92f, 0.76f, 0.34f, 0.35f));
        }

        // ── Sliders: dark inset track, gold fill, diamond grabber ──
        var track = new StyleBoxFlat
        {
            BgColor = Ink, BorderColor = Border,
            BorderWidthTop = 2, BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
            ContentMarginTop = 4, ContentMarginBottom = 4
        };
        var fill = new StyleBoxFlat
        {
            BgColor = new Color(0.72f, 0.56f, 0.22f), BorderColor = Gold,
            BorderWidthTop = 2, BorderWidthBottom = 2, BorderWidthLeft = 2,
            ContentMarginTop = 4, ContentMarginBottom = 4
        };
        t.SetStylebox("slider", "HSlider", track);
        t.SetStylebox("grabber_area", "HSlider", fill);
        t.SetStylebox("grabber_area_highlight", "HSlider", fill);
        t.SetIcon("grabber", "HSlider", Icon(Grabber, Ink, null, Gold));
        t.SetIcon("grabber_highlight", "HSlider", Icon(Grabber, Ink, null, GoldBright));
        t.SetIcon("grabber_disabled", "HSlider", Icon(Grabber, Ink, null, TextDim));

        // ── Scroll bars ──
        foreach (var type in new[] { "VScrollBar", "HScrollBar" })
        {
            bool v = type == "VScrollBar";
            var bar = new StyleBoxFlat { BgColor = new Color(0.04f, 0.03f, 0.06f, 0.9f) };
            if (v) { bar.ContentMarginLeft = 4; bar.ContentMarginRight = 4; } else { bar.ContentMarginTop = 4; bar.ContentMarginBottom = 4; }
            t.SetStylebox("scroll", type, bar);
            t.SetStylebox("scroll_focus", type, bar);
            t.SetStylebox("grabber", type, new StyleBoxFlat { BgColor = new Color(0.55f, 0.45f, 0.25f, 0.9f) });
            t.SetStylebox("grabber_highlight", type, new StyleBoxFlat { BgColor = Gold });
            t.SetStylebox("grabber_pressed", type, new StyleBoxFlat { BgColor = GoldBright });
        }

        // ── Misc ──
        t.SetColor("font_color", "Label", Text);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(Border, 0.6f), Thickness = 2 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = new Color(Border, 0.6f), Thickness = 2, Vertical = true });
        return t;
    }

    private static GothicStyleBox Frame(Color bg, Color border, int padX, int padY, bool ornate = false) => new()
    {
        BgColor = bg,
        BorderColor = border,
        Ornate = ornate,
        ContentMarginLeft = padX, ContentMarginRight = padX,
        ContentMarginTop = padY, ContentMarginBottom = padY
    };

    // ── Pixel icons: rows of chars, drawn at 2x. '#' = colour 1, '.' = fill (colour 2), '*' = accent (colour 3) ──

    private static readonly string[] BoxUnchecked =
    {
        "########",
        "#......#",
        "#......#",
        "#......#",
        "#......#",
        "#......#",
        "#......#",
        "########",
    };
    private static readonly string[] BoxChecked =
    {
        "########",
        "#......#",
        "#..**..#",
        "#.****.#",
        "#.****.#",
        "#..**..#",
        "#......#",
        "########",
    };
    private static readonly string[] RadioUnchecked =
    {
        "  ####  ",
        " #....# ",
        "#......#",
        "#......#",
        "#......#",
        "#......#",
        " #....# ",
        "  ####  ",
    };
    private static readonly string[] RadioChecked =
    {
        "  ####  ",
        " #....# ",
        "#..**..#",
        "#.****.#",
        "#.****.#",
        "#..**..#",
        " #....# ",
        "  ####  ",
    };
    private static readonly string[] Grabber =
    {
        "   ##   ",
        "  #**#  ",
        " #****# ",
        "#******#",
        "#******#",
        " #****# ",
        "  #**#  ",
        "   ##   ",
    };
    private static readonly string[] DownArrow =
    {
        "#######",
        " ##### ",
        "  ###  ",
        "   #   ",
    };
    private static readonly string[] Diamond =
    {
        "   #   ",
        "  ###  ",
        " ##### ",
        "  ###  ",
        "   #   ",
    };
    private static readonly string[] Blank = { "       " };

    /// <summary>Rasterises a pixel icon at 2x into a texture.</summary>
    private static ImageTexture Icon(string[] rows, Color c1, Color? c2 = null, Color? c3 = null)
    {
        const int s = 2;
        int w = 0; foreach (var r in rows) w = Mathf.Max(w, r.Length);
        var img = Image.CreateEmpty(w * s, rows.Length * s, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                Color? c = rows[y][x] switch { '#' => c1, '.' => c2, '*' => c3 ?? c1, _ => null };
                if (c is Color col) img.FillRect(new Rect2I(x * s, y * s, s, s), col);
            }
        return ImageTexture.CreateFromImage(img);
    }
}
