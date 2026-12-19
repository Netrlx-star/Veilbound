using Godot;

namespace Veilbound.UI;

/// <summary>
/// Pixel-art gothic frame for UI panels and buttons, drawn in 2 px "art pixels" to match the 2x art:
/// a dark outline with chamfered corners, a solid border in <see cref="BorderColor"/>, a bevel
/// (lit top/left, shaded bottom/right) and, on large panels, rivets on the corners plus a small
/// crest on the top edge. Colours are per box, so hover/danger/item-coloured variants still work.
/// </summary>
public partial class GothicStyleBox : StyleBox
{
    private const float U = 2f; // one art pixel in screen pixels

    private Color _bg = new(0.08f, 0.06f, 0.11f, 0.94f);
    private Color _border = new(0.50f, 0.40f, 0.65f, 0.85f);
    private int _borderWidth = 2;
    private bool _ornate = true;

    public Color BgColor { get => _bg; set { _bg = value; EmitChanged(); } }
    public Color BorderColor { get => _border; set { _border = value; EmitChanged(); } }

    /// <summary>0 = no frame (plain fill); anything else draws the full pixel frame.</summary>
    public int BorderWidth { get => _borderWidth; set { _borderWidth = value; EmitChanged(); } }

    /// <summary>Corner rivets and top crest on panels big enough to carry them.</summary>
    public bool Ornate { get => _ornate; set { _ornate = value; EmitChanged(); } }

    public GothicStyleBox()
    {
        ContentMarginLeft = ContentMarginRight = 10;
        ContentMarginTop = ContentMarginBottom = 6;
    }

    public override void _Draw(Rid canvasItem, Rect2 rect)
    {
        var r = new Rect2(rect.Position.Round(), rect.Size.Round());
        if (r.Size.X < 4 * U || r.Size.Y < 4 * U || _borderWidth <= 0)
        {
            if (_bg.A > 0) RenderingServer.CanvasItemAddRect(canvasItem, r, _bg);
            return;
        }

        float alpha = Mathf.Max(_bg.A, _border.A);
        var outline = new Color(0.02f, 0.01f, 0.03f, 0.9f * alpha);
        var light = new Color(_border.R, _border.G, _border.B, 0.28f * _border.A);
        var shade = new Color(0, 0, 0, 0.30f * alpha);

        // 1. Fill (inside the outline and border)
        var inner = r.Grow(-2 * U);
        if (_bg.A > 0) RenderingServer.CanvasItemAddRect(canvasItem, inner, _bg);

        // 2. Outline with chamfered corners (corner art-pixel left empty)
        Rect(canvasItem, r.Position.X + U, r.Position.Y, r.Size.X - 2 * U, U, outline);
        Rect(canvasItem, r.Position.X + U, r.End.Y - U, r.Size.X - 2 * U, U, outline);
        Rect(canvasItem, r.Position.X, r.Position.Y + U, U, r.Size.Y - 2 * U, outline);
        Rect(canvasItem, r.End.X - U, r.Position.Y + U, U, r.Size.Y - 2 * U, outline);

        // 3. Border ring
        var b = r.Grow(-U);
        Rect(canvasItem, b.Position.X, b.Position.Y, b.Size.X, U, _border);
        Rect(canvasItem, b.Position.X, b.End.Y - U, b.Size.X, U, _border);
        Rect(canvasItem, b.Position.X, b.Position.Y + U, U, b.Size.Y - 2 * U, _border);
        Rect(canvasItem, b.End.X - U, b.Position.Y + U, U, b.Size.Y - 2 * U, _border);

        // 4. Bevel just inside the border
        if (inner.Size.X > 2 * U && inner.Size.Y > 2 * U)
        {
            Rect(canvasItem, inner.Position.X, inner.Position.Y, inner.Size.X, U, light);
            Rect(canvasItem, inner.Position.X, inner.Position.Y + U, U, inner.Size.Y - U, light);
            Rect(canvasItem, inner.Position.X + U, inner.End.Y - U, inner.Size.X - U, U, shade);
            Rect(canvasItem, inner.End.X - U, inner.Position.Y + U, U, inner.Size.Y - 2 * U, shade);
        }

        // 5. Ornaments on big panels: plus-shaped rivets on the border corners, a crest on top
        if (_ornate && r.Size.X >= 120 && r.Size.Y >= 48)
        {
            var metal = _border.Lightened(0.35f);
            var glint = _border.Lightened(0.75f);
            metal.A = glint.A = Mathf.Max(0.9f, _border.A);
            Rivet(canvasItem, b.Position.X, b.Position.Y, metal, glint, outline);
            Rivet(canvasItem, b.End.X - U, b.Position.Y, metal, glint, outline);
            Rivet(canvasItem, b.Position.X, b.End.Y - U, metal, glint, outline);
            Rivet(canvasItem, b.End.X - U, b.End.Y - U, metal, glint, outline);

            if (r.Size.X >= 240)
            {
                float cx = Mathf.Round((b.Position.X + b.End.X) * 0.5f / U) * U - U;
                Crest(canvasItem, cx, b.Position.Y, metal, glint, outline);
            }
        }
    }

    /// <summary>Plus-shaped rivet (3x3 art pixels) centred on the art pixel at (x, y).</summary>
    private static void Rivet(Rid ci, float x, float y, Color metal, Color glint, Color outline)
    {
        Rect(ci, x - 2 * U, y - U, 5 * U, 3 * U, outline); // dark backing
        Rect(ci, x - U, y - 2 * U, 3 * U, 5 * U, outline);
        Rect(ci, x - U, y, 3 * U, U, metal);
        Rect(ci, x, y - U, U, 3 * U, metal);
        Rect(ci, x, y, U, U, glint);
    }

    /// <summary>Small diamond crest (5 art pixels wide) sitting on the top border at (x, y).</summary>
    private static void Crest(Rid ci, float x, float y, Color metal, Color glint, Color outline)
    {
        Rect(ci, x - 3 * U, y - U, 7 * U, 3 * U, outline);
        Rect(ci, x - 2 * U, y - 2 * U, 5 * U, 5 * U, outline);
        Rect(ci, x - U, y - 3 * U, 3 * U, 7 * U, outline);
        Rect(ci, x - 2 * U, y, 5 * U, U, metal);
        Rect(ci, x - U, y - U, 3 * U, 3 * U, metal);
        Rect(ci, x, y - 2 * U, U, 5 * U, metal);
        Rect(ci, x, y, U, U, glint);
    }

    private static void Rect(Rid ci, float x, float y, float w, float h, Color c)
    {
        if (w <= 0 || h <= 0 || c.A <= 0) return;
        RenderingServer.CanvasItemAddRect(ci, new Rect2(x, y, w, h), c);
    }
}
