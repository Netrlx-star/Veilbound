using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Generates rich, authentic pixel-art assets for Veilbound.
/// Automatically creates and saves PNG files to disk in `assets/`
/// and provides ready-to-use ImageTextures at runtime.
/// </summary>
public static class AssetGenerator
{
    private static bool _initialized = false;

    // Cached textures
    public static Texture2D PlayerTexture { get; private set; }
    public static Texture2D KnightTexture { get; private set; }
    public static Texture2D FlyTexture { get; private set; }
    public static Texture2D ChaserTexture { get; private set; }
    public static Texture2D GuardTexture { get; private set; }
    public static Texture2D ShooterTexture { get; private set; }
    public static Texture2D ChargerTexture { get; private set; }
    public static Texture2D TurretTexture { get; private set; }
    public static Texture2D SlimeTexture { get; private set; }
    public static Texture2D GoliathBossTexture { get; private set; }

    // Boss puppet parts (built on first use, in memory only): bodies without their legs/wings,
    // which Bosses.Puppets animate separately
    private static Texture2D _weaverTorso, _weaverAbdomen;
    // The Weaver's rig parts, on the same 64x64 canvas: the hooded torso, and the abdomen that swings behind it
    public static Texture2D ShadowWeaverTorsoTexture => _weaverTorso ??= ImageTexture.CreateFromImage(BuildShadowWeaverSprite(64, 64, withLegs: false, withAbdomen: false));
    public static Texture2D ShadowWeaverAbdomenTexture => _weaverAbdomen ??= ImageTexture.CreateFromImage(BuildShadowWeaverSprite(64, 64, withLegs: false, withTorso: false));
    // The Goliath's rig parts: the body without its forearms and fists, and the two fists
    public static Texture2D GoliathBodyTexture => _goliathBody ??= ImageTexture.CreateFromImage(BuildGoliathPart(GoliathPart.Body));
    // From its second phase on the Goliath has lost a shoulder plate; the whole figure for its afterimages
    public static Texture2D GoliathWornBodyTexture => _goliathWornBody ??= ImageTexture.CreateFromImage(BuildGoliathPart(GoliathPart.Body, worn: true));
    public static Texture2D GoliathWornWholeTexture => _goliathWornWhole ??= ImageTexture.CreateFromImage(RenderGoliath(GoliathGrid(worn: true), 64, 64));
    private static Texture2D _goliathWornBody, _goliathWornWhole;
    /// <summary>The Weaver's abdomen by damage: 0 whole, 1 a violet crack, 2 the crack is open.</summary>
    public static Texture2D WeaverAbdomenTexture(int damage) => damage <= 0 ? ShadowWeaverAbdomenTexture :
        _weaverCracked[Mathf.Min(damage, 2) - 1] ??= ImageTexture.CreateFromImage(CrackAbdomen(BuildShadowWeaverSprite(64, 64, withLegs: false, withTorso: false), damage));
    private static readonly Texture2D[] _weaverCracked = new Texture2D[2];
    /// <summary>The Moulted Weaver: her own body in the colours of old bone.</summary>
    public static Texture2D WeaverTorsoTexture(bool moulted) => !moulted ? ShadowWeaverTorsoTexture :
        _boneTorso ??= ImageTexture.CreateFromImage(Recolour(BuildShadowWeaverSprite(64, 64, withLegs: false, withAbdomen: false), BoneOf));
    public static Texture2D WeaverAbdomenTexture(int damage, bool moulted) => !moulted ? WeaverAbdomenTexture(damage) :
        _boneAbdomen[Mathf.Clamp(damage, 0, 2)] ??= ImageTexture.CreateFromImage(Recolour(WeaverAbdomenTexture(damage).GetImage(), BoneOf));
    private static Texture2D _boneTorso;
    private static readonly Texture2D[] _boneAbdomen = new Texture2D[3];
    private static Color BoneOf(Color c) => new Color(0.16f, 0.14f, 0.18f).Lerp(new Color(0.98f, 0.96f, 0.90f), Mathf.Clamp(Mathf.Pow(c.Luminance, 0.5f) * 1.55f, 0f, 1f));

    /// <summary>A picture of the Goliath with his fire out: the lava is ash white, the stone blue-grey.</summary>
    public static Texture2D QuenchedStone(Texture2D known) =>
        _quenched.TryGetValue(known, out var made) ? made : _quenched[known] = ImageTexture.CreateFromImage(Recolour(known.GetImage(), QuenchedOf));
    private static readonly System.Collections.Generic.Dictionary<Texture2D, Texture2D> _quenched = new();
    private static Color QuenchedOf(Color c) => c.R > 0.9f ? new Color(0.72f, 0.77f, 0.86f).Lerp(Colors.White, c.G) : new Color(c.Luminance * 1.25f, c.Luminance * 1.42f, c.Luminance * 1.75f);

    private static Image Recolour(Image img, System.Func<Color, Color> to)
    {
        for (int y = 0; y < img.GetHeight(); y++)
            for (int x = 0; x < img.GetWidth(); x++)
                if (img.GetPixel(x, y) is { A: > 0f } c) img.SetPixel(x, y, new Color(to(c), c.A));
        return img;
    }

    /// <summary>The Sovereign's wing after its last fight: the long feathers are broken off halfway.</summary>
    public static Texture2D SovereignBrokenWingTexture => _sovereignBrokenWing ??= ImageTexture.CreateFromImage(BreakWing(BuildSovereignWing(eclipse: true)));
    private static Texture2D _sovereignBrokenWing;

    /// <summary>A jagged crack down the left of the abdomen, clear of the rune; open it is wider and lit from inside.</summary>
    private static Image CrackAbdomen(Image img, int damage)
    {
        var glow = new Color(0.80f, 0.42f, 1.0f);
        var core = new Color(1.0f, 0.88f, 1.0f);
        int[] at = { 24, 25, 25, 24, 23, 23, 24, 25, 26, 26, 25, 24, 24, 25 };   // x per row from y 39 on
        for (int i = 0; i < at.Length; i++)
        {
            int y = 39 + i, wide = damage >= 2 ? 1 + (i is > 2 and < 11 ? 1 : 0) : 0;
            for (int x = at[i] - wide; x <= at[i] + wide; x++)
                if (img.GetPixel(x, y).A > 0f) img.SetPixel(x, y, damage >= 2 && x == at[i] ? core : glow);
            if (damage >= 2 && i % 4 == 1)   // side cracks
                for (int k = 1; k <= 3; k++)
                    if (img.GetPixel(at[i] - wide - k, y + k / 2).A > 0f) img.SetPixel(at[i] - wide - k, y + k / 2, glow);
        }
        return img;
    }

    /// <summary>Cuts the feathers off along a jagged line and leaves glowing stumps.</summary>
    private static Image BreakWing(Image img)
    {
        for (int y = 0; y < img.GetHeight(); y++)
        {
            int cut = 17 + (y * 5) % 4 - y / 6;   // everything left of it is gone
            for (int x = 0; x < cut; x++) img.SetPixel(x, y, Colors.Transparent);
            if (img.GetPixel(cut, y).A > 0f) img.SetPixel(cut, y, new Color(1.0f, 0.55f, 0.28f));
        }
        return img;
    }

    public static Texture2D GoliathFistLeftTexture => _goliathFistL ??= ImageTexture.CreateFromImage(BuildGoliathPart(GoliathPart.FistLeft));
    public static Texture2D GoliathFistRightTexture => _goliathFistR ??= ImageTexture.CreateFromImage(BuildGoliathPart(GoliathPart.FistRight));
    private static Texture2D _goliathBody, _goliathFistL, _goliathFistR;
    // The Sovereign's rig parts, each in its two palettes (gilded, and eclipsed for phase 3 on): the body
    // without wings, hands and blades; a wing; the whole figure (afterimages)
    private static readonly Texture2D[] _sovereignBody = new Texture2D[2], _sovereignWing = new Texture2D[2];
    private static Texture2D _sovereignWholeEclipsed;
    public static Texture2D SovereignBodyTexture(bool eclipse) => _sovereignBody[eclipse ? 1 : 0] ??=
        ImageTexture.CreateFromImage(BuildVeilSovereignSprite(64, 64, withWings: false, withBlades: false, eclipse: eclipse));
    public static Texture2D SovereignWingTexture(bool eclipse) => _sovereignWing[eclipse ? 1 : 0] ??= ImageTexture.CreateFromImage(BuildSovereignWing(eclipse));
    public static Texture2D SovereignWholeTexture(bool eclipse) => !eclipse ? VeilSovereignBossTexture :
        _sovereignWholeEclipsed ??= ImageTexture.CreateFromImage(BuildVeilSovereignSprite(64, 64, eclipse: true));

    /// <summary>A Verdict Wall feather, the same seen from both ends (it flies left or right).</summary>
    public static Texture2D SovereignFeatherTexture => _sovereignFeather ??= ImageTexture.CreateFromImage(BuildSovereignFeather());
    private static Texture2D _sovereignFeather;

