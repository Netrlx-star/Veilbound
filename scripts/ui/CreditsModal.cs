using Godot;

namespace Veilbound.UI;

/// <summary>
/// In-game credits window (opened from the main menu). Mirrors CREDITS.md: keep the two in step when
/// an asset pack is added or removed.
/// </summary>
public partial class CreditsModal : Control
{
    private static readonly Color Gold = new(1.0f, 0.85f, 0.38f);
    private static readonly Color Text = new(0.86f, 0.83f, 0.93f);
    private static readonly Color Dim = new(0.62f, 0.58f, 0.72f);

    /// <summary>(heading, entries) — each entry is "name|detail".</summary>
    private static readonly (string Heading, string[] Entries)[] Sections =
    {
        ("A GAME BY", new[]
        {
            "Netrlx-star|Design, programming, procedural art, lighting, shaders, pixel UI glyphs and procedural audio",
            "Diploma project|PGEE \"Konstantin Fotinov\" · Applied Programming · 2026"
        }),
        ("ENGINE AND LIBRARIES", new[]
        {
            "Godot Engine 4.7 (.NET)|MIT License · Juan Linietsky, Ariel Manzur and contributors",
            "Microsoft.Data.Sqlite|MIT License · .NET Foundation"
        }),
        ("CHARACTERS, ENEMIES AND TILES", new[]
        {
            "CraftPix.net free packs|Top-Down Swordsman (Bladesmith) · Free Wizard (Wanderer, Pyre Acolyte, Stormcantor) · Free Knight (Vow-Keeper) · Free Ninja (Tithe Warden, Sundered) · Free Samurai (Sundered) · Free Yokai (Mummer) · Top-Down Vampires · Top-Down Slimes · Dungeon and Undead tilesets"
        }),
        ("ICONS", new[]
        {
            "Kyrise's Free 16x16 RPG Icon Pack|by Kyrise · CC BY 4.0 · relics, active items, coins and keys",
            "Shikashi's Fantasy Icons Pack v2|by Matt Firth (shikashipx) · based on game-icons.net designs (CC BY 3.0)"
        }),
        ("FONTS", new[]
        {
            "Tiny5|by The Tiny5 Project Authors · SIL Open Font License 1.1",
            "Jacquard 12|by The Soft Type Project Authors · SIL Open Font License 1.1"
        }),
    };

    private PanelContainer _panel;
    private ScrollContainer _scroll;

    public override void _Ready()
    {
        Name = "CreditsModal";
        // Anchors AND offsets: SetAnchorsPreset alone keeps the current (zero) rect once in the tree
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        ZIndex = 90;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.72f), MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);

        _panel = new PanelContainer { CustomMinimumSize = new Vector2(620, 560) };
        _panel.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.07f, 0.05f, 0.10f, 0.97f),
            BorderColor = new Color(0.85f, 0.70f, 0.30f, 0.9f),
            ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 18, ContentMarginBottom = 18
        });
        _panel.SetAnchorsPreset(LayoutPreset.Center);
        _panel.OffsetLeft = -310; _panel.OffsetRight = 310;
        _panel.OffsetTop = -280; _panel.OffsetBottom = 280;
        AddChild(_panel);

        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 10);
        _panel.AddChild(root);

        var title = new Label { Text = "✦ CREDITS ✦", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 24);
        title.AddThemeColorOverride("font_color", Gold);
        UiFonts.ApplyTitle(title, 1.5f);
        root.AddChild(title);

        _scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        root.AddChild(_scroll);
        var bar = _scroll.GetVScrollBar();
        bar.AddThemeStyleboxOverride("scroll", new StyleBoxFlat { BgColor = new Color(0.04f, 0.03f, 0.06f, 0.9f), ContentMarginLeft = 3, ContentMarginRight = 3 });
        bar.AddThemeStyleboxOverride("grabber", new StyleBoxFlat { BgColor = new Color(0.55f, 0.45f, 0.25f, 0.9f) });
        bar.AddThemeStyleboxOverride("grabber_highlight", new StyleBoxFlat { BgColor = new Color(0.85f, 0.70f, 0.30f, 1f) });
        bar.AddThemeStyleboxOverride("grabber_pressed", new StyleBoxFlat { BgColor = new Color(1.0f, 0.85f, 0.38f, 1f) });

        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 4);
        _scroll.AddChild(list);

        foreach (var (heading, entries) in Sections)
        {
            var h = new Label { Text = heading };
            h.AddThemeFontSizeOverride("font_size", 15);
            h.AddThemeColorOverride("font_color", Gold);
            list.AddChild(h);

            foreach (var entry in entries)
            {
                var parts = entry.Split('|');
                var name = new Label { Text = "  " + parts[0], AutowrapMode = TextServer.AutowrapMode.WordSmart };
                name.AddThemeFontSizeOverride("font_size", 14);
                name.AddThemeColorOverride("font_color", Text);
                list.AddChild(name);
                if (parts.Length > 1)
                {
                    var detail = new Label { Text = "    " + parts[1], AutowrapMode = TextServer.AutowrapMode.WordSmart };
                    detail.AddThemeFontSizeOverride("font_size", 12);
                    detail.AddThemeColorOverride("font_color", Dim);
                    list.AddChild(detail);
                }
            }
            list.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        }

        var note = new Label
        {
            Text = "Full licence details: CREDITS.md and the licence files next to each asset.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        note.AddThemeFontSizeOverride("font_size", 11);
        note.AddThemeColorOverride("font_color", Dim);
        list.AddChild(note);

        var close = new Button { Text = "▸ RETURN", CustomMinimumSize = new Vector2(220, 38), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        close.AddThemeFontSizeOverride("font_size", 16);
        close.AddThemeStyleboxOverride("normal", Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(0.11f, 0.09f, 0.15f, 0.92f), new Color(0.85f, 0.70f, 0.30f, 0.85f)));
        var hover = Systems.AtmosphereGenerator.CreateGothicStyleBox(new Color(0.20f, 0.15f, 0.26f, 0.98f), new Color(1.0f, 0.88f, 0.40f, 1.0f));
        close.AddThemeStyleboxOverride("hover", hover);
        close.AddThemeStyleboxOverride("pressed", hover);
        close.AddThemeStyleboxOverride("focus", hover);
        close.Pressed += Close;
        root.AddChild(close);
    }

    public void Open()
    {
        Visible = true;
        UiAnim.PopPanel(this); // panel springs in as the window fades in
        _scroll.ScrollVertical = 0;
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0f, 0.18);
    }

    public void Close() => Visible = false;

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed("ui_cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
