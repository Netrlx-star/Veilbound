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

    public static void Shake(float amount)
    {
        if (Instance != null)
        {
            Instance.AddTrauma(amount);
        }
    }

    public void AddTrauma(float amount)
    {
        _trauma = Mathf.Clamp(_trauma + amount, 0.0f, 1.0f);
    }

    public override void _Process(double delta)
    {
        if (_trauma > 0)
        {
            _time += delta * 35.0;
            _trauma = Mathf.Max(_trauma - (float)delta * TraumaDecay, 0.0f);

            // Polynomial trauma curve (trauma^2) for smooth visceral shake
            float shake = _trauma * _trauma * (SettingsManager.Instance?.ScreenShake ?? 1f);
            Offset = new Vector2(
                MaxOffset * shake * Sway(1),
                MaxOffset * shake * Sway(2)
            );
            Rotation = MaxRoll * shake * Sway(3);
        }
        else
        {
            Offset = Vector2.Zero;
            Rotation = 0.0f;
        }
    }
}
