using Godot;
using Veilbound.Systems;

namespace Veilbound.Items;

/// <summary>
/// Pixel-art icons for relics and active items (CC BY packs in assets/third_party/icons), looked up
/// in art_manifest.json as "item_&lt;name&gt;" (e.g. "Alchemist's Crucible" → item_alchemist_s_crucible).
/// Returns null when an item has no icon, so callers keep their coloured-orb fallback.
/// </summary>
public static class ItemIcons
{
    /// <summary>The icon for an item name, with its world scale (1 art pixel = 2 world units).</summary>
    public static Texture2D Get(string itemName, out float scale)
    {
        scale = 1f;
        return string.IsNullOrEmpty(itemName) ? null : ArtLibrary.GetTexture("item_" + Slug(itemName), out scale);
    }

    public static Texture2D Get(string itemName) => Get(itemName, out _);

    /// <summary>
    /// Shows a texture crisply in a TextureRect at <paramref name="pixels"/> square (use 16 or 32 so
    /// the 16 px art lands on whole-pixel scales), with nearest-neighbour filtering.
    /// </summary>
    public static void Show(TextureRect rect, Texture2D texture, int pixels)
    {
        if (rect == null) return;
        rect.Texture = texture;
        rect.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        rect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        rect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        rect.CustomMinimumSize = new Vector2(pixels, pixels);
    }

    /// <summary>"Alchemist's Crucible" → "alchemist_s_crucible".</summary>
    public static string Slug(string name)
    {
        var sb = new System.Text.StringBuilder(name.Length);
        bool lastUnderscore = false;
        foreach (char c in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) { sb.Append(c); lastUnderscore = false; }
            else if (!lastUnderscore && sb.Length > 0) { sb.Append('_'); lastUnderscore = true; }
        }
        return sb.ToString().TrimEnd('_');
    }
}
