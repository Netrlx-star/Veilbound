using Godot;
using System;

namespace Veilbound.UI;

/// <summary>One question over a menu, before something is lost for good. "Keep it" has the focus, and Escape means the same.</summary>
public partial class AskFirst : Control
{
    private string _question = "", _yes = "";
    private Action _go;
    private Control _before;

    /// <summary>Starts a run at once, or asks first when a saved run would be deleted.</summary>
    public static void BeforeNewRun(Control over, Action go)
    {
        if (!Systems.SaveManager.HasSavedRun()) { go(); return; }
        Show(over, Systems.SaveManager.LoadRun() is { } run
            ? run.IsWon ? $"This ends your saved run on floor {run.CurrentFloor}. Your win stays, but its score is only sent if you continue and finish."
            : $"This ends your saved run on floor {run.CurrentFloor}."
            : "Your saved run is damaged and can't be opened. A new run deletes it.", "NEW RUN", go);
    }

    public static void Show(Control over, string question, string yes, Action go)
    {
        foreach (Node n in over.GetChildren()) if (n is AskFirst) return;   // a second press while it is open
        over.AddChild(new AskFirst { Name = "AskFirst", _question = question, _yes = yes, _go = go, _before = over.GetViewport().GuiGetFocusOwner() });
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ZIndex = 100;

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.72f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", new GothicStyleBox
        {
            BgColor = new Color(0.07f, 0.05f, 0.10f, 0.98f), BorderColor = new Color(0.85f, 0.70f, 0.30f, 0.9f),
            ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 22, ContentMarginBottom = 20
        });
        center.AddChild(panel);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 18);
        panel.AddChild(box);
        var text = new Label { Text = _question, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(400, 0) };
        text.AddThemeFontSizeOverride("font_size", 17);
        text.AddThemeColorOverride("font_color", new Color(0.92f, 0.88f, 0.97f));
        box.AddChild(text);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 14);
        box.AddChild(row);
        var keep = new Button { Name = "Keep", Text = "KEEP IT", CustomMinimumSize = new Vector2(170, 40) };
        var yes = new Button { Name = "Yes", Text = _yes, CustomMinimumSize = new Vector2(170, 40) };
        yes.AddThemeColorOverride("font_color", new Color(1.0f, 0.55f, 0.50f));
        row.AddChild(keep);
        row.AddChild(yes);
        // The arrows and Tab stay on these two: the menu behind is still there
        foreach (var (from, to) in new[] { (keep, yes), (yes, keep) })
        {
            from.FocusNeighborLeft = from.FocusNeighborRight = from.FocusNext = from.FocusPrevious = from.GetPathTo(to);
            from.FocusNeighborTop = from.FocusNeighborBottom = from.GetPathTo(from);
        }
        keep.Pressed += Close;
        yes.Pressed += () => { var go = _go; Close(); go(); };
        keep.GrabFocus();
    }

    private void Close()
    {
        if (IsQueuedForDeletion()) return;
        Hide();
        if (IsInstanceValid(_before) && _before.IsVisibleInTree()) _before.GrabFocus();
        QueueFree();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        GetViewport().SetInputAsHandled();
        Close();
    }
}
