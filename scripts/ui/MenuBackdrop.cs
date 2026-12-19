using Godot;

namespace Veilbound.UI;

/// <summary>
/// Atmospheric backdrop for menus.
///  - <see cref="BackdropMode.Crypt"/> (main menu): a hand-drawn pixel crypt interior - brick back
///    wall, four pointed gothic windows glowing with violet moonlight, stone pillars and a flagstone
///    floor (320x180 art at 4x) - with pulsing light shafts from the windows, two flickering
///    torches and drifting fog.
///  - <see cref="BackdropMode.Mist"/> (pause, game over): only the drifting fog, over the dimmed game.
/// Kept dark on purpose so the UI in front of it stays readable.
/// </summary>
public partial class MenuBackdrop : Control
{
    public enum BackdropMode { Crypt, Mist }

    [Export] public BackdropMode Mode { get; set; } = BackdropMode.Crypt;
    [Export] public Color FogColor { get; set; } = new(0.55f, 0.50f, 0.72f);
    [Export] public float FogDensity { get; set; } = 0.26f;

    private const int ArtW = 320, ArtH = 180, Px = 4;
    private static readonly int[] WindowX = { 36, 118, 202, 284 };   // window centres (art pixels)
    private static readonly int[] PillarX = { 77, 160, 243 };        // pillar centres
    private static readonly int[] TorchPillars = { 1 };              // one torch, on the middle pillar (the gap between the menu's two halves)
    private const int WindowTop = 24, WindowBottom = 112, WindowHalfW = 15, FloorY = 140;

    private ShaftLayer _shafts;
    private readonly System.Collections.Generic.List<(TextureRect glow, TextureRect flame)> _torches = new();
    private float _time;
    // Per backdrop, not static: static Godot resources outlive cleanup and are reported as leaks at exit
    private ImageTexture[] _flameFrames;
    private NoiseTexture2D _noise;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        if (Mode == BackdropMode.Crypt)
        {
            var scene = new TextureRect
            {
                Name = "CryptScene",
                Texture = ImageTexture.CreateFromImage(BuildCrypt()),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                TextureFilter = TextureFilterEnum.Nearest,
                MouseFilter = MouseFilterEnum.Ignore
            };
            scene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(scene);

            _shafts = new ShaftLayer { Name = "LightShafts", MouseFilter = MouseFilterEnum.Ignore };
            _shafts.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            AddChild(_shafts);

            foreach (int i in TorchPillars) AddTorch(PillarX[i]);
        }

