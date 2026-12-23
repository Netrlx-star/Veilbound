using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Camera controller with rotational trauma shake for combat juice.
/// Detonations, heavy hits, and player damage trigger dynamic micro-trauma.
/// </summary>
public partial class CameraShaker : Camera2D
{
    public static CameraShaker Instance { get; private set; }

    private float _trauma = 0.0f;
    private const float TraumaDecay = 1.8f;
    private const float MaxOffset = 14.0f;
    private const float MaxRoll = 0.04f; // Radians

    private double _time = 0.0;
    // Smooth noise rather than a new random spot every frame: the camera swings instead of jittering
    private readonly FastNoiseLite _noise = new() { NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex, FractalType = FastNoiseLite.FractalTypeEnum.None, Frequency = 0.4f };
    private float Sway(int row) => _noise.GetNoise2D((float)_time, row * 100f);

    public override void _Ready()
    {
        Instance = this;
    }

    public override void _ExitTree()
    {
        _kickTimer = null;
        if (Instance == this) Instance = null;
    }

    /// <summary>Moves the view up to 5% closer (0 = as usual); less with "Screen shake" turned down, not at all at 0.</summary>
    public static void Closer(float share)
    {
        if (Instance == null || !IsInstanceValid(Instance)) return;
        float strength = Mathf.Min(1f, SettingsManager.Instance?.ScreenShake ?? 1f);
        Instance.Zoom = Vector2.One * (1f + 0.05f * Mathf.Clamp(share, 0f, 1f) * strength);
    }

    public static void Shake(float amount)
    {
        if (Instance != null)
        {
            Instance.AddTrauma(amount);
        }
    }

    // ── Kick: one short push along a blow. Kicks don't add up, the strongest wins ──
    private const float KickTime = 0.1f;
    private Vector2 _kick;
    // Real time on the engine's own clock: a hit in the physics step changes the time scale after this frame's delta was made
    private SceneTreeTimer _kickTimer;

    /// <summary>Strength of the running kick in world pixels, 0 when it is over (tests).</summary>
    public float KickUnits => _kickTimer == null ? 0f : _kick.Length() * Mathf.Max(0f, (float)_kickTimer.TimeLeft) / KickTime;

    public static void Kick(Vector2 direction, float units)
    {
        if (Instance is not { } cam || units <= 0f || units <= cam.KickUnits) return;
        cam._kick = (direction == Vector2.Zero ? Vector2.Down : direction.Normalized()) * units;
        cam._kickTimer = cam.GetTree().CreateTimer(KickTime, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
    }

    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp(_trauma + amount, 0.0f, 1.0f);
    }

    public override void _Process(double delta)
    {
        Vector2 kick = _kick * (KickUnits / Mathf.Max(0.001f, _kick.Length())) * (SettingsManager.Instance?.ScreenShake ?? 1f);

        if (_trauma > 0)
        {
            _time += delta * 35.0;
            _trauma = Mathf.Max(_trauma - (float)delta * TraumaDecay, 0.0f);

            // Polynomial trauma curve (trauma^2) for smooth visceral shake
            float shake = _trauma * _trauma * (SettingsManager.Instance?.ScreenShake ?? 1f);
            Offset = new Vector2(
                MaxOffset * shake * Sway(1),
                MaxOffset * shake * Sway(2)
            ) + kick;
            Rotation = MaxRoll * shake * Sway(3);
        }
        else
        {
            Offset = kick;
            Rotation = 0.0f;
        }
    }
}
