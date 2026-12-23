using Godot;

namespace Veilbound.UI;

/// <summary>
/// A new room brightens from a veil within 0.18 s instead of appearing in a hard cut. It only lies over the picture (under
/// the HUD): the room is there and the game runs from the first frame, and foes can be seen through it at once.
/// </summary>
public partial class RoomVeil : CanvasLayer
{
    public const float Seconds = 0.18f, Darkest = 0.6f;
    private static RoomVeil _instance;
    private ColorRect _rect;
    private ulong _since;

    public override void _Ready()
    {
        _instance = this;
        Layer = 8;
        ProcessMode = ProcessModeEnum.Always;
        _rect = new ColorRect { Name = "Veil", MouseFilter = Control.MouseFilterEnum.Ignore };
        _rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_rect);
        Rest();
    }

    public override void _ExitTree() { if (_instance == this) _instance = null; }

    public static void Drop()
    {
        if (_instance == null || !IsInstanceValid(_instance)) return;
        _instance._since = 0;   // counted from the first picture: building the room takes a moment
        _instance.Show(Darkest);
    }

    public override void _Process(double delta)
    {
        if (_since == 0) _since = Time.GetTicksUsec();
        float left = 1f - (Time.GetTicksUsec() - _since) / 1e6f / Seconds;   // real time: a hit pause must not hold it
        if (left <= 0f) Rest();
        else Show(Darkest * left * left);
    }

    private void Show(float dark)
    {
        _rect.Color = new Color(0.02f, 0.015f, 0.03f, dark);
        Visible = true;
        SetProcess(true);
    }

    private void Rest()
    {
        Visible = false;
        SetProcess(false);
    }

    /// <summary>How dark it is now (debug/test helper).</summary>
    public float DebugDark() => Visible ? _rect.Color.A : 0f;
}
