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

        // Boot: start dark, fade the first screen in
        Reveal(0.5);
    }

    /// <summary>Changes scene with a fade through black (falls back to a plain change if not set up).</summary>
    public static void ChangeScene(SceneTree tree, string path)
    {
        Systems.TimeScaleService.Clear(); // no slow-motion carries into the next scene
        if (Instance == null || !IsInstanceValid(Instance)) { tree.ChangeSceneToFile(path); return; }
        Instance.FadeTo(path);
    }

    private void FadeTo(string path)
    {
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
        t.TweenProperty(_veil, "modulate:a", 0.0f, duration);
        t.TweenCallback(Callable.From(() =>
        {
            _veil.MouseFilter = Control.MouseFilterEnum.Ignore;
            _busy = false;
        }));
    }
}
