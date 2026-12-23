using Godot;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Veilbound.Systems;

/// <summary>
/// Makes everything once before it is needed, so nothing freezes the first time it is seen. Three kinds of first times:
///  - Shaders: the graphics driver builds one program for each material, way of drawing, and lit or unlit. Where Godot draws
///    through ANGLE (some older chips) each takes up to 1.4 s, once for each PC. Drawn here behind the dark screen of the launch.
///  - Pictures that are painted or cut by code: done in small bites while the menu is open, the rest before a run starts.
///  - The game's own code, compiled at its first call: done ahead on a thread of its own.
/// It takes nothing from the run's random numbers, makes no sound and saves nothing.
/// </summary>
public partial class EffectWarmup : Node2D
{
    /// <summary>A frame this long means that something is really being built: from then on one sample a frame.</summary>
    private const double SlowFrame = 0.05;
    private const ulong PictureBudgetUsec = 3000;

    /// <summary>How far the samples are, 0 to 1, and how many seconds went into slow frames.</summary>
    public float Progress => _samples.Count == 0 ? 1f : _next / (float)_samples.Count;
    public double SlowSeconds { get; private set; }
    /// <summary>How long it has been at work, without the launch before it (debug/test helper).</summary>
    public double Seconds { get; private set; }
    public event Action Finished;

    private readonly List<Func<Node>> _samples = new();
    private readonly List<Node> _shown = new();
    private int _next, _batch = 1;
    private ulong _last;

    // Kept for as long as the game runs: a shader nobody uses is thrown away, and its program with it
    private static readonly List<Resource> _kept = new();

    /// <summary>One thing drawn by code.</summary>
    private partial class Sample : Node2D
    {
        public Action<CanvasItem> Paint;
        public override void _Draw() => Paint(this);
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ListSamples();
    }

    public override void _Process(double delta)
    {
        // The samples of the last frame are drawn by now, so the time since then is what they took
        ulong now = Time.GetTicksUsec();
        double took = _last == 0 ? 0 : (now - _last) / 1e6;
        _last = now;
        Seconds += took;
        if (_shown.Count > 0)
        {
            if (took > SlowFrame) { SlowSeconds += took; _batch = 1; }
            else _batch *= 4;
        }
        foreach (var n in _shown) n.QueueFree();
        _shown.Clear();
        if (_next >= _samples.Count)
        {
            SetProcess(false);
            Finished?.Invoke();
            QueueFree();
            return;
        }
        for (int i = 0; i < _batch && _next < _samples.Count; i++)
        {
            try
            {
                var node = _samples[_next++]();
                AddChild(node);
                _shown.Add(node);
            }
            catch (Exception e) { GD.PushWarning($"[EffectWarmup] Sample {_next - 1} left out: {e.Message}"); }
        }
    }

    // ── Shaders ──

    // Everything lies inside the picture and is solid: Godot skips what is off screen or see-through
    private static readonly Vector2 LitAt = new(200, 200), DarkAt = new(1000, 560);

    private void ListSamples()
    {
        var picture = RoomLighting.LightTexture;
        var add = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        var actor = Look("res://shaders/actor_sprite.gdshader");
        _kept.Add(add);

        foreach (bool lit in new[] { true, false })   // the slow ones first: then the bar is there from the start
        {
            Draw(null, lit, c => c.DrawTextureRect(picture, new Rect2(-20, -20, 40, 40), false));
            Draw(null, lit, Triangle);
            Draw(null, lit, c => c.DrawCircle(Vector2.Zero, 20f, Colors.White));
            Draw(null, lit, c => c.DrawStyleBox(new StyleBoxTexture { Texture = picture, TextureMarginLeft = 8, TextureMarginTop = 8 }, new Rect2(-20, -20, 40, 40)));
            _samples.Add(() => Place(Crowd(null), lit));
            if (actor != null) Draw(actor, lit, c => c.DrawTextureRect(picture, new Rect2(-20, -20, 40, 40), false));
            Draw(add, lit, c => c.DrawTextureRect(picture, new Rect2(-20, -20, 40, 40), false));
            // What ignores the light still has a program of its own where a lamp reaches it
            Draw(RoomLighting.Unlit, lit, c => c.DrawTextureRect(picture, new Rect2(-20, -20, 40, 40), false));
            Draw(RoomLighting.Unlit, lit, Triangle);
            Draw(RoomLighting.Unlit, lit, c => c.DrawCircle(Vector2.Zero, 20f, Colors.White));
            _samples.Add(() => Place(Crowd(RoomLighting.Unlit), lit));
        }
        _samples.Add(Shadow);
        _samples.Add(() => FullScreen(Look("res://shaders/world_grade.gdshader")));
        _samples.Add(() => FullScreen(Look(UI.DangerEdge.Look)));
        _samples.Add(() => FullScreen(Look("res://shaders/menu_fog.gdshader")));
    }