    private static Image BuildSovereignFeather()
    {
        const int w = 25, h = 13;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2) / 12.5f, dy = (y - h / 2) / 6.5f, d = dx * dx + Mathf.Abs(dy);   // a leaf: pointed ends
                if (d > 1f) continue;
                img.SetPixel(x, y, y == h / 2 ? new Color(1.0f, 0.93f, 0.75f) : d > 0.72f ? new Color(0.42f, 0.10f, 0.08f) : new Color(1.0f, 0.50f, 0.22f));
            }
        return img;
    }

    /// <summary>Directions a Sovereign blade is drawn in: turning a finished sprite would break its pixels.</summary>
    public const int SovereignBladeFrames = 32;
    public const float SovereignBladeLength = 27f;
    private static readonly Texture2D[] _sovereignBlades = new Texture2D[SovereignBladeFrames];
    /// <summary>One of the Sovereign's blades pointing at frame × 360/32 degrees, its grip in the middle of the image.</summary>
    public static Texture2D SovereignBladeTexture(int frame) => _sovereignBlades[frame] ??= ImageTexture.CreateFromImage(BuildSovereignBlade(frame));

    private static Image BuildSovereignBlade(int frame)
    {
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        Color outline = new(0.10f, 0.07f, 0.04f), steel = new(0.80f, 0.95f, 1.0f), edge = new(1f, 1f, 1f),
            shade = new(0.45f, 0.62f, 0.80f), gold = new(1.0f, 0.80f, 0.28f), goldDark = new(0.70f, 0.50f, 0.12f);
        var dir = Vector2.FromAngle(frame * Mathf.Tau / SovereignBladeFrames);
        var side = dir.Orthogonal();
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x - size / 2 + 0.5f, y - size / 2 + 0.5f);
                float along = p.Dot(dir), off = p.Dot(side), wide = Mathf.Abs(off);
                Color? c = null;
                if (along >= 2f && along <= SovereignBladeLength)
                {
                    float half = Mathf.Min(2.4f, (SovereignBladeLength - along) * 0.45f);   // tapers to the point
                    if (wide <= half) c = off > 0.8f ? edge : off < -0.8f ? shade : steel;
                    else if (wide <= half + 1f) c = outline;
                }
                else if (along >= 0f && along < 2f && wide <= 4.5f) c = gold;       // cross-guard
                else if (along >= -5f && along < 0f && wide <= 1.1f) c = goldDark;  // grip
                if (c is Color col) img.SetPixel(x, y, col);
            }
        return img;
    }

    /// <summary>
    /// The Veil Sovereign's left wing (the right one is the same image flipped): 32x30 px, the
    /// shoulder joint at the top-right corner. Five long primary feathers fanning out and down over
    /// two rows of short coverts, pale violet with gilded quills.
    /// </summary>
    private static Image BuildSovereignWing(bool eclipse)
    {
        const int w = 32, h = 30;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var outline = new Color(0.10f, 0.07f, 0.12f);
        var dark = eclipse ? new Color(0.20f, 0.10f, 0.20f) : new Color(0.36f, 0.30f, 0.50f);
        var mid = eclipse ? new Color(0.38f, 0.16f, 0.28f) : new Color(0.56f, 0.50f, 0.74f);
        var light = eclipse ? new Color(0.92f, 0.38f, 0.34f) : new Color(0.80f, 0.76f, 0.94f);
        var quill = eclipse ? new Color(1.0f, 0.55f, 0.28f) : new Color(1.0f, 0.82f, 0.36f);

        void Plot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c); }

        // Primaries: from the shoulder (31, 1) fanning out-and-down; longest at the top
        for (int f = 0; f < 5; f++)
        {
            float angle = Mathf.DegToRad(168 + f * 15); // pointing left, rotating downwards
            int len = 30 - f * 4;
            var dir = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
            for (int i = 0; i < len; i++)
            {
                var p = new Vector2(31, 1 + f * 2) + dir * i;
                int x = Mathf.RoundToInt(p.X), y = Mathf.RoundToInt(p.Y);
                bool tip = i > len - 4;
                Plot(x, y - 1, outline);
                Plot(x, y, i < 3 ? quill : tip ? light : (f % 2 == 0 ? mid : dark));
                Plot(x, y + 1, tip ? mid : dark);
                Plot(x, y + 2, outline);
            }
        }
        // Coverts: two rows of short rounded feathers over the primaries' roots
        for (int row = 0; row < 2; row++)
            for (int k = 0; k < 6 - row * 2; k++)
            {
                int cx = 27 - k * 3 - row * 2, cy = 3 + row * 3 + k / 2;
                Plot(cx, cy, outline); Plot(cx - 1, cy + 1, light); Plot(cx, cy + 1, mid); Plot(cx + 1, cy + 1, mid);
                Plot(cx - 1, cy + 2, outline); Plot(cx, cy + 2, outline); Plot(cx + 1, cy + 2, outline);
            }
        // Wing bone along the top edge
        for (int x = 14; x <= 31; x++) { Plot(x, 0, outline); Plot(x, 1, quill); }
        return img;
    }
    public static Texture2D ShadowWeaverBossTexture { get; private set; }
    public static Texture2D VeilSovereignBossTexture { get; private set; }

    // Themes
    public static Texture2D FloorTileTexture { get; private set; }
    public static Texture2D WallTileTexture { get; private set; }

    public static Texture2D SpaceshipFloorTexture { get; private set; }
    public static Texture2D SpaceshipWallTexture { get; private set; }

    public static Texture2D DesertFloorTexture { get; private set; }
    public static Texture2D DesertWallTexture { get; private set; }

    public static Texture2D DessertFloorTexture { get; private set; }
    public static Texture2D DessertWallTexture { get; private set; }

    // Decals
    public static Texture2D DecalRuneTexture { get; private set; }
    public static Texture2D DecalTechTexture { get; private set; }
    public static Texture2D DecalSandTexture { get; private set; }
    public static Texture2D DecalCandyTexture { get; private set; }
    public static Texture2D DecalBloodTexture { get; private set; }

    // Obstacles & Items
    public static Texture2D RockObstacleTexture { get; private set; }
    public static Texture2D PotObstacleTexture { get; private set; }
    public static Texture2D BombEntityTexture { get; private set; }
    public static Texture2D BrokerTexture { get; private set; }
    public static Texture2D BrazierTexture { get; private set; }

    /// <summary>Every picture above that is painted at its first use, one step each.</summary>
    public static System.Collections.Generic.IEnumerable<System.Action> LatePictures()
    {
        yield return () => _ = ShadowWeaverTorsoTexture;
        for (int i = 0; i <= 2; i++) { int damage = i; yield return () => WeaverAbdomenTexture(damage); }
        yield return () => WeaverTorsoTexture(moulted: true);
        for (int i = 0; i <= 2; i++) { int damage = i; yield return () => WeaverAbdomenTexture(damage, moulted: true); }
        yield return () => _ = GoliathBodyTexture;
        yield return () => _ = GoliathWornBodyTexture;
        yield return () => _ = GoliathWornWholeTexture;
        yield return () => _ = GoliathFistLeftTexture;
        yield return () => _ = GoliathFistRightTexture;
        foreach (var known in new System.Func<Texture2D>[] { () => GoliathBodyTexture, () => GoliathWornBodyTexture, () => GoliathFistLeftTexture, () => GoliathFistRightTexture, () => GoliathBossTexture, () => GoliathWornWholeTexture })
            yield return () => { InitializeAssets(); QuenchedStone(known()); };
        foreach (bool eclipse in new[] { false, true })
        {
            yield return () => SovereignBodyTexture(eclipse);
            yield return () => SovereignWingTexture(eclipse);
        }
        yield return () => SovereignWholeTexture(true);
        yield return () => _ = SovereignBrokenWingTexture;
        yield return () => _ = SovereignFeatherTexture;
        for (int i = 0; i < SovereignBladeFrames; i++) { int frame = i; yield return () => SovereignBladeTexture(frame); }
    }

    public static void InitializeAssets()
    {
        if (_initialized) return;
        _initialized = true;

        PlayerTexture = GenerateAndSave("res://assets/characters/player.png", BuildPlayerSprite(32, 32));
        KnightTexture = GenerateAndSave("res://assets/characters/knight.png", BuildKnightSprite(32, 32));
        FlyTexture = GenerateAndSave("res://assets/enemies/fly.png", BuildFlySprite(24, 24));
        ChaserTexture = GenerateAndSave("res://assets/enemies/chaser.png", BuildChaserSprite(32, 32));
        GuardTexture = GenerateAndSave("res://assets/enemies/guard.png", BuildGuardSprite(32, 32));
        ShooterTexture = GenerateAndSave("res://assets/enemies/shooter.png", BuildShooterSprite(32, 32));
        ChargerTexture = GenerateAndSave("res://assets/enemies/charger.png", BuildChargerSprite(32, 32));
        TurretTexture = GenerateAndSave("res://assets/enemies/turret.png", BuildTurretSprite(32, 32));
        SlimeTexture = GenerateAndSave("res://assets/enemies/slime.png", BuildSlimeSprite(28, 24));
        GoliathBossTexture = GenerateAndSave("res://assets/bosses/goliath.png", BuildGoliathSprite(64, 64));
        ShadowWeaverBossTexture = GenerateAndSave("res://assets/bosses/shadow_weaver.png", BuildShadowWeaverSprite(64, 64));
        VeilSovereignBossTexture = GenerateAndSave("res://assets/bosses/veil_sovereign.png", BuildVeilSovereignSprite(64, 64));

        FloorTileTexture = GenerateAndSave("res://assets/environments/floor_tile.png", BuildFloorTexture(64, 64));
        WallTileTexture = GenerateAndSave("res://assets/environments/wall_stone.png", BuildWallTexture(64, 64));

        SpaceshipFloorTexture = GenerateAndSave("res://assets/environments/floor_spaceship.png", BuildSpaceshipFloor(64, 64));
        SpaceshipWallTexture = GenerateAndSave("res://assets/environments/wall_spaceship.png", BuildSpaceshipWall(64, 64));

        DesertFloorTexture = GenerateAndSave("res://assets/environments/floor_desert.png", BuildDesertFloor(64, 64));
        DesertWallTexture = GenerateAndSave("res://assets/environments/wall_desert.png", BuildDesertWall(64, 64));

        DessertFloorTexture = GenerateAndSave("res://assets/environments/floor_dessert.png", BuildDessertFloor(64, 64));
        DessertWallTexture = GenerateAndSave("res://assets/environments/wall_dessert.png", BuildDessertWall(64, 64));

        DecalRuneTexture = GenerateAndSave("res://assets/environments/decal_rune.png", BuildRuneDecal(64, 64));
        DecalTechTexture = GenerateAndSave("res://assets/environments/decal_tech.png", BuildTechDecal(64, 64));
        DecalSandTexture = GenerateAndSave("res://assets/environments/decal_sand.png", BuildSandDecal(48, 48));
        DecalCandyTexture = GenerateAndSave("res://assets/environments/decal_candy.png", BuildCandyDecal(48, 48));
        DecalBloodTexture = GenerateAndSave("res://assets/environments/decal_blood.png", BuildBloodDecal(32, 32));

        RockObstacleTexture = GenerateAndSave("res://assets/environments/rock.png", BuildRockTexture(32, 32));
        PotObstacleTexture = GenerateAndSave("res://assets/environments/pot.png", BuildPotTexture(32, 32));
        BombEntityTexture = GenerateAndSave("res://assets/items/bomb.png", BuildBombTexture(24, 24));
        BrokerTexture = GenerateAndSave("res://assets/characters/broker.png", BuildBrokerSprite(40, 48));
        BrazierTexture = GenerateAndSave("res://assets/environments/brazier.png", BuildBrazierSprite(20, 20));

        GD.Print("Veilbound pixel assets successfully generated and cached!");
    }

    private static ImageTexture GenerateAndSave(string path, Image image)
    {
        // Exported builds pack res:// read-only: just use the in-memory texture there.
        // Writing the PNGs is only useful (and only possible) when running from the editor/project.
        if (!OS.HasFeature("editor"))
        {
            return ImageTexture.CreateFromImage(image);
        }

        string globalPath = ProjectSettings.GlobalizePath(path);
        string dir = System.IO.Path.GetDirectoryName(globalPath);
        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
        {
            System.IO.Directory.CreateDirectory(dir);
        }

        image.SavePng(path);
        return ImageTexture.CreateFromImage(image);
    }

    // ══════════════════════════════════════════════
    //  BOSS: THE SHADOW WEAVER (hooded arachnid sorceress)
    // ══════════════════════════════════════════════
    private static Image BuildShadowWeaverSprite(int w, int h, bool withLegs = true, bool withAbdomen = true, bool withTorso = true)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var outline = new Color(0.06f, 0.03f, 0.10f);
        var legDark = new Color(0.16f, 0.09f, 0.26f);
        var legLight = new Color(0.34f, 0.22f, 0.52f);
        var abdomen = new Color(0.22f, 0.12f, 0.36f);
        var abdomenShade = new Color(0.13f, 0.07f, 0.22f);
        var abdomenShine = new Color(0.40f, 0.26f, 0.62f);
        var rune = new Color(0.78f, 0.52f, 1.0f);
        var hood = new Color(0.30f, 0.16f, 0.48f);
        var hoodShade = new Color(0.18f, 0.09f, 0.30f);
        var face = new Color(0.05f, 0.02f, 0.08f);
        var eye = new Color(0.40f, 0.95f, 1.0f);
        var eyeHot = new Color(0.95f, 0.45f, 1.0f);

        void Plot(int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c);
        }

        void Line(int x0, int y0, int x1, int y1, Color c, int thickness)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0 : (float)i / steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int ox = 0; ox < thickness; ox++)
                    for (int oy = 0; oy < thickness; oy++)
                        Plot(x + ox, y + oy, c);
            }
        }

        void Ellipse(float cx, float cy, float rx, float ry, Color fill, Color shade, Color shine)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d > 1.0f) continue;
                    if (d > 0.82f) Plot(x, y, outline);
                    else if (dx > 0.35f || dy > 0.45f) Plot(x, y, shade);
                    else if (dx < -0.25f && dy < -0.2f) Plot(x, y, shine);
                    else Plot(x, y, fill);
                }
            }
        }

        // 8 jointed legs (4 per side): hip -> knee (raised) -> foot
        int[] hipY = { 30, 33, 36, 39 };
        int[] kneeY = { 14, 20, 26, 33 };
        int[] footY = { 24, 34, 46, 56 };
        int[] kneeX = { 12, 7, 6, 10 };
        int[] footX = { 3, 1, 2, 6 };
        for (int i = 0; withLegs && i < 4; i++) // the boss puppet draws animated legs instead
        {
            // left
            Line(27, hipY[i], kneeX[i], kneeY[i], legDark, 2);
            Line(kneeX[i], kneeY[i], footX[i], footY[i], legDark, 2);
            Plot(kneeX[i], kneeY[i], legLight);
            // right (mirrored)
            Line(36, hipY[i], 63 - kneeX[i], kneeY[i], legDark, 2);
            Line(63 - kneeX[i], kneeY[i], 63 - footX[i], footY[i], legDark, 2);
            Plot(63 - kneeX[i], kneeY[i], legLight);
        }

        // Abdomen (large, lower) with glowing hourglass rune
        if (withAbdomen) Ellipse(31.5f, 46.0f, 14.0f, 12.0f, abdomen, abdomenShade, abdomenShine);
        for (int y = 40; withAbdomen && y <= 52; y++)
        {
            int half = Mathf.Abs(y - 46);
            int width = 1 + half / 2;
            for (int x = 31 - width + 1; x <= 32 + width - 1; x++)
            {
                if (y == 46 || half >= 2) Plot(x, y, rune);
            }
        }

        if (!withTorso) return img;

        // Cephalothorax / hooded torso
        Ellipse(31.5f, 30.0f, 9.5f, 9.0f, hood, hoodShade, abdomenShine);

        // Pointed hood rising above the head
        for (int y = 8; y <= 24; y++)
        {
            float t = (y - 8) / 16.0f;
            int half = Mathf.RoundToInt(Mathf.Lerp(1.0f, 9.0f, t));
            for (int x = 32 - half; x <= 31 + half; x++)
            {
                bool edge = x == 32 - half || x == 31 + half;
                Plot(x, y, edge ? outline : (x > 32 ? hoodShade : hood));
            }
        }

        // Shadowed face opening
        for (int y = 17; y <= 25; y++)
        {
            int half = y < 20 ? 3 : 5;
            for (int x = 32 - half; x <= 31 + half; x++) Plot(x, y, face);
        }

        // Cluster of six glowing eyes
        Plot(28, 20, eye); Plot(35, 20, eye);
        Plot(30, 19, eyeHot); Plot(33, 19, eyeHot);
        Plot(29, 22, eye); Plot(34, 22, eye);
        Plot(31, 21, eye); Plot(32, 21, eye);

        // Pedipalps / fangs
        Plot(30, 26, rune); Plot(33, 26, rune);
        Plot(30, 27, outline); Plot(33, 27, outline);

        return img;
    }

    // ══════════════════════════════════════════════
    //  ENEMY: HORNED CHARGER (squat bull-beast with curved horns)
    // ══════════════════════════════════════════════
    private static Image BuildChargerSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var outline = new Color(0.10f, 0.05f, 0.03f);
        var hide = new Color(0.52f, 0.26f, 0.16f);
        var hideShade = new Color(0.34f, 0.16f, 0.10f);
        var hideLight = new Color(0.68f, 0.40f, 0.24f);
        var horn = new Color(0.92f, 0.86f, 0.70f);
        var hornShade = new Color(0.66f, 0.58f, 0.44f);
        var eye = new Color(1.0f, 0.25f, 0.15f);
        var hoof = new Color(0.16f, 0.12f, 0.10f);

        void Plot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c); }

        // Bulky body
        for (int y = 12; y <= 27; y++)
        {
            for (int x = 5; x <= 26; x++)
            {
                float dx = (x - 15.5f) / 10.5f, dy = (y - 19.5f) / 8.0f;
                float d = dx * dx + dy * dy;
                if (d > 1.0f) continue;
                if (d > 0.82f) Plot(x, y, outline);
                else if (y > 23 || x > 22) Plot(x, y, hideShade);
                else if (y < 16 && x < 14) Plot(x, y, hideLight);
                else Plot(x, y, hide);
            }
        }

        // Stubby legs with hooves
        int[] legX = { 8, 13, 19, 24 };
        foreach (int lx in legX)
        {
            for (int y = 26; y <= 29; y++) { Plot(lx, y, hideShade); Plot(lx + 1, y, hideShade); }
            Plot(lx, 30, hoof); Plot(lx + 1, 30, hoof);
        }

        // Head (lowered, charging) and snout
        for (int y = 10; y <= 19; y++)
            for (int x = 10; x <= 21; x++)
            {
                float dx = (x - 15.5f) / 5.5f, dy = (y - 14.5f) / 4.8f;
                float d = dx * dx + dy * dy;
                if (d <= 1.0f) Plot(x, y, d > 0.75f ? outline : hide);
            }
        for (int x = 13; x <= 18; x++) { Plot(x, 18, hideLight); Plot(x, 19, outline); }
        Plot(14, 18, outline); Plot(17, 18, outline); // nostrils

        // Glaring eyes
        Plot(12, 13, eye); Plot(13, 13, eye); Plot(18, 13, eye); Plot(19, 13, eye);

        // Curved horns sweeping up and out
        int[,] hornL = { { 10, 11 }, { 9, 10 }, { 8, 9 }, { 7, 7 }, { 7, 6 }, { 8, 4 }, { 9, 3 } };
        for (int i = 0; i < hornL.GetLength(0); i++)
        {
            int hx = hornL[i, 0], hy = hornL[i, 1];
            Plot(hx, hy, i < 4 ? horn : hornShade);
            Plot(hx + 1, hy, i < 4 ? hornShade : horn);
            Plot(31 - hx, hy, i < 4 ? horn : hornShade);
            Plot(30 - hx, hy, i < 4 ? hornShade : horn);
        }

        return img;
    }

    // ══════════════════════════════════════════════
    //  ENEMY: STONE EYE TURRET (obsidian totem with a single eye)
    // ══════════════════════════════════════════════
    /// <summary>Grave Guard: a green-bronze bell for a helmet, a long coat, a spade held upright.</summary>
    private static Image BuildGuardSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var outline = new Color(0.05f, 0.06f, 0.07f);
        var bell = new Color(0.36f, 0.50f, 0.43f);
        var bellLight = new Color(0.58f, 0.74f, 0.60f);
        var bellDark = new Color(0.21f, 0.31f, 0.29f);
        var rim = new Color(0.66f, 0.55f, 0.30f);
        var eye = new Color(1.0f, 0.62f, 0.28f);
        var coat = new Color(0.27f, 0.25f, 0.33f);
        var coatLight = new Color(0.38f, 0.36f, 0.45f);
        var coatDark = new Color(0.17f, 0.15f, 0.22f);
        var wood = new Color(0.45f, 0.32f, 0.20f);
        var iron = new Color(0.70f, 0.74f, 0.80f);
        var ironDark = new Color(0.44f, 0.48f, 0.56f);

        void Plot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c); }
        // One row of a body, lit from the left, with an outline at both ends
        void Row(int y, int from, int to, Color light, Color mid, Color dark)
        {
            for (int x = from; x <= to; x++)
                Plot(x, y, x == from || x == to ? outline : x <= from + 3 ? light : x >= to - 3 ? dark : mid);
        }

        // Coat, wider towards the ground
        for (int y = 16; y <= 29; y++) Row(y, 8 - (y - 16) / 5, 20 + (y - 16) / 5, coatLight, coat, coatDark);
        for (int x = 7; x <= 21; x++) Plot(x, 30, outline);
        for (int y = 19; y <= 29; y++) Plot(14, y, coatDark);

        // Bell: a crown, shoulders, and a flared rim
        int[] half = { 1, 1, 3, 4, 5, 5, 6, 6, 6, 7, 7, 7, 8 };
        for (int i = 0; i < half.Length; i++) Row(2 + i, 14 - half[i], 14 + half[i], bellLight, bell, bellDark);
        for (int x = 5; x <= 23; x++) { Plot(x, 15, x is 5 or 23 ? outline : rim); Plot(x, 16, outline); }

        // Two lights behind a dark slit
        for (int x = 10; x <= 18; x++) { Plot(x, 11, outline); Plot(x, 12, outline); }
        Plot(12, 11, eye); Plot(12, 12, eye); Plot(16, 11, eye); Plot(16, 12, eye);

        // The spade: blade up, handle down to the ground, a hand around it
        for (int y = 11; y <= 30; y++) { Plot(26, y, wood); Plot(27, y, outline); Plot(25, y, outline); }
        for (int y = 1; y <= 10; y++)
        {
            int wide = y == 1 ? 1 : y == 2 ? 2 : 3;
            for (int x = 26 - wide; x <= 26 + wide; x++)
                Plot(x, y, x == 26 - wide || x == 26 + wide || y is 1 or 10 ? outline : x < 27 ? iron : ironDark);
        }
        for (int y = 20; y <= 22; y++) for (int x = 22; x <= 27; x++) Plot(x, y, y == 20 || x == 27 ? outline : bellDark);

        return img;
    }

    private static Image BuildTurretSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var outline = new Color(0.03f, 0.02f, 0.05f);
        var stone = new Color(0.16f, 0.13f, 0.20f);
        var stoneLight = new Color(0.30f, 0.26f, 0.36f);
        var stoneDark = new Color(0.09f, 0.07f, 0.12f);
        var rune = new Color(1.0f, 0.50f, 0.25f);
        var eyeWhite = new Color(0.95f, 0.90f, 0.80f);
        var iris = new Color(1.0f, 0.45f, 0.15f);
        var pupil = new Color(0.05f, 0.02f, 0.02f);

        void Plot(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c); }

        // Tapered pillar with a wide base
        for (int y = 3; y <= 30; y++)
        {
            int half = y < 26 ? 7 + (y - 3) / 8 : 11;
            for (int x = 16 - half; x <= 15 + half; x++)
            {
                bool edge = x == 16 - half || x == 15 + half || y == 3 || y == 30;
                Color c = edge ? outline : (x < 14 ? stoneLight : (x > 19 ? stoneDark : stone));
                Plot(x, y, c);
            }
        }

        // Pointed cap
        for (int y = 0; y <= 3; y++)
            for (int x = 16 - (y + 2); x <= 15 + (y + 2); x++)
                Plot(x, y, y == 0 ? outline : stoneLight);

        // Glowing runes down the sides
        for (int y = 20; y <= 27; y += 3) { Plot(11, y, rune); Plot(20, y, rune); }
        for (int x = 9; x <= 22; x += 2) Plot(x, 28, rune);

        // The great eye
        for (int y = 8; y <= 16; y++)
            for (int x = 10; x <= 21; x++)
            {
                float dx = (x - 15.5f) / 5.5f, dy = (y - 12.0f) / 4.0f;
                float d = dx * dx + dy * dy;
                if (d > 1.0f) continue;
                if (d > 0.78f) Plot(x, y, outline);
                else Plot(x, y, eyeWhite);
            }
        for (int y = 10; y <= 14; y++)
            for (int x = 13; x <= 18; x++)
                Plot(x, y, (x == 15 || x == 16) && y >= 11 && y <= 13 ? pupil : iris);

        return img;
    }

    // ══════════════════════════════════════════════
    //  BOSS: THE VEIL SOVEREIGN (winged dual-blade arch-phantom)
    // ══════════════════════════════════════════════
    private static Image BuildVeilSovereignSprite(int w, int h, bool withWings = true, bool withBlades = true, bool eclipse = false)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var outline = new Color(0.10f, 0.07f, 0.04f);
        var wingDark = new Color(0.32f, 0.26f, 0.42f, 0.95f);
        var wingLight = new Color(0.62f, 0.56f, 0.78f, 0.90f);
        var robe = eclipse ? new Color(0.36f, 0.27f, 0.44f) : new Color(0.90f, 0.88f, 0.94f);
        var robeShade = eclipse ? new Color(0.22f, 0.15f, 0.29f) : new Color(0.62f, 0.60f, 0.72f);
        var gold = new Color(1.0f, 0.80f, 0.28f);
        var goldDark = new Color(0.70f, 0.50f, 0.12f);
        var mask = new Color(0.96f, 0.94f, 0.86f);
        var eye = new Color(1.0f, 0.35f, 0.25f);
        var blade = new Color(0.80f, 0.95f, 1.0f);
        var bladeEdge = new Color(1.0f, 1.0f, 1.0f);

        void Plot(int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < w && y < h) img.SetPixel(x, y, c);
        }

        // Wings: layered feathered fans on both sides (the boss puppet flaps separate wings instead)
        for (int f = 0; withWings && f < 5; f++)
        {
            int len = 22 - f * 3;
            for (int i = 0; i < len; i++)
            {
                int y = 14 + f * 5 + i / 3;
                int xl = 25 - i;
                int xr = 38 + i;
                var c = (i + f) % 4 == 0 ? wingLight : wingDark;
                Plot(xl, y, c); Plot(xl, y + 1, c);
                Plot(xr, y, c); Plot(xr, y + 1, c);
            }
        }

        // Flowing robe (trapezoid widening downward)
        for (int y = 24; y <= 58; y++)
        {
            int half = 5 + (y - 24) / 3;
            for (int x = 32 - half; x <= 31 + half; x++)
            {
                bool edge = x == 32 - half || x == 31 + half || y == 58;
                Plot(x, y, edge ? outline : (x > 32 + half / 3 ? robeShade : robe));
            }
        }

        // Gold sash and hem trim
        for (int x = 25; x <= 38; x++) { Plot(x, 34, gold); Plot(x, 35, goldDark); }
        for (int x = 18; x <= 45; x++) if (x % 2 == 0) Plot(x, 57, gold);

        // Head: pale mask under a gold crown
        for (int y = 12; y <= 23; y++)
        {
            for (int x = 27; x <= 36; x++)
            {
                float dx = (x - 31.5f) / 5.0f, dy = (y - 17.5f) / 6.0f;
                float d = dx * dx + dy * dy;
                if (d <= 1.0f) Plot(x, y, d > 0.78f ? outline : mask);
            }
        }
        Plot(29, 17, eye); Plot(30, 17, eye); Plot(33, 17, eye); Plot(34, 17, eye);
        for (int x = 28; x <= 35; x++) Plot(x, 20, outline); // stern mouth slit

        // Crown spikes
        for (int x = 27; x <= 36; x++) Plot(x, 11, gold);
        int[] spikes = { 27, 30, 33, 36 };
        foreach (int sx in spikes)
        {
            Plot(sx, 10, gold); Plot(sx, 9, gold); Plot(sx, 8, goldDark);
        }

        if (!withBlades) return img;   // the rig has its own arms and blades

        // Twin blades held low and outward, below the wings so they read clearly
        var bladeShade = new Color(0.45f, 0.62f, 0.80f);
        for (int i = 0; i < 18; i++)
        {
            int ly = 40 + i, lx = 21 - i * 2 / 3;   // left blade: down-left
            int rx = 42 + i * 2 / 3;                 // right blade: down-right (mirrored)
            Plot(lx - 1, ly, outline); Plot(lx, ly, blade); Plot(lx + 1, ly, bladeEdge); Plot(lx + 2, ly, bladeShade);
            Plot(rx + 1, ly, outline); Plot(rx, ly, blade); Plot(rx - 1, ly, bladeEdge); Plot(rx - 2, ly, bladeShade);
        }
        // Blade tips
        Plot(9, 58, bladeEdge); Plot(54, 58, bladeEdge);
        // Gold cross-guards and grips at the hands
        for (int k = -3; k <= 3; k++) { Plot(21 + k, 39, gold); Plot(42 + k, 39, gold); }
        for (int y = 35; y <= 38; y++) { Plot(21, y, goldDark); Plot(42, y, goldDark); }

        return img;
    }

    // ══════════════════════════════════════════════
    //  1. PLAYER CHARACTER (Cloaked Veil Wanderer)
    // ══════════════════════════════════════════════
    private static Image BuildPlayerSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var darkOutline = new Color(0.1f, 0.08f, 0.16f);
        var cloakMain = new Color(0.28f, 0.22f, 0.42f);
        var cloakShadow = new Color(0.18f, 0.14f, 0.28f);
        var cloakHighlight = new Color(0.42f, 0.35f, 0.60f);
        var faceSkin = new Color(0.85f, 0.82f, 0.90f);
        var glowEye = new Color(0.35f, 0.95f, 1.0f);
        var glowEyeShine = new Color(0.85f, 1.0f, 1.0f);
        var beltColor = new Color(0.45f, 0.32f, 0.18f);

        // Body / Cloak oval (Y: 14 to 28, X: 8 to 23)
        for (int y = 14; y <= 28; y++)
        {
            for (int x = 8; x <= 23; x++)
            {
                float dx = (x - 15.5f) / 7.5f;
                float dy = (y - 21.0f) / 7.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (y >= 26) img.SetPixel(x, y, cloakShadow);
                    else if (x <= 11) img.SetPixel(x, y, cloakHighlight);
                    else img.SetPixel(x, y, cloakMain);
                }
            }
        }

        // Head / Cowl (Y: 4 to 17, X: 7 to 24)
        for (int y = 4; y <= 17; y++)
        {
            for (int x = 7; x <= 24; x++)
            {
                float dx = (x - 15.5f) / 8.0f;
                float dy = (y - 10.5f) / 6.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    // Hood exterior
                    img.SetPixel(x, y, cloakMain);
                    if (x <= 10 || y <= 6) img.SetPixel(x, y, cloakHighlight);
                    if (x >= 21) img.SetPixel(x, y, cloakShadow);
                }
            }
        }

        // Face aperture inside cowl (Y: 9 to 14, X: 11 to 20)
        for (int y = 9; y <= 14; y++)
        {
            for (int x = 11; x <= 20; x++)
            {
                img.SetPixel(x, y, faceSkin);
            }
        }

        // Glowing Cyan Eyes (Isaac crying style glow)
        img.SetPixel(13, 11, glowEye);
        img.SetPixel(14, 11, glowEyeShine);
        img.SetPixel(13, 12, glowEye);
        img.SetPixel(14, 12, glowEye);

        img.SetPixel(17, 11, glowEye);
        img.SetPixel(18, 11, glowEyeShine);
        img.SetPixel(17, 12, glowEye);
        img.SetPixel(18, 12, glowEye);

        // Teardrop streams down cheeks
        img.SetPixel(13, 13, glowEye);
        img.SetPixel(14, 14, glowEye);
        img.SetPixel(18, 13, glowEye);
        img.SetPixel(17, 14, glowEye);

        // Leather belt at waist
        for (int x = 10; x <= 21; x++)
        {
            img.SetPixel(x, 22, beltColor);
        }
        img.SetPixel(15, 22, new Color(0.9f, 0.8f, 0.3f)); // belt buckle

        AddDarkOutline(img, darkOutline);
        return img;
    }

    // ══════════════════════════════════════════════
    //  1B. MELEE CHARACTER (Bladesmith Knight)
    // ══════════════════════════════════════════════
    private static Image BuildKnightSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var darkOutline = new Color(0.10f, 0.10f, 0.14f);
        var armorMain = new Color(0.48f, 0.52f, 0.58f);
        var armorHighlight = new Color(0.72f, 0.76f, 0.84f);
        var armorShadow = new Color(0.26f, 0.28f, 0.34f);
        var visorEmber = new Color(1.0f, 0.35f, 0.20f);
        var visorShine = new Color(1.0f, 0.85f, 0.40f);
        var capeRed = new Color(0.72f, 0.15f, 0.22f);
        var goldTrim = new Color(0.92f, 0.78f, 0.25f);
        var bladeSteel = new Color(0.85f, 0.90f, 0.98f);

        // Crimson Cape / Tabard (Y: 15 to 28, X: 7 to 24)
        for (int y = 15; y <= 28; y++)
        {
            for (int x = 7; x <= 24; x++)
            {
                if (x <= 9 || x >= 22 || y >= 25)
                {
                    img.SetPixel(x, y, capeRed);
                }
            }
        }

        // Steel Cuirass (Breastplate) (Y: 15 to 26, X: 10 to 21)
        for (int y = 15; y <= 26; y++)
        {
            for (int x = 10; x <= 21; x++)
            {
                if (x <= 12) img.SetPixel(x, y, armorHighlight);
                else if (x >= 19) img.SetPixel(x, y, armorShadow);
                else img.SetPixel(x, y, armorMain);
            }
        }

        // Golden Trim Belt
        for (int x = 10; x <= 21; x++)
        {
            img.SetPixel(x, 23, goldTrim);
        }

        // Great Helmet (Y: 4 to 15, X: 8 to 23)
        for (int y = 4; y <= 15; y++)
        {
            for (int x = 8; x <= 23; x++)
            {
                float dx = (x - 15.5f) / 7.5f;
                float dy = (y - 9.5f) / 5.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (x <= 11) img.SetPixel(x, y, armorHighlight);
                    else if (x >= 20) img.SetPixel(x, y, armorShadow);
                    else img.SetPixel(x, y, armorMain);
                }
            }
        }

        // Helmet Visor Slit with burning ember glow (Y: 10 to 11, X: 11 to 20)
        for (int x = 11; x <= 20; x++)
        {
            img.SetPixel(x, 10, darkOutline);
            img.SetPixel(x, 11, visorEmber);
        }
        img.SetPixel(13, 11, visorShine);
        img.SetPixel(17, 11, visorShine);

        // Sword on back (diagonal blade)
        img.SetPixel(23, 5, goldTrim);  // Pommel
        img.SetPixel(22, 6, goldTrim);  // Crossguard
        img.SetPixel(24, 6, goldTrim);
        img.SetPixel(21, 7, bladeSteel);
        img.SetPixel(20, 8, bladeSteel);
        img.SetPixel(19, 9, bladeSteel);

        AddDarkOutline(img, darkOutline);
        return img;
    }

    // ══════════════════════════════════════════════
    //  2. FLY ENEMY
    // ══════════════════════════════════════════════
    private static Image BuildFlySprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.12f, 0.05f, 0.08f);
        var bodyRed = new Color(0.85f, 0.18f, 0.22f);
        var bodyDark = new Color(0.55f, 0.10f, 0.15f);
        var eyeColor = new Color(0.95f, 0.85f, 0.2f);
        var wingColor = new Color(0.85f, 0.95f, 1.0f, 0.75f);

        // Wings (spread out top-left and top-right)
        for (int x = 3; x <= 9; x++)
        {
            for (int y = 4; y <= 9; y++)
            {
                if (x + y >= 8 && x + y <= 15) img.SetPixel(x, y, wingColor);
            }
        }
        for (int x = 14; x <= 20; x++)
        {
            for (int y = 4; y <= 9; y++)
            {
                if (x - y >= 7 && x - y <= 14) img.SetPixel(x, y, wingColor);
            }
        }

        // Swollen Blood Body
        for (int y = 8; y <= 19; y++)
        {
            for (int x = 7; x <= 16; x++)
            {
                float dx = (x - 11.5f) / 4.5f;
                float dy = (y - 13.5f) / 5.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (dx > 0.2f || dy > 0.3f) img.SetPixel(x, y, bodyDark);
                    else img.SetPixel(x, y, bodyRed);
                }
            }
        }

        // Large compound fly eyes
        img.SetPixel(9, 10, eyeColor);
        img.SetPixel(10, 10, eyeColor);
        img.SetPixel(9, 11, eyeColor);

        img.SetPixel(13, 10, eyeColor);
        img.SetPixel(14, 10, eyeColor);
        img.SetPixel(14, 11, eyeColor);

        AddDarkOutline(img, dark);
        return img;
    }

    // ══════════════════════════════════════════════
    //  3. CHASER ENEMY (Ghoulish Shambler)
    // ══════════════════════════════════════════════
    private static Image BuildChaserSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.14f, 0.08f, 0.06f);
        var flesh = new Color(0.72f, 0.62f, 0.52f);
        var fleshShadow = new Color(0.48f, 0.38f, 0.30f);
        var hollow = new Color(0.10f, 0.05f, 0.05f);
        var teeth = new Color(0.9f, 0.88f, 0.75f);

        // Body
        for (int y = 14; y <= 27; y++)
        {
            for (int x = 10; x <= 21; x++)
            {
                float dx = (x - 15.5f) / 5.5f;
                float dy = (y - 20.5f) / 6.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, (x > 16) ? fleshShadow : flesh);
                }
            }
        }

        // Head (Isaac Gaper style)
        for (int y = 4; y <= 16; y++)
        {
            for (int x = 8; x <= 23; x++)
            {
                float dx = (x - 15.5f) / 7.5f;
                float dy = (y - 10.0f) / 6.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, (x > 16 || y > 13) ? fleshShadow : flesh);
                }
            }
        }

        // Hollow empty eye sockets
        for (int y = 7; y <= 10; y++)
        {
            img.SetPixel(11, y, hollow);
            img.SetPixel(12, y, hollow);
            img.SetPixel(18, y, hollow);
            img.SetPixel(19, y, hollow);
        }

        // Screaming gaping mouth
        for (int y = 12; y <= 15; y++)
        {
            for (int x = 13; x <= 17; x++)
            {
                img.SetPixel(x, y, hollow);
            }
        }
        img.SetPixel(14, 12, teeth);
        img.SetPixel(16, 12, teeth);

        AddDarkOutline(img, dark);
        return img;
    }

    // ══════════════════════════════════════════════
    //  4. SHOOTER ENEMY (Bloated Polyp Maw)
    // ══════════════════════════════════════════════
    private static Image BuildShooterSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.18f, 0.05f, 0.15f);
        var purpleSkin = new Color(0.68f, 0.28f, 0.65f);
        var shadowSkin = new Color(0.42f, 0.15f, 0.40f);
        var orifice = new Color(0.25f, 0.04f, 0.10f);
        var redVein = new Color(0.95f, 0.15f, 0.25f);

        // Bulbous head/maw
        for (int y = 6; y <= 26; y++)
        {
            for (int x = 6; x <= 25; x++)
            {
                float dx = (x - 15.5f) / 9.5f;
                float dy = (y - 16.0f) / 10.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, (dy > 0.2f || dx > 0.3f) ? shadowSkin : purpleSkin);
                }
            }
        }

        // Veins
        img.SetPixel(10, 10, redVein);
        img.SetPixel(11, 11, redVein);
        img.SetPixel(20, 11, redVein);
        img.SetPixel(21, 12, redVein);

        // Central Gaping Orifice that fires projectiles
        for (int y = 13; y <= 19; y++)
        {
            for (int x = 13; x <= 18; x++)
            {
                float dx = (x - 15.5f) / 2.8f;
                float dy = (y - 16.0f) / 3.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, orifice);
                }
            }
        }
        img.SetPixel(15, 15, redVein);
        img.SetPixel(16, 15, redVein);

        AddDarkOutline(img, dark);
        return img;
    }

    // ══════════════════════════════════════════════
    //  5. CRIMSON SLIME ENEMY (Gelatinous Blob)
    // ══════════════════════════════════════════════
    private static Image BuildSlimeSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.24f, 0.04f, 0.08f);
        var slimeRuby = new Color(0.92f, 0.18f, 0.28f);
        var slimeDark = new Color(0.65f, 0.10f, 0.18f);
        var slimeHighlight = new Color(1.0f, 0.50f, 0.60f);
        var shineWhite = new Color(1.0f, 0.90f, 0.95f);
        var nucleusGlow = new Color(1.0f, 0.70f, 0.20f);
        var eyeColor = new Color(1.0f, 1.0f, 1.0f);
        var pupilColor = new Color(0.12f, 0.02f, 0.04f);

        // Gelatinous dome (w=28, h=24)
        for (int y = 4; y <= 21; y++)
        {
            for (int x = 2; x <= 25; x++)
            {
                // Oval squished at bottom
                float dx = (x - 13.5f) / 10.5f;
                float dy = (y - 14.5f) / (y < 14 ? 9.5f : 6.5f);
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (y >= 18 || (x > 18 && y > 12)) img.SetPixel(x, y, slimeDark);
                    else if (x <= 8 && y <= 10) img.SetPixel(x, y, slimeHighlight);
                    else img.SetPixel(x, y, slimeRuby);
                }
            }
        }

        // Internal glowing core / nucleus
        for (int y = 13; y <= 16; y++)
        {
            for (int x = 12; x <= 16; x++)
            {
                float dx = (x - 14.0f) / 1.8f;
                float dy = (y - 14.5f) / 1.5f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, nucleusGlow);
                }
            }
        }

        // Specular glossy curves on upper-left
        img.SetPixel(6, 7, shineWhite);
        img.SetPixel(7, 7, shineWhite);
        img.SetPixel(8, 6, shineWhite);
        img.SetPixel(9, 6, shineWhite);
        img.SetPixel(10, 6, shineWhite);
        img.SetPixel(6, 8, slimeHighlight);

        // Cute/fierce Isaac-style eyes
        // Left eye
        for (int y = 10; y <= 13; y++)
        {
            img.SetPixel(8, y, eyeColor);
            img.SetPixel(9, y, eyeColor);
        }
        img.SetPixel(9, 12, pupilColor);
        img.SetPixel(8, 10, shineWhite);

        // Right eye
        for (int y = 10; y <= 13; y++)
        {
            img.SetPixel(16, y, eyeColor);
            img.SetPixel(17, y, eyeColor);
        }
        img.SetPixel(17, 12, pupilColor);
        img.SetPixel(16, 10, shineWhite);

        AddDarkOutline(img, dark);
        return img;
    }

    // ══════════════════════════════════════════════
    //  6. GOLIATH BOSS (lava golem, hand-drawn pixel art)
    // ══════════════════════════════════════════════

    /// <summary>
    /// The Veil Goliath: a 32x32 pixel-art lava golem drawn at 2x (one art pixel = 2x2, the world's
    /// texel grid) with 4 px of transparent padding so the boss outline shader has room.
    /// The left half is drawn and mirrored; a few overrides break the symmetry.
    /// </summary>
    private static Image BuildGoliathSprite(int w, int h) => RenderGoliath(GoliathGrid(), w, h);

    public enum GoliathPart { Body, FistLeft, FistRight }

    /// <summary>Art rows of the fist (6x6 art pixels at the bottom of each arm).</summary>
    public const int GoliathFistTop = 21, GoliathFistSize = 6;

    /// <summary>
    /// A rig part of the Goliath cut from the same 32x32 art. Body: the forearms (art columns 0-3,
    /// rows 14-20) and fists (columns 0-5, rows 21-26) are removed on both sides and the shoulder gets
    /// a bottom outline, so code-drawn arms can hang from it. Fists: the 6x6 art cell of each fist,
    /// drawn at 2x with 2 px of padding for the outline shader.
    /// </summary>
    private static Image BuildGoliathPart(GoliathPart part, bool worn = false)
    {
        var grid = GoliathGrid(worn);
        const int art = 32;
        if (part == GoliathPart.Body)
        {
            for (int y = 14; y <= 26; y++)
            {
                int cols = y >= GoliathFistTop ? GoliathFistSize : 4;
                for (int x = 0; x < cols; x++) { grid[x, y] = '.'; grid[art - 1 - x, y] = '.'; }
            }
            for (int x = 0; x < 4; x++) { grid[x, 14] = 'o'; grid[art - 1 - x, 14] = 'o'; }
            // This outline pixel is shared by the fist and the torso's lower corner: the torso keeps it
            grid[GoliathFistSize - 1, GoliathFistTop] = 'o';
            grid[art - GoliathFistSize, GoliathFistTop] = 'o';
            return RenderGoliath(grid, 64, 64);
        }
        const int px = 2, pad = 2;
        int size = GoliathFistSize * px + pad * 2;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        int x0 = part == GoliathPart.FistLeft ? 0 : art - GoliathFistSize;
        var palette = GoliathPalette();
        for (int y = 0; y < GoliathFistSize; y++)
            for (int x = 0; x < GoliathFistSize; x++)
                if (palette.TryGetValue(grid[x0 + x, GoliathFistTop + y], out var c))
                    img.FillRect(new Rect2I(pad + x * px, pad + y * px, px, px), c);
        return img;
    }

    private static System.Collections.Generic.Dictionary<char, Color> GoliathPalette() => new()
    {
        ['o'] = new(0.06f, 0.03f, 0.08f),   // outline
        ['d'] = new(0.17f, 0.12f, 0.19f),   // stone in shadow
        ['s'] = new(0.30f, 0.23f, 0.32f),   // stone
        ['h'] = new(0.46f, 0.37f, 0.47f),   // stone highlight
        ['k'] = new(0.12f, 0.08f, 0.13f),   // horn
        ['K'] = new(0.32f, 0.25f, 0.30f),   // horn highlight
        ['l'] = new(1.00f, 0.42f, 0.10f),   // lava crack
        ['y'] = new(1.00f, 0.88f, 0.48f),   // lava core
        ['e'] = new(1.00f, 0.72f, 0.24f),   // glowing eyes
    };

    /// <summary>Colours the code-drawn Goliath arms use (outline, shadow, stone, highlight).</summary>
    public static (Color Outline, Color Shadow, Color Stone, Color Highlight) GoliathArmColors(bool quenched)
    {
        var p = GoliathPalette();
        return quenched ? (QuenchedOf(p['o']), QuenchedOf(p['d']), QuenchedOf(p['s']), QuenchedOf(p['h'])) : (p['o'], p['d'], p['s'], p['h']);
    }

    private static Image RenderGoliath(char[,] grid, int w, int h)
    {
        var palette = GoliathPalette();
        const int art = 32, px = 2, pad = 4;
        int size = Mathf.Max(Mathf.Max(w, h), art * px + pad * 2);
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        int offset = (size - art * px) / 2;
        for (int y = 0; y < art; y++)
            for (int x = 0; x < art; x++)
                if (palette.TryGetValue(grid[x, y], out var color))
                    img.FillRect(new Rect2I(offset + x * px, offset + y * px, px, px), color);
        return img;
    }

    private static char[,] GoliathGrid(bool worn = false)
    {
        // Left half, 16 columns per row (col 15 is next to the centre line)
        string[] half =
        {
            "................",
            "....oo..........",
            "...okko.........",
            "...okKo.........",
            "...okKko........",
            "....okKko.oooooo",
            ".....okkKohhhhhh",
            "......okkoshhhhh",
            ".......oodssssss",
            "..ooooo.odsseess",
            ".ohhhhhhodsseess",
            "ohsssssssodsssss",
            "ohssssssssodlyly",
            "osssssssssooddld",
            "osssodssssssssss",
            "oshsodshhhssssss",
            "oshsodshssssssss",
            "oshsodssssssssss",
            "osssodssssssssss",
            "odssodssssssssss",
            "odssoddsssssssss",
            "ohhhhoodddssssss",
            "ohslsooddddsssss",
            "ossslo.oddddssss",
            "odsdso.oddddddss",
            "oddddo..odsssooo",
            ".oooo...odssso..",
            "........odssso..",
            "........odsdso..",
            ".......oddsssso.",
            ".......oddddddo.",
            "........oooooo..",
        };

        // Asymmetry: right horn snapped short, an extra crack on the right shoulder and fist
        var overrides = new (int x, int y, char c)[]
        {
            (27, 1, '.'), (26, 1, '.'), (27, 2, 'o'), (26, 2, 'o'), (28, 2, '.'),
            (25, 11, 'l'), (26, 12, 'l'), (27, 13, 'y'), (28, 22, 'l'), (29, 23, 'l'),
            // one jagged fracture down the chest, glowing hottest in the middle
            (16, 14, 'l'), (15, 15, 'l'), (15, 16, 'l'), (16, 17, 'y'), (17, 17, 'l'), (16, 18, 'y'),
            (18, 18, 'l'), (19, 19, 'l'), (15, 19, 'l'), (14, 20, 'l'), (16, 20, 'l'), (13, 21, 'l'),
        };

        const int art = 32;
        var grid = new char[art, art];
        for (int y = 0; y < art; y++)
        {
            string row = y < half.Length ? half[y].PadRight(16, '.') : new string('.', 16);
            for (int x = 0; x < 16; x++)
            {
                grid[x, y] = row[x];
                grid[art - 1 - x, y] = row[x];
            }
        }
        foreach (var (x, y, c) in overrides) grid[x, y] = c;
        if (worn)
        {
            // The plate on its left shoulder (right in the picture) is gone: raw, glowing stone below it
            string[] stump = { ".......", ".......", "oo.....", "sdoo...", "dldloo." };
            for (int y = 0; y < stump.Length; y++)
                for (int x = 0; x < 7; x++) grid[25 + x, 9 + y] = stump[y][x];
            foreach (var (x, y, c) in new[] { (24, 9, 'o'), (24, 10, 'o'), (26, 13, 'y'), (28, 13, 'l'), (24, 12, 'l'), (23, 13, 'l'), (22, 14, 'y'), (21, 15, 'l') }) grid[x, y] = c;
        }
        return grid;
    }

    // ══════════════════════════════════════════════
    //  6. DUNGEON TILES & ENVIRONMENT MODELS
    // ══════════════════════════════════════════════
    private static Image BuildFloorTexture(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var baseDark = new Color(0.14f, 0.12f, 0.17f);
        var tileColor = new Color(0.18f, 0.16f, 0.22f);
        var mortar = new Color(0.09f, 0.07f, 0.11f);
        var highlight = new Color(0.24f, 0.21f, 0.29f);

        img.Fill(tileColor);

        // Grid of 4 large stone pavers
        int midX = w / 2;
        int midY = h / 2;

        for (int x = 0; x < w; x++)
        {
            img.SetPixel(x, 0, mortar);
            img.SetPixel(x, midY, mortar);
            img.SetPixel(x, h - 1, mortar);
        }
        for (int y = 0; y < h; y++)
        {
            img.SetPixel(0, y, mortar);
            img.SetPixel(midX, y, mortar);
            img.SetPixel(w - 1, y, mortar);
        }

        // Stone bevels
        for (int x = 1; x < midX; x++)
        {
            img.SetPixel(x, 1, highlight);
            img.SetPixel(x + midX, 1, highlight);
            img.SetPixel(x, midY + 1, highlight);
            img.SetPixel(x + midX, midY + 1, highlight);
        }

        // Subtle stone weathering dots
        img.SetPixel(12, 14, highlight);
        img.SetPixel(13, 14, baseDark);
        img.SetPixel(45, 38, highlight);
        img.SetPixel(22, 50, baseDark);

        return img;
    }

    private static Image BuildWallTexture(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var mortar = new Color(0.10f, 0.08f, 0.13f);
        var brickLight = new Color(0.38f, 0.32f, 0.44f);
        var brickMid = new Color(0.28f, 0.23f, 0.33f);
        var brickDark = new Color(0.18f, 0.14f, 0.22f);

        img.Fill(brickMid);

        // Masonry rows (4 horizontal courses of bricks)
        int courseH = h / 4;
        for (int row = 0; row < 4; row++)
        {
            int yStart = row * courseH;
            for (int x = 0; x < w; x++)
            {
                img.SetPixel(x, yStart, mortar);
                if (yStart + 1 < h) img.SetPixel(x, yStart + 1, brickLight);
                if (yStart + courseH - 1 < h) img.SetPixel(x, yStart + courseH - 1, brickDark);
            }

            // Staggered vertical joints
            int offset = (row % 2 == 0) ? 0 : w / 4;
            for (int x = offset; x < w; x += w / 2)
            {
                for (int y = yStart; y < yStart + courseH; y++)
                {
                    img.SetPixel(x, y, mortar);
                }
            }
        }

        return img;
    }

    private static Image BuildRockTexture(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.12f, 0.10f, 0.15f);
        var stoneLight = new Color(0.52f, 0.48f, 0.58f);
        var stoneMid = new Color(0.38f, 0.34f, 0.44f);
        var stoneDark = new Color(0.24f, 0.20f, 0.28f);

        // Boulder geometry
        for (int y = 4; y <= 28; y++)
        {
            for (int x = 4; x <= 27; x++)
            {
                float dx = (x - 15.5f) / 11.5f;
                float dy = (y - 16.0f) / 12.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (y < 12 && x < 14) img.SetPixel(x, y, stoneLight);
                    else if (y > 20 || x > 20) img.SetPixel(x, y, stoneDark);
                    else img.SetPixel(x, y, stoneMid);
                }
            }
        }

        // Jagged crack in rock
        img.SetPixel(14, 10, dark);
        img.SetPixel(15, 11, dark);
        img.SetPixel(15, 12, dark);
        img.SetPixel(16, 13, dark);
        img.SetPixel(16, 14, dark);

        AddDarkOutline(img, dark);
        return img;
    }

    private static Image BuildPotTexture(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.16f, 0.08f, 0.05f);
        var potClay = new Color(0.72f, 0.45f, 0.25f);
        var potShadow = new Color(0.45f, 0.25f, 0.12f);
        var potHighlight = new Color(0.88f, 0.60f, 0.35f);
        var runeColor = new Color(0.95f, 0.85f, 0.45f);

        // Pot neck and rim
        for (int x = 11; x <= 20; x++)
        {
            img.SetPixel(x, 6, potHighlight);
            img.SetPixel(x, 7, potClay);
        }

        // Pot belly
        for (int y = 8; y <= 26; y++)
        {
            for (int x = 7; x <= 24; x++)
            {
                float dx = (x - 15.5f) / 8.5f;
                float dy = (y - 17.0f) / 9.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (x <= 11) img.SetPixel(x, y, potHighlight);
                    else if (x >= 20) img.SetPixel(x, y, potShadow);
                    else img.SetPixel(x, y, potClay);
                }
            }
        }

        // Runic band
        for (int x = 11; x <= 20; x += 2)
        {
            img.SetPixel(x, 16, runeColor);
        }

        AddDarkOutline(img, dark);
        return img;
    }


    private static Image BuildBombTexture(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var dark = new Color(0.08f, 0.08f, 0.12f);
        var iron = new Color(0.25f, 0.28f, 0.34f);
        var ironShine = new Color(0.60f, 0.65f, 0.72f);
        var fuse = new Color(0.85f, 0.75f, 0.40f);
        var spark = new Color(1.0f, 0.4f, 0.1f);

        // Spherical iron bomb body
        for (int y = 7; y <= 21; y++)
        {
            for (int x = 4; x <= 19; x++)
            {
                float dx = (x - 11.5f) / 7.5f;
                float dy = (y - 14.0f) / 7.0f;
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (x <= 9 && y <= 11) img.SetPixel(x, y, ironShine);
                    else img.SetPixel(x, y, iron);
                }
            }
        }

        // Fuse & Spark
        img.SetPixel(12, 5, fuse);
        img.SetPixel(13, 4, fuse);
        img.SetPixel(14, 3, fuse);
        img.SetPixel(15, 2, spark);
        img.SetPixel(16, 2, new Color(1.0f, 0.9f, 0.2f));

        AddDarkOutline(img, dark);
        return img;
    }

    // ══════════════════════════════════════════════
    //  7. THEMED FLOORS & WALLS (Spaceship, Desert, Dessert)
    // ══════════════════════════════════════════════

    private static Image BuildSpaceshipFloor(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var baseDark = new Color(0.10f, 0.11f, 0.15f);
        var plateColor = new Color(0.15f, 0.17f, 0.22f);
        var seamColor = new Color(0.06f, 0.07f, 0.10f);
        var neonCyan = new Color(0.20f, 0.85f, 0.95f);
        var neonDim = new Color(0.08f, 0.40f, 0.50f);
        var boltColor = new Color(0.35f, 0.42f, 0.50f);

        img.Fill(plateColor);

        // Grid panels
        for (int x = 0; x < w; x++)
        {
            img.SetPixel(x, 0, seamColor);
            img.SetPixel(x, h / 2, seamColor);
            img.SetPixel(x, h - 1, seamColor);
        }
        for (int y = 0; y < h; y++)
        {
            img.SetPixel(0, y, seamColor);
            img.SetPixel(w / 2, y, seamColor);
            img.SetPixel(w - 1, y, seamColor);
        }

        // Neon cyan energy conduits along panel edges
        for (int x = 6; x < w - 6; x++)
        {
            if (x == w / 2) continue;
            img.SetPixel(x, h / 2 - 2, neonDim);
            if (x % 4 == 0) img.SetPixel(x, h / 2 - 2, neonCyan);
        }

        // Bolts in corners of 4 sub-plates
        int[] pts = { 3, w / 2 - 4, w / 2 + 3, w - 4 };
        foreach (int px in pts)
        {
            foreach (int py in pts)
            {
                img.SetPixel(px, py, boltColor);
            }
        }

        return img;
    }

    private static Image BuildSpaceshipWall(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var darkHull = new Color(0.08f, 0.09f, 0.12f);
        var plateLight = new Color(0.28f, 0.32f, 0.40f);
        var plateMid = new Color(0.18f, 0.21f, 0.28f);
        var conduitGlow = new Color(0.25f, 0.90f, 1.0f);

        img.Fill(plateMid);

        // Horizontal steel support beams
        for (int x = 0; x < w; x++)
        {
            img.SetPixel(x, 0, darkHull);
            img.SetPixel(x, 1, plateLight);
            img.SetPixel(x, h / 2, darkHull);
            img.SetPixel(x, h / 2 + 1, plateLight);
            img.SetPixel(x, h - 1, darkHull);

            // Glowing cyan conduit stripe along center of lower beam
            if (x % 3 != 0)
                img.SetPixel(x, h / 2 + 6, conduitGlow);
        }

        // Vertical bulkhead ribs
        for (int y = 0; y < h; y++)
        {
            img.SetPixel(0, y, darkHull);
            img.SetPixel(1, y, plateLight);
            img.SetPixel(w / 2, y, darkHull);
            img.SetPixel(w / 2 + 1, y, plateLight);
            img.SetPixel(w - 1, y, darkHull);
        }

        return img;
    }

    private static Image BuildDesertFloor(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var sandBase = new Color(0.68f, 0.52f, 0.34f);
        var sandLight = new Color(0.78f, 0.64f, 0.44f);
        var sandDark = new Color(0.50f, 0.36f, 0.22f);
        var mortar = new Color(0.38f, 0.26f, 0.16f);

        img.Fill(sandBase);

        // Flagstone stone joints
        int midX = w / 2;
        int midY = h / 2;
        for (int x = 0; x < w; x++)
        {
            img.SetPixel(x, 0, mortar);
            img.SetPixel(x, midY, mortar);
            img.SetPixel(x, h - 1, mortar);
        }
        for (int y = 0; y < h; y++)
        {
            img.SetPixel(0, y, mortar);
            img.SetPixel(midX, y, mortar);
            img.SetPixel(w - 1, y, mortar);
        }

        // Sandstone sun-bleached bevels
        for (int x = 1; x < midX; x++)
        {
            img.SetPixel(x, 1, sandLight);
            img.SetPixel(x + midX, 1, sandLight);
            img.SetPixel(x, midY + 1, sandLight);
            img.SetPixel(x + midX, midY + 1, sandLight);
        }

        // Windblown sand dunes texture
        img.SetPixel(10, 12, sandDark);
        img.SetPixel(11, 12, sandLight);
        img.SetPixel(42, 35, sandLight);
        img.SetPixel(43, 36, sandDark);

        return img;
    }

    private static Image BuildDesertWall(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var mortar = new Color(0.32f, 0.20f, 0.12f);
        var sandstoneLight = new Color(0.82f, 0.65f, 0.42f);
        var sandstoneMid = new Color(0.64f, 0.48f, 0.30f);
        var sandstoneDark = new Color(0.48f, 0.32f, 0.18f);
        var hieroglyphColor = new Color(0.35f, 0.22f, 0.12f);

        img.Fill(sandstoneMid);

        int courseH = h / 4;
        for (int row = 0; row < 4; row++)
        {
            int yStart = row * courseH;
            for (int x = 0; x < w; x++)
            {
                img.SetPixel(x, yStart, mortar);
                if (yStart + 1 < h) img.SetPixel(x, yStart + 1, sandstoneLight);
                if (yStart + courseH - 1 < h) img.SetPixel(x, yStart + courseH - 1, sandstoneDark);
            }

            int offset = (row % 2 == 0) ? 0 : w / 4;
            for (int x = offset; x < w; x += w / 2)
            {
                for (int y = yStart; y < yStart + courseH; y++)
                {
                    img.SetPixel(x, y, mortar);
                }
            }
        }

        // Subtle carved hieroglyphic marks on center brick
        img.SetPixel(28, 20, hieroglyphColor);
        img.SetPixel(29, 21, hieroglyphColor);
        img.SetPixel(28, 22, hieroglyphColor);
        img.SetPixel(34, 20, hieroglyphColor);
        img.SetPixel(34, 21, hieroglyphColor);
        img.SetPixel(35, 20, hieroglyphColor);

        return img;
    }

    private static Image BuildDessertFloor(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var waferBase = new Color(0.88f, 0.72f, 0.52f);
        var waferLight = new Color(0.96f, 0.84f, 0.65f);
        var frostingPink = new Color(0.95f, 0.48f, 0.65f);
        var sprinkleBlue = new Color(0.35f, 0.85f, 0.95f);
        var sprinkleYellow = new Color(1.0f, 0.90f, 0.25f);
        var sprinkleWhite = new Color(1.0f, 1.0f, 1.0f);

        img.Fill(waferBase);

        // Waffle grid lines
        for (int x = 0; x < w; x += 16)
        {
            for (int y = 0; y < h; y++)
            {
                img.SetPixel(x, y, frostingPink);
            }
        }
        for (int y = 0; y < h; y += 16)
        {
            for (int x = 0; x < w; x++)
            {
                img.SetPixel(x, y, frostingPink);
            }
        }

        // Wafer cell highlights
        for (int x = 0; x < w; x += 16)
        {
            for (int y = 0; y < h; y += 16)
            {
                if (x + 1 < w && y + 1 < h) img.SetPixel(x + 1, y + 1, waferLight);
            }
        }

        // Rainbow sugar sprinkle dots
        img.SetPixel(8, 8, sprinkleBlue);
        img.SetPixel(9, 8, sprinkleBlue);
        img.SetPixel(24, 24, sprinkleYellow);
        img.SetPixel(40, 10, sprinkleWhite);
        img.SetPixel(54, 42, sprinkleBlue);

        return img;
    }

    private static Image BuildDessertWall(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var chocoDark = new Color(0.24f, 0.12f, 0.08f);
        var chocoMid = new Color(0.42f, 0.24f, 0.16f);
        var chocoLight = new Color(0.58f, 0.35f, 0.24f);
        var glazeWhite = new Color(0.98f, 0.94f, 0.90f);

        img.Fill(chocoMid);

        // Chocolate bar segments (4x2 rectangles)
        int blockW = w / 2;
        int blockH = h / 2;

        for (int bx = 0; bx < 2; bx++)
        {
            for (int by = 0; by < 2; by++)
            {
                int startX = bx * blockW;
                int startY = by * blockH;

                for (int x = startX; x < startX + blockW; x++)
                {
                    img.SetPixel(x, startY, chocoLight);
                    img.SetPixel(x, startY + blockH - 1, chocoDark);
                }
                for (int y = startY; y < startY + blockH; y++)
                {
                    img.SetPixel(startX, y, chocoLight);
                    img.SetPixel(startX + blockW - 1, y, chocoDark);
                }
            }
        }

        // Sugar glaze drippings on top row
        for (int x = 6; x < 26; x++) img.SetPixel(x, 2, glazeWhite);
        img.SetPixel(12, 3, glazeWhite);
        img.SetPixel(12, 4, glazeWhite);
        img.SetPixel(20, 3, glazeWhite);

        return img;
    }

    // ══════════════════════════════════════════════
    //  8. DECORATIVE DECALS (Occult Runes, Tech Cores, Splatters)
    // ══════════════════════════════════════════════

    private static Image BuildRuneDecal(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var glow = new Color(0.85f, 0.25f, 0.75f, 0.75f);
        var centerGlow = new Color(1.0f, 0.50f, 0.90f, 0.90f);

        float cx = w / 2.0f;
        float cy = h / 2.0f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dist = new Vector2(x - cx, y - cy).Length();
                if (Mathf.Abs(dist - 24.0f) < 1.4f || Mathf.Abs(dist - 16.0f) < 1.0f)
                {
                    img.SetPixel(x, y, glow);
                }
                else if (dist < 4.0f)
                {
                    img.SetPixel(x, y, centerGlow);
                }
            }
        }

        // 4 Cardinal rune hashes
        for (int i = 18; i <= 28; i++)
        {
            img.SetPixel((int)cx, (int)(cy - i), glow);
            img.SetPixel((int)cx, (int)(cy + i), glow);
            img.SetPixel((int)(cx - i), (int)cy, glow);
            img.SetPixel((int)(cx + i), (int)cy, glow);
        }

        return img;
    }

    private static Image BuildTechDecal(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var cyan = new Color(0.20f, 0.85f, 1.0f, 0.80f);
        var darkCyan = new Color(0.08f, 0.40f, 0.55f, 0.70f);

        float cx = w / 2.0f;
        float cy = h / 2.0f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dist = new Vector2(x - cx, y - cy).Length();
                if (Mathf.Abs(dist - 22.0f) < 1.5f)
                {
                    img.SetPixel(x, y, (x % 3 == 0) ? cyan : darkCyan);
                }
                else if (Mathf.Abs(dist - 8.0f) < 1.2f)
                {
                    img.SetPixel(x, y, cyan);
                }
            }
        }

        return img;
    }

    private static Image BuildSandDecal(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var sand = new Color(0.85f, 0.72f, 0.48f, 0.65f);
        var sandDark = new Color(0.65f, 0.48f, 0.28f, 0.50f);

        for (int y = 4; y < h - 4; y++)
        {
            for (int x = 4; x < w - 4; x++)
            {
                float dx = (x - w / 2.0f) / (w * 0.4f);
                float dy = (y - h / 2.0f) / (h * 0.3f);
                if (dx * dx + dy * dy <= 1.0f)
                {
                    if (y % 6 == 0) img.SetPixel(x, y, sandDark);
                    else if ((x + y) % 3 == 0) img.SetPixel(x, y, sand);
                }
            }
        }
        return img;
    }

    private static Image BuildCandyDecal(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var pink = new Color(0.98f, 0.45f, 0.65f, 0.90f);
        var cyan = new Color(0.35f, 0.85f, 0.95f, 0.90f);
        var gold = new Color(1.0f, 0.88f, 0.25f, 0.90f);

        int[,] pts = { { 10, 12 }, { 18, 24 }, { 34, 15 }, { 28, 36 }, { 14, 38 }, { 38, 28 } };
        Color[] cols = { pink, cyan, gold, pink, cyan, gold };

        for (int i = 0; i < 6; i++)
        {
            int px = pts[i, 0];
            int py = pts[i, 1];
            Color c = cols[i];
            img.SetPixel(px, py, c);
            img.SetPixel(px + 1, py, c);
            img.SetPixel(px, py + 1, c);
        }
        return img;
    }

    private static Image BuildBloodDecal(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);
        var bloodDark = new Color(0.48f, 0.06f, 0.12f, 0.70f);
        var bloodRed = new Color(0.75f, 0.12f, 0.20f, 0.85f);

        for (int y = 4; y < h - 4; y++)
        {
            for (int x = 4; x < w - 4; x++)
            {
                float dx = (x - w / 2.0f) / (w * 0.35f);
                float dy = (y - h / 2.0f) / (h * 0.35f);
                if (dx * dx + dy * dy <= 1.0f)
                {
                    img.SetPixel(x, y, ((x + y) % 4 == 0) ? bloodRed : bloodDark);
                }
            }
        }
        // Little splatter droplets
        img.SetPixel(5, 6, bloodRed);
        img.SetPixel(26, 8, bloodRed);
        img.SetPixel(24, 25, bloodDark);
        img.SetPixel(7, 24, bloodDark);

        return img;
    }

    // ══════════════════════════════════════════════
    //  21. THE VEIL BROKER (Occult Shop Merchant)
    // ══════════════════════════════════════════════
    private static Image BuildBrokerSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var darkRobes = new Color(0.12f, 0.09f, 0.18f);
        var robeMid = new Color(0.22f, 0.16f, 0.32f);
        var robeHighlight = new Color(0.34f, 0.26f, 0.48f);
        var hoodShadow = new Color(0.06f, 0.04f, 0.09f);
        var goldTrim = new Color(0.85f, 0.70f, 0.25f);
        var eyeGlow = new Color(1.0f, 0.88f, 0.35f);
        var eyeShine = new Color(1.0f, 0.98f, 0.75f);
        var talismanColor = new Color(0.65f, 0.50f, 0.30f);

        // Lower body / seated robes (Y: 22 to 44)
        for (int y = 22; y <= 44; y++)
        {
            float progress = (y - 22.0f) / 22.0f;
            int halfWidth = (int)Mathf.Lerp(10.0f, 17.0f, progress);
            int startX = (w / 2) - halfWidth;
            int endX = (w / 2) + halfWidth;

            for (int x = startX; x <= endX; x++)
            {
                // Robe drape shading
                float distFromCenter = Mathf.Abs(x - (w / 2.0f));
                Color col = (distFromCenter < 5.0f && y % 3 == 0) ? robeHighlight : ((distFromCenter > halfWidth - 3) ? darkRobes : robeMid);
                img.SetPixel(x, y, col);
            }
        }

        // Gold trim on bottom robe hem
        for (int x = (w / 2) - 16; x <= (w / 2) + 16; x++)
        {
            if (x >= 0 && x < w) img.SetPixel(x, 43, goldTrim);
        }

        // Hood / Shoulders (Y: 6 to 24)
        for (int y = 6; y <= 24; y++)
        {
            float radius = (y < 14) ? Mathf.Sqrt(Mathf.Max(0, 49 - (y - 13) * (y - 13))) + 4 : 11.5f;
            int startX = (int)((w / 2.0f) - radius);
            int endX = (int)((w / 2.0f) + radius);

            for (int x = startX; x <= endX; x++)
            {
                float dx = (x - (w / 2.0f)) / radius;
                Color col = (dx < -0.5f || dx > 0.6f) ? darkRobes : robeMid;
                if (y < 10) col = robeHighlight;
                img.SetPixel(x, y, col);
            }
        }

        // Hood face void opening (deep black shadow)
        for (int y = 11; y <= 21; y++)
        {
            int halfVoid = (y < 16) ? (y - 10) + 3 : (21 - y) + 3;
            for (int x = (w / 2) - halfVoid; x <= (w / 2) + halfVoid; x++)
            {
                img.SetPixel(x, y, hoodShadow);
            }
        }

        // Gold embroidery rim along hood
        for (int y = 9; y <= 22; y++)
        {
            int halfVoid = (y < 16) ? (y - 10) + 4 : (21 - y) + 4;
            int leftRim = (w / 2) - halfVoid;
            int rightRim = (w / 2) + halfVoid;
            if (leftRim >= 0 && leftRim < w) img.SetPixel(leftRim, y, goldTrim);
            if (rightRim >= 0 && rightRim < w) img.SetPixel(rightRim, y, goldTrim);
        }

        // Glowing slitted golden eyes
        int eyeY = 15;
        img.SetPixel((w / 2) - 4, eyeY, eyeGlow);
        img.SetPixel((w / 2) - 3, eyeY, eyeShine);
        img.SetPixel((w / 2) + 3, eyeY, eyeShine);
        img.SetPixel((w / 2) + 4, eyeY, eyeGlow);

        // Occult Talisman / Skull Bead in lap
        for (int ty = 30; ty <= 34; ty++)
        {
            for (int tx = (w / 2) - 3; tx <= (w / 2) + 3; tx++)
            {
                img.SetPixel(tx, ty, talismanColor);
            }
        }
        img.SetPixel((w / 2), 32, goldTrim);

        AddDarkOutline(img, new Color(0.06f, 0.04f, 0.08f));
        return img;
    }

    // ══════════════════════════════════════════════
    //  22. INCENSE BRAZIER (Occult Shop Decor)
    // ══════════════════════════════════════════════
    private static Image BuildBrazierSprite(int w, int h)
    {
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        img.Fill(Colors.Transparent);

        var ironDark = new Color(0.12f, 0.10f, 0.15f);
        var ironMid = new Color(0.24f, 0.20f, 0.28f);
        var ironLight = new Color(0.38f, 0.32f, 0.44f);
        var emberCore = new Color(1.0f, 0.92f, 0.65f);
        var emberViolet = new Color(0.72f, 0.25f, 0.95f);
        var emberMagenta = new Color(0.95f, 0.22f, 0.50f);

        // Tripod legs (Y: 12 to 18)
        for (int y = 12; y <= 18; y++)
        {
            float prog = (y - 12.0f) / 6.0f;
            int spread = (int)(prog * 5.0f);
            img.SetPixel((w / 2) - spread, y, ironDark);
            img.SetPixel((w / 2), y, ironMid);
            img.SetPixel((w / 2) + spread, y, ironDark);
        }

        // Metal Bowl (Y: 6 to 12)
        for (int y = 6; y <= 12; y++)
        {
            float radius = (y < 9) ? 6.5f : Mathf.Max(2.0f, 6.5f - (y - 8.5f));
            for (int x = (int)((w / 2.0f) - radius); x <= (int)((w / 2.0f) + radius); x++)
            {
                Color col = (y == 6) ? ironLight : ((x == (int)((w / 2.0f) - radius) || x == (int)((w / 2.0f) + radius)) ? ironDark : ironMid);
                img.SetPixel(x, y, col);
            }
        }

        // Embers inside bowl (Y: 4 to 6)
        for (int x = (w / 2) - 4; x <= (w / 2) + 4; x++)
        {
            img.SetPixel(x, 5, emberViolet);
            if (Mathf.Abs(x - (w / 2)) <= 2)
            {
                img.SetPixel(x, 4, emberCore);
                img.SetPixel(x, 5, emberMagenta);
            }
        }

        AddDarkOutline(img, new Color(0.06f, 0.05f, 0.08f));
        return img;
    }

    private static void AddDarkOutline(Image img, Color outlineColor)
    {
        int w = img.GetWidth();
        int h = img.GetHeight();
        var copy = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        copy.CopyFrom(img);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (copy.GetPixel(x, y).A > 0.01f) continue;

                // Check 4 cardinal neighbors
                bool hasSolidNeighbor =
                    (x > 0 && copy.GetPixel(x - 1, y).A > 0.5f) ||
                    (x < w - 1 && copy.GetPixel(x + 1, y).A > 0.5f) ||
                    (y > 0 && copy.GetPixel(x, y - 1).A > 0.5f) ||
                    (y < h - 1 && copy.GetPixel(x, y + 1).A > 0.5f);

                if (hasSolidNeighbor)
                {
                    img.SetPixel(x, y, outlineColor);
                }
            }
        }
    }
}