        // Fog over everything else in the backdrop
        var fog = new ColorRect { Name = "Fog", Color = Colors.White, MouseFilter = MouseFilterEnum.Ignore };
        fog.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        const string fogShader = "res://shaders/menu_fog.gdshader";
        if (ResourceLoader.Exists(fogShader))
        {
            var mat = new ShaderMaterial { Shader = GD.Load<Shader>(fogShader) };
            mat.SetShaderParameter("noise_tex", _noise ??= new NoiseTexture2D
            {
                Width = 256, Height = 256, Seamless = true,
                Noise = new FastNoiseLite { Frequency = 0.02f, FractalOctaves = 4 }
            });
            mat.SetShaderParameter("fog_color", FogColor);
            mat.SetShaderParameter("density", FogDensity);
            mat.SetShaderParameter("height", Mode == BackdropMode.Crypt ? 0.55f : 0.75f);
            fog.Material = mat;
            _fogMaterial = mat;
        }
        AddChild(fog);
    }

    private ShaderMaterial _fogMaterial;

    /// <summary>Recolours the fog (e.g. crimson for a death, gold-violet for a victory).</summary>
    public void SetFogColor(Color color)
    {
        FogColor = color;
        _fogMaterial?.SetShaderParameter("fog_color", color);
    }

    private void AddTorch(int pillarX)
    {
        var glow = new TextureRect
        {
            Name = "TorchGlow",
            Texture = new GradientTexture2D
            {
                Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1.0f, 0.5f),
                Gradient = new Gradient
                {
                    Offsets = new[] { 0f, 1f },
                    Colors = new[] { new Color(1.0f, 0.55f, 0.20f, 0.55f), new Color(1.0f, 0.45f, 0.15f, 0f) }
                }
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(260, 260),
            MouseFilter = MouseFilterEnum.Ignore,
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
        };
        var flame = new TextureRect
        {
            Name = "TorchFlame",
            Texture = FlameFrames()[0],
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Size = new Vector2(6 * Px, 10 * Px),
            TextureFilter = TextureFilterEnum.Nearest,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(Systems.GraphicsQuality.Optional(glow));
        AddChild(flame);
        flame.SetMeta("pillar_x", pillarX);
        _torches.Add((glow, flame));
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        if (Mode != BackdropMode.Crypt) return;

        float sx = Size.X / ArtW, sy = Size.Y / ArtH;
        for (int i = 0; i < _torches.Count; i++)
        {
            var (glow, flame) = _torches[i];
            int px = (int)flame.GetMeta("pillar_x");
            // Sconce sits at art (px, 66); the flame stands on it
            var flamePos = new Vector2((px - 3) * sx, (66 - 10) * sy);
            flame.Position = flamePos.Round();
            flame.Size = new Vector2(6 * sx, 10 * sy);
            flame.Texture = FlameFrames()[(int)(_time * 9f + i * 2) % FlameFrames().Length];
            float flicker = 0.75f + 0.15f * Mathf.Sin(_time * 11f + i * 3f) + 0.08f * Mathf.Sin(_time * 23f + i);
            glow.Modulate = new Color(1, 1, 1, flicker);
            glow.Size = new Vector2(260, 260) * (sx / Px);
            glow.Position = flamePos + new Vector2(3 * sx, 5 * sy) - glow.Size / 2f;
        }
        if (_shafts != null) { _shafts.Time = _time; _shafts.QueueRedraw(); }
    }

    // ── Static crypt art ───────────────────────────────────────────────────

    private static Image BuildCrypt()
    {
        var img = Image.CreateEmpty(ArtW, ArtH, false, Image.Format.Rgba8);
        var deep = new Color(0.035f, 0.025f, 0.06f);
        var mortar = new Color(0.04f, 0.03f, 0.065f);
        var wallA = new Color(0.085f, 0.068f, 0.125f);
        var wallB = new Color(0.105f, 0.086f, 0.150f);
        var frame = new Color(0.17f, 0.145f, 0.235f);
        var frameLit = new Color(0.24f, 0.21f, 0.32f);
        var pillar = new Color(0.15f, 0.13f, 0.21f);
        var pillarLit = new Color(0.21f, 0.18f, 0.29f);
        var pillarShade = new Color(0.08f, 0.07f, 0.12f);
        var floorA = new Color(0.07f, 0.055f, 0.10f);
        var floorB = new Color(0.085f, 0.068f, 0.12f);
        var rng = new RandomNumberGenerator { Seed = 1337 };

        img.Fill(deep);

        // Back wall: bricks (12x6, offset rows), slightly varied, darker towards the vault above
        for (int y = 0; y < FloorY; y++)
            for (int x = 0; x < ArtW; x++)
            {
                int row = y / 6, off = row % 2 == 0 ? 0 : 6;
                bool joint = y % 6 == 5 || (x + off) % 12 == 11;
                rng.Seed = (ulong)(row * 977 + (x + off) / 12 * 131 + 7);
                var c = joint ? mortar : (rng.Randf() < 0.5f ? wallA : wallB);
                float vault = Mathf.Clamp(y / 60f, 0.35f, 1f);
                img.SetPixel(x, y, c * new Color(vault, vault, vault, 1f));
            }

        // Gothic windows: pointed arch, moonlit violet glass, mullion, transom and a rose
        foreach (int cx in WindowX)
            for (int y = WindowTop - 4; y <= WindowBottom + 3; y++)
                for (int x = cx - WindowHalfW - 3; x <= cx + WindowHalfW + 3; x++)
                {
                    float inside = ArchInside(x - cx, y, 0), outer = ArchInside(x - cx, y, 3);
                    if (outer < 0) continue;
                    if (inside < 0) { img.SetPixel(x, y, x < cx ? frameLit : frame); continue; }
                    float t = (y - WindowTop) / (float)(WindowBottom - WindowTop);
                    var glass = new Color(0.26f, 0.19f, 0.44f).Lerp(new Color(0.12f, 0.09f, 0.22f), t);
                    float moon = Mathf.Max(0f, 1f - new Vector2((x - cx) / 9f, (y - WindowTop - 26) / 12f).Length());
                    glass = glass.Lerp(new Color(0.62f, 0.56f, 0.86f), moon * 0.6f);
                    bool mullion = x == cx;
                    bool transom = y == WindowTop + 46 || y == WindowTop + 47;
                    float rose = new Vector2(x - cx, y - (WindowTop + 14)).Length();
                    if (mullion || transom || (rose > 5.2f && rose < 6.6f)) glass = frame;
                    img.SetPixel(x, y, glass);
                }

        // Pillars with capitals and bases
        foreach (int cx in PillarX)
        {
            for (int y = 8; y < FloorY; y++)
                for (int x = cx - 7; x <= cx + 7; x++)
                {
                    bool capital = y < 16, baseBlock = y >= FloorY - 8;
                    int half = capital || baseBlock ? 9 : 7;
                    if (Mathf.Abs(x - cx) > half && !(capital || baseBlock)) continue;
                    var c = x < cx - 3 ? pillarLit : x > cx + 4 ? pillarShade : pillar;
                    if (y % 18 == 0) c = pillarShade;                        // stone courses
                    img.SetPixel(x, y, c);
                }
            for (int y = 6; y < 16; y++) for (int x = cx - 9; x <= cx + 9; x++) img.SetPixel(x, y, y == 6 ? frameLit : (y > 13 ? pillarShade : pillar));
            for (int y = FloorY - 8; y < FloorY; y++) for (int x = cx - 9; x <= cx + 9; x++) img.SetPixel(x, y, y == FloorY - 8 ? frameLit : pillar);
        }

        // Torch sconces on the outer pillars (the flames are animated separately)
        foreach (int i in TorchPillars)
        {
            int cx = PillarX[i];
            for (int x = cx - 4; x <= cx + 4; x++) img.SetPixel(x, 66, new Color(0.22f, 0.18f, 0.16f));
            for (int y = 66; y < 72; y++) img.SetPixel(cx, y, new Color(0.18f, 0.14f, 0.12f));
        }

        // Flagstone floor: rows of slabs, darker towards the front, a lit step edge
        for (int y = FloorY; y < ArtH; y++)
        {
            int band = (y - FloorY) / 8;
            for (int x = 0; x < ArtW; x++)
            {
                bool joint = (y - FloorY) % 8 == 7 || (x + band * 9) % 26 == 0;
                var c = joint ? mortar : ((x + band * 9) / 26 % 2 == 0 ? floorA : floorB);
                float dark = 1f - (y - FloorY) / 70f;
                img.SetPixel(x, y, c * new Color(dark, dark, dark, 1f));
            }
        }
        for (int x = 0; x < ArtW; x++) img.SetPixel(x, FloorY, frame);
        return img;
    }

    /// <summary>
    /// Signed "inside" test for a pointed (gothic) arch window centred at dx = 0: >= 0 inside the
    /// opening grown by <paramref name="grow"/> pixels, &lt; 0 outside.
    /// </summary>
    private static float ArchInside(int dx, int y, int grow)
    {
        float hw = WindowHalfW + grow;
        if (y > WindowBottom + grow) return -1;
        float springY = WindowTop + 18;                  // where the straight sides end and the arch begins
        if (y >= springY) return hw - Mathf.Abs(dx);
        // Pointed arch: two circles of radius ~1.4*hw centred on the opposite side of the opening
        float r = hw * 1.45f;
        float ccx = dx < 0 ? hw * 0.45f : -hw * 0.45f;
        float d = new Vector2(dx - ccx, y - springY).Length();
        return y >= WindowTop - grow ? r - d : -1;
    }

    private ImageTexture[] FlameFrames()
    {
        if (_flameFrames != null) return _flameFrames;
        string[][] frames =
        {
            new[] { "..#...", "..##..", ".#y#..", ".#yy#.", "#yyy#.", "#yoy#.", "#ooo#.", ".#o#..", "..#...", "......" },
            new[] { "...#..", "..##..", "..#y#.", ".#yy#.", ".#yyy#", ".#yoy#", ".#ooo#", "..#o#.", "...#..", "......" },
            new[] { "..#...", ".##...", ".#y#..", "#yy#..", "#yyy#.", "#yoy#.", ".#oo#.", ".#o#..", "..#...", "......" },
        };
        var red = new Color(0.95f, 0.30f, 0.10f);
        var yellow = new Color(1.0f, 0.82f, 0.35f);
        var orange = new Color(1.0f, 0.55f, 0.15f);
        _flameFrames = new ImageTexture[frames.Length];
        for (int f = 0; f < frames.Length; f++)
        {
            var img = Image.CreateEmpty(6, 10, false, Image.Format.Rgba8);
            img.Fill(Colors.Transparent);
            for (int y = 0; y < 10; y++)
                for (int x = 0; x < 6; x++)
                {
                    char ch = frames[f][y][x];
                    if (ch == '.') continue;
                    img.SetPixel(x, y, ch == '#' ? red : ch == 'y' ? yellow : orange);
                }
            _flameFrames[f] = ImageTexture.CreateFromImage(img);
        }
        return _flameFrames;
    }

    /// <summary>Soft diagonal moonlight shafts falling from the windows, slowly breathing.</summary>
    private partial class ShaftLayer : Control
    {
        public float Time;

        public override void _Ready() =>
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

        public override void _Draw()
        {
            float sx = Size.X / ArtW, sy = Size.Y / ArtH;
            for (int i = 0; i < WindowX.Length; i++)
            {
                float a = 0.045f + 0.025f * Mathf.Sin(Time * 0.6f + i * 1.7f);
                var c = new Color(0.55f, 0.48f, 0.85f, a);
                float top = WindowTop + 30, bottom = ArtH;
                float x0 = WindowX[i] - 9, x1 = WindowX[i] + 9, slant = 34;
                var poly = new[]
                {
                    new Vector2(x0 * sx, top * sy), new Vector2(x1 * sx, top * sy),
                    new Vector2((x1 - slant) * sx, bottom * sy), new Vector2((x0 - slant - 10) * sx, bottom * sy)
                };
                DrawColoredPolygon(poly, c);
            }
        }
    }
}
