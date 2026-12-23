using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// What a boss's actor shader is doing right now (hit flash, gold parry cue, death dissolve), so that rig
/// parts which are drawn instead of textured can do the same.
/// </summary>
public readonly record struct ShaderLook(float Flash, Color FlashColor, float Dissolve)
{
    public static ShaderLook Of(CanvasItem body)
    {
        if (body?.Material is not ShaderMaterial mat) return new ShaderLook(0f, Colors.White, 0f);
        var c = mat.GetShaderParameter(Systems.Names.FlashColor);
        return new ShaderLook(Mathf.Clamp(Number(mat, Systems.Names.Flash), 0f, 1f),
            c.VariantType == Variant.Type.Color ? (Color)c : Colors.White, Number(mat, Systems.Names.Dissolve));
    }

    /// <summary>A part's colour under the current flash.</summary>
    public Color Lit(Color c) => c.Lerp(new Color(FlashColor, c.A), Flash);

    /// <summary>A shader parameter that may never have been set (0 then).</summary>
    private static float Number(ShaderMaterial mat, StringName name)
    {
        var v = mat.GetShaderParameter(name);
        return v.VariantType == Variant.Type.Float ? (float)v : 0f;
    }
}
