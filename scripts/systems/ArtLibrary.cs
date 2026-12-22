using Godot;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Veilbound.Systems;

/// <summary>
/// Loads optional pixel-art assets described in res://assets/art_manifest.json.
///
/// Every lookup is allowed to fail: if a pack is not installed (it lives in the git-ignored
/// assets/licensed/ folder, or simply hasn't been downloaded), callers get null and keep using
/// the procedural art from AssetGenerator. A fresh public clone therefore always runs.
///
/// For tests and tooling the manifest path can be overridden with the VEILBOUND_ART_MANIFEST
/// environment variable (same pattern as VEILBOUND_API_URL).
/// </summary>
public static class ArtLibrary
{
    public const string DefaultManifestPath = "res://assets/art_manifest.json";

    // ── Manifest model ──
    public class AnimationDef
    {
        public string Sheet { get; set; }        // optional: overrides the actor's sheet
        public int Row { get; set; }
        public int Column { get; set; }          // first frame column (default 0)
        public int Count { get; set; } = 1;
        public int[] Frames { get; set; }        // optional: the columns to play, in this order (Column and Count are then ignored)
        public float[] Hold { get; set; }        // optional: how long each of them stays, in frames of Fps
        public float Fps { get; set; } = 8.0f;
        public bool Loop { get; set; } = true;
        public bool PingPong { get; set; }       // loop back and forth (breathing idles)
        public int[] Frame { get; set; }         // optional: overrides the actor's frame size
        public float? OffsetX { get; set; }      // optional: overrides the actor's offset x (art pixels), for packs that draw the body at a different place in each sheet
        public float? OffsetY { get; set; }      // optional: overrides the actor's offset y (leaps are drawn in the air)
        // optional: one sheet holding every direction, e.g. { "down": 0, "left": 1, "right": 2, "up": 3 };
        // creates "<name>_<direction>" animations from those rows (Row is then ignored)
        public Dictionary<string, int> Directions { get; set; }
    }

    public class ActorDef
    {
        public string Sheet { get; set; }
        public int[] Frame { get; set; } = { 32, 32 };
        public float Scale { get; set; } = 2.0f;
        public float[] Offset { get; set; } = { 0, 0 };
        public int Trim { get; set; }            // optional: art pixels cut from the left and right of every frame, for packs whose art runs into the next frame
        public float HitboxRadius { get; set; }  // optional: circle hitbox (world units) matching this art; 0 = keep the scene's
        public Dictionary<string, AnimationDef> Animations { get; set; } = new();
    }

    public class TextureDef
    {
        public string Path { get; set; }
        public float Scale { get; set; } = 2.0f;
        public int[] Region { get; set; }        // optional [x, y, w, h] inside a tileset atlas
        public float[] Tint { get; set; }        // optional [r, g, b] multiplier (e.g. to darken a pale floor)
    }

    /// <summary>Tint for a texture id ([r, g, b] in the manifest), white when none is set.</summary>
    public static Color GetTint(string id) =>
        Data.Textures.TryGetValue(id, out var def) && def?.Tint is { Length: >= 3 } t
            ? new Color(t[0], t[1], t[2])
            : Colors.White;

    /// <summary>All texture ids starting with a prefix, sorted (e.g. "decal_dungeon_").</summary>
    public static List<string> GetTextureIds(string prefix)
    {
        var ids = new List<string>();
        foreach (var key in Data.Textures.Keys)
            if (key.StartsWith(prefix, System.StringComparison.Ordinal)) ids.Add(key);
        ids.Sort(System.StringComparer.Ordinal);
        return ids;
    }

    /// <summary>
    /// Wall pieces from a tileset, per room side. Each side lists tile coordinates [column, row]
    /// across the wall's thickness: rows from top to bottom for "top"/"bottom" walls, columns from
    /// left to right for "left"/"right" walls. Each piece repeats along the wall's length.
    /// </summary>
    public class WallDef
    {
        public string Path { get; set; }
        public int Tile { get; set; } = 16;
        public float Scale { get; set; } = 2.0f;
        public int[][] Top { get; set; }
        public int[][] Bottom { get; set; }
        public int[][] Left { get; set; }
        public int[][] Right { get; set; }
        /// <summary>Optional: reuse another theme's pieces ("base": "dungeon") and only change the tint.</summary>
        public string Base { get; set; }
        /// <summary>Optional [r, g, b] multiplier for the whole wall.</summary>
        public float[] Tint { get; set; }

