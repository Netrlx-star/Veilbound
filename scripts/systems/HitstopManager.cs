using Godot;

namespace Veilbound.Systems;

/// <summary>
/// The short pause of a hit. Within 200 ms (real time) there is one pause, as long as its strongest hit: a swing through
/// five foes pauses once, and a stronger hit only adds what is missing. The pause is an entry in
/// <see cref="TimeScaleService"/>, so it can never cancel a longer slow-down (a boss's death).
/// </summary>
public static class HitstopManager
{
    private const float Scale = 0.05f, Window = 0.2f;
    private static SceneTreeTimer _window;     // the same clock as the pauses, so the two can't disagree
    private static float _granted;
    private static float _endLeft;             // what the window will have left when the running pause ends

    /// <summary>Pauses begun, seconds given in the current 200 ms, and seconds the last hit added (tests).</summary>
    public static int Pauses { get; private set; }
    public static float Granted => _granted;
    public static float Added { get; private set; }

    public static void Hit(Node caller, float seconds)
    {
        var tree = caller?.GetTree();
        if (tree == null || seconds <= 0f) return;
        Added = 0f;
        float left = _window == null ? 0f : (float)_window.TimeLeft;
        if (left > 0f)
        {
            if (seconds <= _granted + 0.0005f) return;
            Added = Mathf.Max(0f, left - _endLeft) + seconds - _granted;   // the rest of the running pause and what is missing
        }
        else
        {
            Pauses++;
            Added = seconds;
            left = Window;
            _window = tree.CreateTimer(Window, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        }
        _granted = seconds;
        _endLeft = left - Added;
        TimeScaleService.Push(caller, Scale, Added);
    }

    /// <summary>The hero was hit: always felt, whatever paused just before.</summary>
    public static void Hurt(Node caller) => TimeScaleService.Push(caller, Scale, HitWeights.HurtPause);

    /// <summary>Lets go of the engine's timer before it checks for leaks at exit.</summary>
    public static void Release() => _window = null;
}