    private static void Triangle(CanvasItem c) => c.DrawPrimitive(new Vector2[] { new(-20, 20), new(20, 20), new(0, -20) },
        new[] { Colors.White, Colors.White, Colors.White }, Array.Empty<Vector2>());

    private void Draw(Material material, bool lit, Action<CanvasItem> paint) =>
        _samples.Add(() => Place(new Sample { Paint = paint, Material = material }, lit));

    /// <summary>Puts a sample under a light of its own, or where no light reaches.</summary>
    private static Node2D Place(Node2D sample, bool lit)
    {
        sample.Position = lit ? LitAt : DarkAt;
        if (lit) sample.AddChild(RoomLighting.CreateLight(Colors.White, 120f, 1f));
        return sample;
    }

    /// <summary>Particles are many copies of one picture. A MultiMesh draws them the same way, without a random seed.</summary>
    private static Node2D Crowd(Material material)
    {
        var mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, Mesh = new QuadMesh { Size = new Vector2(20, 20) }, InstanceCount = 2 };
        for (int i = 0; i < 2; i++) { mesh.SetInstanceTransform2D(i, new Transform2D(0f, new Vector2(i * 12, 0))); mesh.SetInstanceColor(i, Colors.White); }
        return new MultiMeshInstance2D { Multimesh = mesh, Material = material };
    }

    /// <summary>A light that casts a shadow, also with Low graphics: the player may switch that off later.</summary>
    private static Node Shadow()
    {
        var floor = new Sample { Position = LitAt, Paint = c => c.DrawRect(new Rect2(-60, -60, 120, 120), Colors.White) };
        var light = RoomLighting.CreateLight(Colors.White, 120f, 1f, shadows: true);
        light.ShadowEnabled = true;
        floor.AddChild(light);
        floor.AddChild(new LightOccluder2D
        {
            Position = new Vector2(30, 0),
            Occluder = new OccluderPolygon2D { Polygon = new Vector2[] { new(-6, -6), new(6, -6), new(6, 6), new(-6, 6) } }
        });
        return floor;
    }

    private static Node FullScreen(ShaderMaterial look)
    {
        var layer = new CanvasLayer { Layer = 5 };
        var rect = new ColorRect { Material = look, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
        return layer;
    }

    private static ShaderMaterial Look(string path) => ResourceLoader.Exists(path) ? Look(GD.Load<Shader>(path)) : null;

    private static ShaderMaterial Look(Shader shader)
    {
        _kept.Add(shader);
        return new ShaderMaterial { Shader = shader };
    }

    // ── Pictures ──

    private static Queue<Action> _pictures;

    /// <summary>Lists what is painted or cut at first use. Nothing is made yet.</summary>
    public static void ListPictures()
    {
        _pictures = new Queue<Action>();
        foreach (string id in ArtLibrary.Data.Actors.Keys) _pictures.Enqueue(() => ArtLibrary.GetFrames(id));
        foreach (string id in ArtLibrary.Data.Textures.Keys) _pictures.Enqueue(() => ArtLibrary.GetTexture(id, out _));
        foreach (string id in ArtLibrary.Data.Walls.Keys) _pictures.Enqueue(() => ArtLibrary.GetWalls(id, out _));
        foreach (var make in AssetGenerator.LatePictures()) _pictures.Enqueue(make);
        _pictures.Enqueue(SparkLayer.PreparePuff);
    }

    /// <summary>A small bite; called every frame while a menu is open.</summary>
    public static void SomePictures()
    {
        ulong until = Time.GetTicksUsec() + PictureBudgetUsec;
        while (_pictures is { Count: > 0 } && Time.GetTicksUsec() < until) MakeNext();
    }

    /// <summary>All that is left; called while the screen is dark, right before a run starts.</summary>
    public static void AllPictures()
    {
        while (_pictures is { Count: > 0 }) MakeNext();
    }

    /// <summary>A picture that fails is left out: this runs behind the dark screen, which must open again.</summary>
    private static void MakeNext()
    {
        var make = _pictures.Dequeue();
        try { make(); }
        catch (Exception e) { GD.PushError($"[EffectWarmup] A picture could not be prepared: {e.Message}"); }
    }

    // ── Code ──

    /// <summary>Compiles the game's methods ahead of their first call. It runs none of them.</summary>
    public static void CompileAhead() => new Thread(() =>
    {
        const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        foreach (var type in typeof(EffectWarmup).Assembly.GetTypes())
        {
            if (type.ContainsGenericParameters) continue;
            foreach (var method in type.GetMethods(all)) Compile(method);
            foreach (var made in type.GetConstructors(all)) if (!made.IsStatic) Compile(made);
        }
    }) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "CompileAhead" }.Start();

    private static void Compile(MethodBase method)
    {
        if (method.IsAbstract || method.ContainsGenericParameters) return;
        try { RuntimeHelpers.PrepareMethod(method.MethodHandle); }
        catch (Exception) { /* it is compiled at its first call instead, as always */ }
    }
}