        public Color TintColor => Tint is { Length: >= 3 } t ? new Color(t[0], t[1], t[2]) : Colors.White;

        public int[][] ForSide(string side) => side switch
        {
            "top" => Top,
            "bottom" => Bottom,
            "left" => Left,
            "right" => Right,
            _ => null
        };
    }

    public class Manifest
    {
        public int Version { get; set; } = 1;
        public Dictionary<string, ActorDef> Actors { get; set; } = new();
        public Dictionary<string, TextureDef> Textures { get; set; } = new();
        public Dictionary<string, WallDef> Walls { get; set; } = new();
    }

    /// <summary>Wall piece definition and its tileset for a theme, or null when not installed.</summary>
    public static WallDef GetWalls(string themeId, out Texture2D tileset)
    {
        tileset = null;
        if (themeId == null || !Data.Walls.TryGetValue(themeId, out var def) || def == null) return null;

        // "base": take the pieces of another theme, keep this theme's tint
        if (!string.IsNullOrEmpty(def.Base) && Data.Walls.TryGetValue(def.Base, out var baseDef) && baseDef != null)
        {
            def = new WallDef
            {
                Path = baseDef.Path, Tile = baseDef.Tile, Scale = baseDef.Scale,
                Top = baseDef.Top, Bottom = baseDef.Bottom, Left = baseDef.Left, Right = baseDef.Right,
                Tint = def.Tint ?? baseDef.Tint
            };
        }
        tileset = LoadTextureFile(def.Path);
        return tileset == null ? null : def;
    }

    private static Manifest _manifest;
    private static readonly Dictionary<string, Texture2D> _textureCache = new();
    private static readonly Dictionary<string, SpriteFrames> _framesCache = new();
    private static readonly HashSet<string> _missingWarned = new();

    public static Manifest Data => _manifest ??= LoadManifest();

    /// <summary>Drops all cached art so the manifest and files are re-read (e.g. after installing a pack).</summary>
    public static void Reload()
    {
        _manifest = null;
        _textureCache.Clear();
        _framesCache.Clear();
        _missingWarned.Clear();
    }

