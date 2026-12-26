using Godot;
using Veilbound.Systems;
using Veilbound.UI;

namespace Veilbound.Player;

/// <summary>
/// The mouse as a weapon: left button attacks towards the pointer, right button dashes. Not part of the input
/// actions on purpose: those only know "is it pressed", which also sees clicks on menus and a button still held
/// from one. This keeps its own state, filled from clicks that happen in play and cleared by a pause, by losing
/// the window and with the hero. Works in the attack mode "All Together" (<see cref="ShootingControlMode.Hybrid"/>).
/// </summary>
public partial class MouseAim : Node
{
    private const float TooClose = 10f;   // on the hero itself the pointer names no direction

    /// <summary>The left button is held since a click in play.</summary>
    public bool Held { get; private set; }
    /// <summary>Of mouse and arrows, the mouse was pressed last.</summary>
    public bool PressedLast { get; private set; }

    private Vector2 _aim = Vector2.Right;
    private ulong _dashAt;
    private Vector2? _debugPoint;

    public static bool Wanted => SettingsManager.Instance?.ShootingMode == ShootingControlMode.Hybrid;

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public override void _ExitTree() => AimCursor.Show(false);

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut) Clear();
    }

    /// <summary>Read before the controls, because the HUD's panels would swallow the click; a button under the pointer keeps it.</summary>
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton click)
        {
            if (click.ButtonIndex == MouseButton.Left && !click.Pressed) { Held = false; return; }
            if (!click.Pressed || !Wanted || GetTree().Paused || GetViewport().GuiGetHoveredControl() is BaseButton) return;
            if (click.ButtonIndex == MouseButton.Left) Held = PressedLast = true;
            else if (click.ButtonIndex == MouseButton.Right) _dashAt = Engine.GetPhysicsFrames() + 1;
        }
        else if (e.IsActionPressed(Names.ShootUp) || e.IsActionPressed(Names.ShootDown) || e.IsActionPressed(Names.ShootLeft) || e.IsActionPressed(Names.ShootRight))
            PressedLast = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        // A release the game never heard of (over another window) must not leave the hero firing
        if (GetTree().Paused || !Wanted || (Held && _debugPoint == null && !Input.IsMouseButtonPressed(MouseButton.Left))) Clear();
    }

    public override void _Process(double delta) =>
        AimCursor.Show(Wanted && !GetTree().Paused && GameManager.Instance?.IsRunActive == true);

    private void Clear()
    {
        Held = false;
        _dashAt = 0;
    }

    /// <summary>From where the attack starts to the pointer.</summary>
    public Vector2 Direction(Node2D hero, Vector2 from)
    {
        var way = (_debugPoint ?? hero.GetGlobalMousePosition()) - from;
        if (way.Length() > TooClose) _aim = way.Normalized();
        return _aim;
    }

    /// <summary>Was the right button just pressed? Like a key, the press is gone when the dash isn't ready.</summary>
    public bool TakeDash()
    {
        bool now = _dashAt != 0 && Engine.GetPhysicsFrames() <= _dashAt + 1;
        _dashAt = 0;
        return now;
    }

    /// <summary>Is the cross up instead of the arrow? (test helper)</summary>
    public bool DebugCross => AimCursor.Shown;

    /// <summary>A bot's hand: holds the button with the pointer at this place in the world (test helper).</summary>
    public void DebugHold(Vector2 point, bool held)
    {
        _debugPoint = point;
        if (held && !Held) PressedLast = true;
        Held = held;
    }
}
