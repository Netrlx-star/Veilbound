using Godot;

namespace Veilbound.UI;

/// <summary>
/// The hero's own state at the edge of the screen: dark for a moment when a hit gets through, and a weaker edge with a quiet
/// heartbeat while the next hits could kill. Never red (red is what enemies use), under the HUD, and it reads nothing from the
/// screen, so Low Graphics keeps it.
/// </summary>
public partial class DangerEdge : CanvasLayer
{
    private const float HurtSeconds = 0.3f, HurtDark = 0.8f, LowDark = 0.55f, Beat = 1.0f;
    private ShaderMaterial _look;
    private float _hurt, _low, _beat, _shown = -1f;
    private ulong _ticks;

    private const string Code = @"shader_type canvas_item;
uniform float dark = 0.0;
void fragment() {
	vec2 d = (UV - 0.5) * vec2(2.0, 2.0);
	float edge = smoothstep(0.5, 1.3, length(d));
	COLOR = vec4(0.0, 0.0, 0.0, dark * edge);   // black: any grey is lighter than the borders of the dark themes
}";

    private static Shader _shader;
    /// <summary>One shader for all: made once and kept.</summary>
    public static Shader Look => _shader ??= new Shader { Code = Code };

    public override void _Ready()
    {
        Layer = 7;
        _look = new ShaderMaterial { Shader = Look };
        var rect = new ColorRect { Name = "Edge", Material = _look, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(rect);
        Visible = false;
        _ticks = Time.GetTicksUsec();
        Systems.GameEvents.HeroStruck += OnStruck;
    }

    public override void _ExitTree() => Systems.GameEvents.HeroStruck -= OnStruck;

    private void OnStruck(Vector2 at) => _hurt = Systems.SettingsManager.FlashStrength;

    public override void _Process(double delta)
    {
        ulong ticks = Time.GetTicksUsec();   // real time: every hit slows the game for a moment
        float seconds = Mathf.Min(0.1f, (ticks - _ticks) / 1e6f);
        _ticks = ticks;

        bool danger = HudSkin.InDanger(Player.PlayerController.Instance);
        _hurt = Mathf.MoveToward(_hurt, 0f, seconds / HurtSeconds);
        _low = Mathf.MoveToward(_low, danger ? 1f : 0f, seconds / 0.4f);
        float dark = Mathf.Max(HurtDark * _hurt, LowDark * _low);
        if (dark != _shown)
        {
            _shown = dark;
            _look.SetShaderParameter("dark", dark);
            Visible = dark > 0f;
        }

        if (!danger) { _beat = Beat * 0.5f; return; }
        _beat -= seconds;
        if (_beat > 0f) return;
        _beat = Beat;
        if (Systems.SettingsManager.Instance?.LowHealthBeat != false) Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.Heartbeat, 0f);
    }

    /// <summary>How dark the edge is now, and whether the low-health edge is on (debug/test helpers).</summary>
    public float DebugDark() => Mathf.Max(0f, _shown);
    public float DebugLow() => _low;
}