    private static Manifest LoadManifest()
    {
        string path = System.Environment.GetEnvironmentVariable("VEILBOUND_ART_MANIFEST")?.Trim();
        if (string.IsNullOrEmpty(path)) path = DefaultManifestPath;

        if (!FileAccess.FileExists(path))
        {
            GD.Print($"[ArtLibrary] No art manifest at {path}; using procedural art only.");
            return new Manifest();
        }

        try
        {
            string json = FileAccess.GetFileAsString(path);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString
            };
            var manifest = JsonSerializer.Deserialize<Manifest>(json, options) ?? new Manifest();
            manifest.Actors ??= new();
            manifest.Textures ??= new();
            manifest.Walls ??= new();
            return manifest;
        }
        catch (System.Exception ex)
        {
            GD.PrintErr($"[ArtLibrary] Could not read {path}: {ex.Message}. Using procedural art only.");
            return new Manifest();
        }
    }

    /// <summary>
    /// Loads an image file: imported resources first (editor and exported builds), then raw
    /// image files on disk (freshly copied packs the editor hasn't imported yet, absolute paths in tests).
    /// Returns null if the file isn't there.
    /// </summary>
    public static Texture2D LoadTextureFile(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (_textureCache.TryGetValue(path, out var cached)) return cached;

        Texture2D tex = null;
        if (ResourceLoader.Exists(path))
        {
            tex = ResourceLoader.Load<Texture2D>(path);
        }
        else if (FileAccess.FileExists(path))
        {
            var image = Image.LoadFromFile(path);
            if (image != null && !image.IsEmpty()) tex = ImageTexture.CreateFromImage(image);
        }

        if (tex == null && _missingWarned.Add(path))
        {
            GD.Print($"[ArtLibrary] Art not installed: {path} (procedural fallback in use)");
        }

        _textureCache[path] = tex;
        return tex;
    }

    /// <summary>A single texture (floor/wall tile, prop) or null when not installed.</summary>
    public static Texture2D GetTexture(string id, out float scale)
    {
        scale = 1.0f;
        if (!Data.Textures.TryGetValue(id, out var def) || def == null) return null;

        var tex = LoadTextureFile(def.Path);
        if (tex == null) return null;
        scale = def.Scale <= 0 ? 1.0f : def.Scale;

        if (def.Region is { Length: 4 })
        {
            string key = $"{def.Path}#{string.Join(",", def.Region)}";
            if (_textureCache.TryGetValue(key, out var region) && region != null) return region;
            region = new AtlasTexture
            {
                Atlas = tex,
                Region = new Rect2(def.Region[0], def.Region[1], def.Region[2], def.Region[3]),
                FilterClip = true
            };
            _textureCache[key] = region;
            return region;
        }
        return tex;
    }

    /// <summary>Actor definition (scale, offset) or null.</summary>
    public static ActorDef GetActor(string actorId) =>
        actorId != null && Data.Actors.TryGetValue(actorId, out var def) ? def : null;

    /// <summary>
    /// Builds (and caches) the SpriteFrames for an actor from its sprite sheet(s).
    /// Animations whose sheet is missing are skipped; returns null if none could be built.
    /// </summary>
    public static SpriteFrames GetFrames(string actorId)
    {
        if (string.IsNullOrEmpty(actorId)) return null;
        if (_framesCache.TryGetValue(actorId, out var cached)) return cached;

        var actor = GetActor(actorId);
        SpriteFrames frames = null;

        if (actor != null && actor.Animations.Count > 0)
        {
            frames = new SpriteFrames();
            foreach (var (name, anim) in actor.Animations)
            {
                var sheet = LoadTextureFile(anim.Sheet ?? actor.Sheet);
                if (sheet == null || anim.Count <= 0) continue;

                int fw = anim.Frame is { Length: 2 } ? anim.Frame[0] : actor.Frame[0];
                int fh = anim.Frame is { Length: 2 } ? anim.Frame[1] : actor.Frame[1];

                if (anim.Directions is { Count: > 0 })
                {
                    foreach (var (dir, row) in anim.Directions)
                        AddStrip(frames, $"{name}_{dir}", sheet, anim, row, fw, fh, actor.Trim);
                }
                else
                {
                    AddStrip(frames, name, sheet, anim, anim.Row, fw, fh, actor.Trim);
                }
            }

            if (frames.HasAnimation("default") && frames.GetFrameCount("default") == 0)
                frames.RemoveAnimation("default");
            if (frames.GetAnimationNames().Length == 0) frames = null;
        }

        _framesCache[actorId] = frames;
        return frames;
    }

    /// <summary>Adds one animation made of <c>anim.Count</c> frames from a sheet row.</summary>
    private static void AddStrip(SpriteFrames frames, string name, Texture2D sheet, AnimationDef anim, int row, int fw, int fh, int trim)
    {
        frames.AddAnimation(name);
        frames.SetAnimationSpeed(name, anim.Fps);
        frames.SetAnimationLoopMode(name, !anim.Loop
            ? SpriteFrames.LoopMode.None
            : anim.PingPong ? SpriteFrames.LoopMode.Pingpong : SpriteFrames.LoopMode.Linear);
        int count = anim.Frames?.Length ?? anim.Count;
        for (int i = 0; i < count; i++)
        {
            frames.AddFrame(name, new AtlasTexture
            {
                Atlas = sheet,
                Region = new Rect2((anim.Frames?[i] ?? anim.Column + i) * fw + trim, row * fh, fw - 2 * trim, fh),
                FilterClip = true // stops neighbouring frames bleeding in
            }, anim.Hold != null && i < anim.Hold.Length ? anim.Hold[i] : 1f);
        }
    }
}
