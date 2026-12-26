using Godot;
using Veilbound.Bosses;

namespace Veilbound.UI;

/// <summary>
/// Adds the spine boss's state to the HUD boss bar (attached by <see cref="HudSkin"/>):
/// gold ticks where each phase begins, a thin Veil Break meter under the bar (cyan; it pulses when
/// the boss is Broken and dims while it is locked), and a bar colour that follows the boss's real
/// phase (the final phase runs hot) instead of a fixed 30% line. A steel edge shows the guard, thicker the more
/// it holds back; in an opening the edge is white. It only reads the boss. Hidden for bosses that are not on
/// the spine.
/// </summary>
public partial class BossBarOverlay : Control
{
    private static readonly Color Tick = new(1.0f, 0.84f, 0.38f);
    private static readonly Color Steel = new(0.56f, 0.62f, 0.70f);
    private static readonly Color BreakColor = new(0.45f, 0.95f, 1.0f);
    private static readonly Color HealthyColor = new(0.85f, 0.15f, 0.22f);
    private static readonly Color FinalPhaseColor = new(1.0f, 0.32f, 0.18f);

    private ProgressBar _bar;
    private Control _breakTrack;
    private StyleBox _hudFill;      // the HUD's own fill (put back when no spine boss is up)
    private GothicBarFill _phaseFill;
    private SpineBoss _shownFor;

    /// <summary>Hooks the overlay onto the HUD's boss bar.</summary>
    public static void Attach(Node hud)
    {
        if (hud.FindChild("BarStack", true, false) is not Control stack) return;
        var bar = stack.GetNodeOrNull<ProgressBar>("BossProgressBar");
        var overlay = new BossBarOverlay { Name = "BossBarOverlay", _bar = bar, MouseFilter = MouseFilterEnum.Ignore };
        overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        stack.AddChild(overlay);
        // Under the "N / M HP" label, so the phase tick never crosses the number
        if (stack.GetNodeOrNull("BossHPLabel") is Node label) stack.MoveChild(overlay, label.GetIndex());

        if (stack.GetParent() is Container column)
        {
            overlay._breakTrack = new BreakMeterBar { Name = "BreakMeterBar", CustomMinimumSize = new Vector2(0, 6), MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            column.AddChild(overlay._breakTrack);
            column.MoveChild(overlay._breakTrack, stack.GetIndex() + 1);
        }
    }

    public override void _Process(double delta)
    {
        var boss = SpineBoss.Active;
        if (boss != null && !IsInstanceValid(boss)) boss = null;
        if (boss != _shownFor) Rebind(boss);
        if (boss == null) return;

        if (_phaseFill != null)
        {
            var target = boss.PhaseIndex >= boss.PhaseCount - 1 && boss.PhaseCount > 1 ? FinalPhaseColor : HealthyColor;
            if (_phaseFill.FillColor != target) _phaseFill.FillColor = target;
        }
        if (_breakTrack is BreakMeterBar meter)
        {
            meter.Value = boss.BreakMeter / SpineBoss.BreakMax;
            meter.Broken = boss.IsBroken;
            meter.Locked = boss.BreakLocked && !boss.IsBroken;
            meter.QueueRedraw();
        }
        bool open = boss.IsExposed || boss.IsBroken;
        Edge = boss.InTransition || !open && !boss.HasGuard ? "" : open ? "open" : "guard";
        EdgeWidth = Edge == "" ? 0f : open ? 2f : 1f + Mathf.Round(2f * boss.GuardStiffness);
        QueueRedraw();
    }

    private void Rebind(SpineBoss boss)
    {
        _shownFor = boss;
        if (_breakTrack != null) _breakTrack.Visible = boss != null;
        if (_bar == null) return;

        if (boss != null)
        {
            // Take over the fill colour (the HUD keeps tinting its own copy, which comes back later)
            _hudFill ??= _bar.GetThemeStylebox("fill");
            float spacing = (_hudFill as GothicBarFill)?.TickSpacing ?? 0f;
            _phaseFill = new GothicBarFill { FillColor = HealthyColor, TickSpacing = spacing };
            _bar.AddThemeStyleboxOverride("fill", _phaseFill);
        }
        else if (_hudFill != null)
        {
            _bar.AddThemeStyleboxOverride("fill", _hudFill);
            _phaseFill = null;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        var boss = _shownFor;
        if (boss == null || !IsInstanceValid(boss) || boss.Def == null) return;
        DrawEdge(boss);
        // A gold tick (with a dark edge) where each later phase begins
        for (int i = 1; i < boss.PhaseCount; i++)
        {
            float x = Mathf.Round(Size.X * boss.Def.Phases[i].HpFrom);
            DrawRect(new Rect2(x - 2, 1, 4, Size.Y - 2), new Color(0, 0, 0, 0.75f));
            DrawRect(new Rect2(x - 1, 2, 2, Size.Y - 4), i <= boss.PhaseIndex ? Tick.Darkened(0.45f) : Tick);
        }
    }

    /// <summary>What the edge shows now: "open", "guard" or "".</summary>
    public string Edge { get; private set; } = "";
    public float EdgeWidth { get; private set; }

    private void DrawEdge(SpineBoss boss)
    {
        if (Edge == "") return;
        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-EdgeWidth / 2f), Edge == "open" ? Colors.White : Steel.Lerp(Steel.Lightened(0.35f), boss.GuardStiffness), false, EdgeWidth);
    }

    /// <summary>The thin Veil Break meter under the boss bar.</summary>
    private partial class BreakMeterBar : Control
    {
        public float Value;
        public bool Broken, Locked;

        public override void _Draw()
        {
            var full = new Rect2(Vector2.Zero, Size);
            DrawRect(full, new Color(0.04f, 0.03f, 0.06f, 0.85f));
            var color = Locked ? BreakColor.Darkened(0.55f) : BreakColor;
            if (Broken) color = color.Lerp(Colors.White, 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() * 0.02f));
            DrawRect(new Rect2(1, 1, Mathf.Max(0f, (Size.X - 2) * Mathf.Clamp(Value, 0f, 1f)), Size.Y - 2), color);
            DrawRect(full, new Color(0.30f, 0.55f, 0.62f, 0.9f), false, 1f);
        }
    }
}
