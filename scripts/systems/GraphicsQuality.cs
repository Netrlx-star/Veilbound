using Godot;

namespace Veilbound.Systems;

/// <summary>
/// "Low graphics" switch for slow laptops (Settings → Video). Purely decorative effects register
/// here (torch lights and embers, ambient dust, boss ambient particles, the world colour grade) and
/// are hidden in Low mode; shadow-casting lights stop casting shadows. Gameplay-relevant visuals
/// (player lantern light, boss auras, bullets) always stay on. Changes apply immediately.
/// </summary>
public static class GraphicsQuality
{
    public const string OptionalGroup = "gfx_optional";
    public const string ShadowLightGroup = "gfx_shadow_lights";

    public static bool Low => SettingsManager.Instance?.LowGraphics ?? false;

    /// <summary>
    /// Fewer decorative pieces (sparks, dust, splinters, smoke): with Low graphics, or with Settings → Hit Effects → Fewer.
    /// Never asked for a warning, a bullet, or the shape of a power's main sign.
    /// </summary>
    public static bool FewerPieces => Low || SettingsManager.Instance?.HitEffects == HitEffectsMode.Fewer;

    /// <summary>Registers a decorative node; it is hidden right away when Low graphics is on.</summary>
    public static T Optional<T>(T node) where T : Node
    {
        if (node == null) return null;
        node.AddToGroup(OptionalGroup);
        Apply(node, Low);
        return node;
    }

    /// <summary>Registers a light that casts shadows only in High graphics.</summary>
    public static PointLight2D ShadowCaster(PointLight2D light)
    {
        light.AddToGroup(ShadowLightGroup);
        light.ShadowEnabled = !Low;
        return light;
    }

    /// <summary>Raised after the setting changes (e.g. the game re-fades the room's ambient light).</summary>
    public static event System.Action Changed;

    /// <summary>Re-applies the current setting to everything registered (called when it changes).</summary>
    public static void ApplyAll(SceneTree tree)
    {
        if (tree == null) return;
        bool low = Low;
        foreach (Node n in tree.GetNodesInGroup(OptionalGroup)) Apply(n, low);
        foreach (Node n in tree.GetNodesInGroup(ShadowLightGroup))
            if (n is PointLight2D light) light.ShadowEnabled = !low;
        Changed?.Invoke();
    }

    /// <summary>
    /// Ambient brightness to use: in Low graphics the torch lights are off, so rooms are lifted
    /// towards neutral to stay readable.
    /// </summary>
    public static Color AdjustAmbient(Color ambient) =>
        Low ? ambient.Lerp(new Color(0.86f, 0.84f, 0.9f), 0.45f) : ambient;

    private static void Apply(Node node, bool low)
    {
        switch (node)
        {
            case CanvasItem item: item.Visible = !low; break;
            case CanvasLayer layer: layer.Visible = !low; break;
        }
    }
}
