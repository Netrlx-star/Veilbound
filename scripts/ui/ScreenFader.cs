using Godot;

namespace Veilbound.UI;

/// <summary>
/// Fades through black between scenes (main menu ⇄ run) and fades the game in when it boots.
/// Lives under the GameManager autoload, so it survives scene changes; drawn above everything.
/// The tree is paused while the screen is dark, so nothing in the run can act mid-transition.
/// </summary>
public partial class ScreenFader : CanvasLayer
{
    public static ScreenFader Instance { get; private set; }

    private const double FadeOut = 0.25, FadeIn = 0.35;
    private ColorRect _veil;
    private bool _busy;
    /// <summary>A scene is changing (or the game still prepares): another change asked for now would be lost.</summary>
    public static bool Busy => IsInstanceValid(Instance) && Instance._busy;
    private Systems.EffectWarmup _warmup;   // while the game prepares its effects behind the dark screen
    private string _waiting;                // a scene asked for in the meantime
    private Control _bar;
    private ColorRect _barFill;
    private const float BarWidth = 360f;

    public override void _Ready()
    {
        Instance = this;
        Layer = 128;
        ProcessMode = ProcessModeEnum.Always;
        _veil = new ColorRect
        {
            Name = "Veil",
            Color = new Color(0.02f, 0.01f, 0.04f, 1f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_veil);

        // Boot: start dark, fade the first screen in. Without a window nothing is drawn, so there is nothing to prepare
        if (DisplayServer.GetName() == "headless") { SetProcess(false); Reveal(0.5); return; }
        Systems.EffectWarmup.CompileAhead();
        Systems.EffectWarmup.ListPictures();
        _busy = true;
        _warmup = new Systems.EffectWarmup { Name = "EffectWarmup" };
        _warmup.Finished += OnPrepared;
        AddSibling(_warmup);
    }

    private void OnPrepared()
    {
        DebugPreparedIn = _warmup.Seconds;
        _warmup = null;
        _bar?.QueueFree();
        _bar = null;
        _busy = false;
        if (_waiting is { } path) { _waiting = null; FadeTo(path); }
        else Reveal(0.5);
    }

    /// <summary>The menu is awake under the veil: without this, Enter would start a run.</summary>
    public override void _Input(InputEvent e)
    {
        if (_warmup != null) GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        if (_warmup == null) { Systems.EffectWarmup.SomePictures(); return; }
        // Only where something is really being built: on every other launch nobody sees a bar
        if (_bar == null && _warmup.SlowSeconds > 0.5) ShowBar();
        if (_barFill != null) _barFill.Size = new Vector2(BarWidth * _warmup.Progress, _barFill.Size.Y);
    }

    private void ShowBar()
    {
        DebugBarShown = true;
        _bar = new CenterContainer { Name = "PreparingBar", MouseFilter = Control.MouseFilterEnum.Ignore };
        _bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        column.AddChild(new Label { Text = "Preparing effects (only the first time)", HorizontalAlignment = HorizontalAlignment.Center });
        var back = new ColorRect { Color = new Color(0.16f, 0.13f, 0.22f), CustomMinimumSize = new Vector2(BarWidth, 8) };
        _barFill = new ColorRect { Color = new Color(0.72f, 0.66f, 0.90f), Size = new Vector2(0, 8) };
        back.AddChild(_barFill);
        column.AddChild(back);
        _bar.AddChild(column);
        AddChild(_bar);
    }

    /// <summary>Whether the game still prepares its effects, and whether it showed the bar (debug/test helpers).</summary>
    public bool DebugPreparing() => _warmup != null;
    public bool DebugBarShown { get; private set; }
    public double DebugPreparedIn { get; private set; }

    /// <summary>Changes scene with a fade through black (falls back to a plain change if not set up).</summary>
    public static void ChangeScene(SceneTree tree, string path)
    {
        Systems.TimeScaleService.Clear(); // no slow-motion carries into the next scene
        if (Instance == null || !IsInstanceValid(Instance)) { tree.ChangeSceneToFile(path); return; }
        Instance.FadeTo(path);
    }

    private void FadeTo(string path)
    {
        if (_warmup != null) { _waiting = path; return; }
        if (_busy) return;
        _busy = true;
        var tree = GetTree();
        _veil.MouseFilter = Control.MouseFilterEnum.Stop; // no clicks while switching
        var t = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        t.TweenProperty(_veil, "modulate:a", 1.0f, FadeOut).From(0.0f);
        t.TweenCallback(Callable.From(() =>
        {
            tree.Paused = true;                 // freeze the old scene while it's hidden
            Systems.TimeScaleService.Clear(); // no slow-motion carries into the next scene
            Systems.EffectWarmup.AllPictures();
            tree.ChangeSceneToFile(path);
            tree.Paused = false;                // the new scene starts running normally
            Reveal(FadeIn);
        }));
    }

    private void Reveal(double duration)
    {
        _veil.Modulate = new Color(1, 1, 1, 1);
        var t = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        t.TweenInterval(0.05);                  // let the new scene draw its first frame
        t.TweenCallback(Callable.From(System.GC.Collect));   // what loading left: later it would stop a fight
        t.TweenProperty(_veil, "modulate:a", 0.0f, duration);
        t.TweenCallback(Callable.From(() =>
        {
            _veil.MouseFilter = Control.MouseFilterEnum.Ignore;
            _busy = false;
        }));
    }
}
