using Godot;

namespace Veilbound.UI;

/// <summary>
/// Keeps the keyboard and the gamepad inside an open window. Godot's focus search ignores what covers a control, so the arrow keys
/// would walk into the menu behind it, and Enter would press something nobody sees.
/// </summary>
public partial class FocusKeeper : Node
{
    private Control _window, _last;
    private Viewport _viewport;

    public static void KeepIn(Control window) => window.AddChild(new FocusKeeper { Name = "FocusKeeper", _window = window });

    public override void _EnterTree()
    {
        _viewport = GetViewport();
        _viewport.GuiFocusChanged += OnFocus;
    }

    public override void _ExitTree() => _viewport.GuiFocusChanged -= OnFocus;

    private void OnFocus(Control now)
    {
        if (!_window.IsVisibleInTree()) return;
        if (_window.IsAncestorOf(now)) _last = now;
        else if (IsInstanceValid(_last) && _last.IsVisibleInTree()) _last.CallDeferred(Control.MethodName.GrabFocus);
    }
}
