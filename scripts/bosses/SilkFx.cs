using Godot;

namespace Veilbound.Bosses;

/// <summary>Small one-shot effects shared by the Shadow Weaver's silk objects.</summary>
public static class SilkFx
{
    public static readonly Color Silk = new(0.86f, 0.80f, 1.0f);
    public static readonly Color Violet = new(0.70f, 0.42f, 1.0f);

    /// <summary>A puff of silk scraps.</summary>
    public static void Puff(Node owner, Vector2 globalPos, int amount, float radius, Color? tint = null)
    {
        var tree = owner.GetTree();
        if (tree?.CurrentScene == null) return;
        var puff = new CpuParticles2D
        {
            OneShot = true,
            Explosiveness = 0.95f,
            Amount = amount,
            Lifetime = 0.45,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = Mathf.Max(1f, radius),
            Spread = 180f,
            Gravity = new Vector2(0, 60),
            InitialVelocityMin = 25f,
            InitialVelocityMax = 80f,
            ScaleAmountMin = 1.5f,
            ScaleAmountMax = 3f,
            Color = tint ?? Silk,
            ZIndex = 6,
            Name = "SilkPuff"
        };
        tree.CurrentScene.AddChild(puff);
        puff.GlobalPosition = globalPos;
        puff.Emitting = true;
        tree.CreateTimer(0.8).Timeout += () => { if (GodotObject.IsInstanceValid(puff)) puff.QueueFree(); };
    }
}
