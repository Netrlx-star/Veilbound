using Godot;

namespace Veilbound.UI;

/// <summary>
/// Pixel-art fill for progress bars (boss health): flat colour with a lit top edge, a shaded bottom
/// edge and dark tick marks every <see cref="TickSpacing"/> pixels, drawn inside <see cref="Inset"/>
/// so it sits within a <see cref="GothicStyleBox"/> track frame.
/// </summary>
public partial class GothicBarFill : StyleBox
{
    private const float U = 2f;

    private Color _fill = new(0.85f, 0.15f, 0.22f);
    private float _tickSpacing;
    private float _inset = 4f;

    public Color FillColor { get => _fill; set { _fill = value; EmitChanged(); } }

    /// <summary>Distance between tick marks in pixels (0 = no ticks).</summary>
    public float TickSpacing { get => _tickSpacing; set { _tickSpacing = value; EmitChanged(); } }

    /// <summary>Gap kept clear on every side (the track frame's thickness).</summary>
    public float Inset { get => _inset; set { _inset = value; EmitChanged(); } }

    public GothicBarFill()
    {
        ContentMarginLeft = ContentMarginRight = ContentMarginTop = ContentMarginBottom = 0;
    }

    public override void _Draw(Rid canvasItem, Rect2 rect)
    {
        var r = new Rect2(rect.Position.Round(), rect.Size.Round()).Grow(-_inset);
        if (r.Size.X <= 0 || r.Size.Y <= 0 || _fill.A <= 0) return;

        RenderingServer.CanvasItemAddRect(canvasItem, r, _fill);
        if (r.Size.Y >= 3 * U)
        {
            RenderingServer.CanvasItemAddRect(canvasItem, new Rect2(r.Position.X, r.Position.Y, r.Size.X, U), _fill.Lightened(0.35f));
            RenderingServer.CanvasItemAddRect(canvasItem, new Rect2(r.Position.X, r.End.Y - U, r.Size.X, U), _fill.Darkened(0.4f));
        }

        if (_tickSpacing >= 4 * U)
        {
            var tick = new Color(0, 0, 0, 0.35f * _fill.A);
            // Ticks are measured from the track's left edge (the fill always starts there)
            for (float x = rect.Position.X + _tickSpacing; x < r.End.X - U; x += _tickSpacing)
                RenderingServer.CanvasItemAddRect(canvasItem, new Rect2(Mathf.Round(x), r.Position.Y, U, r.Size.Y), tick);
        }
    }
}
