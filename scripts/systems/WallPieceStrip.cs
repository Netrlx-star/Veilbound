using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Draws one wall segment from tileset pieces (ArtLibrary.WallDef): the listed pieces stack
/// across the wall's thickness and repeat along its length, cut off neatly at the segment end.
/// Purely visual; the wall's StaticBody2D, collision and light occluder are unchanged.
/// </summary>
public partial class WallPieceStrip : Node2D
{
    private Texture2D _tileset;
    private int[][] _pieces;
    private int _tile;
    private Vector2 _sizeTexels;
    private bool _horizontal;

    /// <param name="side">"top", "bottom", "left" or "right"</param>
    /// <param name="size">Segment size in world units.</param>
    public static WallPieceStrip Create(ArtLibrary.WallDef def, Texture2D tileset, string side, Vector2 size)
    {
        var pieces = def?.ForSide(side);
        if (pieces == null || pieces.Length == 0 || tileset == null) return null;

        float scale = def.Scale <= 0 ? 1.0f : def.Scale;
        return new WallPieceStrip
        {
            Name = $"WallPieces_{side}",
            _tileset = tileset,
            _pieces = pieces,
            _tile = def.Tile,
            _sizeTexels = size / scale,
            _horizontal = side == "top" || side == "bottom",
            Scale = Vector2.One * scale,
            TextureFilter = TextureFilterEnum.Nearest,
            Modulate = def.TintColor
        };
    }

    public override void _Draw()
    {
        float length = _horizontal ? _sizeTexels.X : _sizeTexels.Y;
        float thickness = _horizontal ? _sizeTexels.Y : _sizeTexels.X;
        int layers = Mathf.CeilToInt(thickness / _tile);

        for (int layer = 0; layer < layers; layer++)
        {
            // Wall thicker than the piece list: keep repeating the last piece
            var piece = _pieces[Mathf.Min(layer, _pieces.Length - 1)];
            if (piece == null || piece.Length < 2) continue;

            float across = layer * _tile;
            float acrossSize = Mathf.Min(_tile, thickness - across);
            for (float along = 0; along < length; along += _tile)
            {
                float alongSize = Mathf.Min(_tile, length - along);

                // Source region, cut to the visible part of the last tile
                var src = new Rect2(piece[0] * _tile, piece[1] * _tile,
                    _horizontal ? alongSize : acrossSize,
                    _horizontal ? acrossSize : alongSize);
                var dst = _horizontal
                    ? new Rect2(along, across, alongSize, acrossSize)
                    : new Rect2(across, along, acrossSize, alongSize);
                DrawTextureRectRegion(_tileset, dst, src);
            }
        }
    }
}
