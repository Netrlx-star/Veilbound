using Godot;

namespace Veilbound.UI;

/// <summary>
/// The banner of a found item: small, and any key, mouse button or gamepad input closes it. The press is only looked at, never
/// taken, so the hero walks or attacks with it at once and goes on while it is held. A press right after the banner appears
/// counts too, but the banner stays for <see cref="MinShown"/>, or walking onto an item would close it unseen.
/// </summary>
public partial class ItemBannerCloser : Node
{
    public const float Width = 330f;
    public const float MinShown = 0.6f;

    private readonly HUD _hud;
    private readonly PanelContainer _banner;
    private float _shown;
    private bool _pressed;

    public ItemBannerCloser() { }

    public ItemBannerCloser(HUD hud, PanelContainer banner)
    {
        Name = "ItemBannerCloser";
        _hud = hud;
        _banner = banner;
    }

    /// <summary>Attaches it to the HUD and makes the banner small.</summary>
    public static void Attach(Node hud)
    {
        if (hud is not HUD h || h.FindChild("ItemBanner", true, false) is not PanelContainer banner) return;

        banner.CustomMinimumSize = new Vector2(Width, 0);
        banner.OffsetLeft = -Width / 2f;
        banner.OffsetRight = Width / 2f;
        banner.OffsetBottom = banner.OffsetTop;
        if (banner.FindChild("BannerMargin", true, false) is MarginContainer margin)
        {
            foreach (var side in new[] { "margin_left", "margin_right" }) margin.AddThemeConstantOverride(side, 8);
            foreach (var side in new[] { "margin_top", "margin_bottom" }) margin.AddThemeConstantOverride(side, 4);
        }
        if (banner.FindChild("BannerTitle", true, false) is Label title)
        {
            title.RemoveThemeFontOverride("font");   // the gothic letters can't be read this small
            title.AddThemeFontSizeOverride("font_size", 16);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;   // a long name may not widen it
        }
        if (banner.FindChild("BannerSubtitle", true, false) is Label text) text.AddThemeFontSizeOverride("font_size", 12);
        // Nothing left to aim at: a click anywhere closes it
        foreach (var name in new[] { "BannerDismissHint", "BannerCloseBtn" })
            if (banner.FindChild(name, true, false) is Control c) c.Visible = false;

        h.AddChild(new ItemBannerCloser(h, banner));
    }

    public override void _Ready()
    {
        if (_banner == null) return;
        // Setting its position keeps the height of a longer text before; let it shrink again
        _banner.MinimumSizeChanged += () => _banner.CallDeferred(Control.MethodName.ResetSize);
        // The HUD starts every showing at this height, also when one item follows another
        _banner.ItemRectChanged += () => { if (_banner.Position.Y < 36f) { _shown = 0f; _pressed = false; } };
    }

    public override void _Process(double delta)
    {
        if (_banner == null || !_banner.Visible) return;
        _shown += (float)delta;
        if (!_pressed || _shown < MinShown) return;
        _pressed = false;
        _hud.DismissItemBanner();
    }

    public override void _Input(InputEvent e)
    {
        if (_banner == null || !_banner.Visible) return;
        if (e is InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true }
            || e is InputEventJoypadMotion stick && Mathf.Abs(stick.AxisValue) > 0.5f)
            _pressed = true;
    }
}
