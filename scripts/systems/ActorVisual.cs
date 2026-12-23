using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Sprite-sheet animation layer for a character, built from ArtLibrary.
///
/// It is attached as a CHILD of the character's existing Sprite2D, whose own texture is then
/// hidden (SelfModulate alpha 0). Everything the game already does to that Sprite2D keeps
/// working on the new art: hit-flash Modulate, blink Visible, squash/stretch Scale, rotation,
/// step bob Position. If the art isn't installed, TryAttach returns null and nothing changes.
///
/// Animation names in the manifest follow "state_direction", e.g. "run_down", "idle_left",
/// "attack_up", "death_down". A missing "_left" animation falls back to "_right" mirrored;
/// a missing direction falls back to the bare state name ("death"), then to "idle".
/// </summary>
public partial class ActorVisual : AnimatedSprite2D
{
    private static readonly string[] Directions = { "down", "up", "left", "right" };
    private const string ShaderPath = "res://shaders/actor_sprite.gdshader";

    private Sprite2D _host;
    private string _state = "idle";
    private string _facing = "down";
    private string _pose;             // held instead of idle/run (dash, charge)
    private string _oneShot;          // playing a non-looping state (hurt/attack/death)
    private float _speed = 1f;        // faster than drawn when an attack must be over in time
    private bool _held;
    private bool _locked;             // death: stay on the last frame
    private bool _facesLeft;          // last sideways direction; side-view sheets keep it while facing up or down
    private ArtLibrary.ActorDef _def;

    public string ActorId { get; private set; }

    /// <summary>
    /// Adds the animated art under <paramref name="host"/> if the actor's sheets are installed.
    /// A hero passes its element's colour as the outline; other actors get the shader's dark one.
    /// </summary>
    public static ActorVisual TryAttach(Sprite2D host, string actorId, Color? outline = null)
    {
        if (host == null) return null;
        var frames = ArtLibrary.GetFrames(actorId);
        if (frames == null) return null;

        var def = ArtLibrary.GetActor(actorId);
        var visual = new ActorVisual
        {
            Name = "ActorVisual",
            SpriteFrames = frames,
            ActorId = actorId,
            _host = host,
            _def = def,
            Scale = Vector2.One * (def?.Scale ?? 2.0f),
            TextureFilter = TextureFilterEnum.Nearest
        };
        // Shared outline / flash / dissolve shader; one material per actor so each flashes on its own
        var shader = ResourceLoader.Exists(ShaderPath) ? GD.Load<Shader>(ShaderPath) : null;
        if (shader != null)
        {
            var mat = new ShaderMaterial { Shader = shader };
            if (outline is { } colour) mat.SetShaderParameter("outline_color", colour);
            visual.Material = mat;
        }

        host.AddChild(visual);

        // Hide the procedural texture but keep the node (its transform/modulate drive this child)
        host.SelfModulate = new Color(1, 1, 1, 0);

        visual.AnimationFinished += visual.OnAnimationFinished;
        visual.ApplyAnimation(restart: true);
        return visual;
    }

    /// <summary>Call every physics frame: picks idle/run and the facing direction.</summary>
    public void SetMotion(Vector2 velocity, Vector2 facing, float runThreshold = 12.0f)
    {
        if (_locked) return;
        if (facing != Vector2.Zero) Face(facing);
        _state = velocity.Length() > runThreshold ? "run" : "idle";
        if (_oneShot == null) ApplyAnimation(restart: false);
    }

    /// <summary>
    /// Plays a non-looping state (hurt, attack, cast) once, then returns to idle/run. With <paramref name="within"/> it is
    /// over after that many seconds at the latest, however fast the hero attacks.
    /// </summary>
    public void PlayOneShot(string state, Vector2? facing = null, float within = 0f)
    {
        if (_locked) return;
        if (facing is Vector2 f && f != Vector2.Zero) Face(f);
        if (Find(state) == null) return; // pack has no such animation
        _oneShot = state;
        ApplyAnimation(restart: true);
        float length = Length(Animation);
        SetSpeed(within > 0f && length > within ? length / within : 1f);
    }

    /// <summary>Whether the pack has a state (a second swing, a dash pose).</summary>
    public bool Has(string state) => Find(state) != null;

    /// <summary>
    /// Holds a pose instead of idle/run until it is taken back with null. A dash breaks off a swing, but not the hurt picture.
    /// </summary>
    public void SetPose(string pose)
    {
        if (pose != null && !Has(pose)) pose = null;
        if (_locked || pose == _pose) return;
        _pose = pose;
        if (pose == "dash" && _oneShot != "hurt") { _oneShot = null; SetSpeed(1f); }
        if (_oneShot == null) ApplyAnimation(restart: true);
    }

    /// <summary>Plays the death animation and freezes on its last frame.</summary>
    public void PlayDeath()
    {
        if (_locked) return;
        if (Find("death") == null) return;
        _oneShot = "death";
        ApplyAnimation(restart: true);
        SetSpeed(1f);
        _locked = true;
    }

    /// <summary>Stops or continues the animation (the short hold of a victim).</summary>
    public void Hold(bool on) { _held = on; SetSpeed(_speed); }

    private void SetSpeed(float speed)
    {
        _speed = speed;
        SpeedScale = _held ? 0f : speed;
    }

    /// <summary>Seconds an animation takes at its drawn speed.</summary>
    private float Length(string anim)
    {
        float fps = (float)SpriteFrames.GetAnimationSpeed(anim), sum = 0f;
        for (int i = SpriteFrames.GetFrameCount(anim) - 1; i >= 0; i--) sum += SpriteFrames.GetFrameDuration(anim, i);
        return fps > 0f ? sum / fps : 0f;
    }

    private Tween _flashTween;

    /// <summary>Short white hit flash (shader based, keeps Modulate tints).</summary>
    public void Flash(float strength = 1.0f, double duration = 0.12)
    {
        strength *= SettingsManager.FlashStrength;
        if (strength <= 0f || Material is not ShaderMaterial mat) return;
        _flashTween?.Kill();
        mat.SetShaderParameter("flash", strength);
        _flashTween = CreateTween();
        _flashTween.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter(Names.Flash, v)), strength, 0.0f, duration);
    }

    /// <summary>
    /// Tween that dissolves the art away texel by texel; returns null when the shader is missing
    /// (callers then fall back to an alpha fade).
    /// </summary>
    public Tween Dissolve(double duration)
    {
        if (Material is not ShaderMaterial mat) return null;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter(Names.Dissolve, v)), 0.0f, 1.0f, duration);
        return tween;
    }

    /// <summary>Current value of a shader parameter (debug/test helper).</summary>
    public float ShaderValue(string name) =>
        Material is ShaderMaterial mat ? (float)mat.GetShaderParameter(name) : -1.0f;

    /// <summary>True while a hurt/attack/cast/death animation is playing.</summary>
    public bool IsPlayingOneShot => _oneShot != null;
    public bool IsHurt => _oneShot == "hurt";

    /// <summary>Seconds the death animation takes in the current facing (0 if the pack has none).</summary>
    public float DeathDuration
    {
        get
        {
            var death = Find("death");
            return death == null ? 0.0f : Length(death.Name);
        }
    }

    /// <summary>Current frame texture (for afterimages/ghosts) or null.</summary>
    public Texture2D CurrentFrameTexture =>
        SpriteFrames != null && Animation != "" ? SpriteFrames.GetFrameTexture(Animation, Frame) : null;

    /// <summary>Column of the sheet that is shown now, -1 without one (debug/test helper).</summary>
    public int DebugColumn => CurrentFrameTexture is AtlasTexture a && _def != null ? (int)(a.Region.Position.X / _def.Frame[0]) : -1;

    /// <summary>Row of the sheet that is shown now, -1 without one (debug/test helper).</summary>
    public int DebugRow => CurrentFrameTexture is AtlasTexture a && _def != null ? (int)(a.Region.Position.Y / _def.Frame[1]) : -1;

    private void OnAnimationFinished()
    {
        if (_locked) return; // death holds the last frame
        _oneShot = null;
        SetSpeed(1f);
        ApplyAnimation(restart: true);
    }

    private void ApplyAnimation(bool restart)
    {
        string state = _oneShot ?? _pose ?? _state;
        var found = Find(state) ?? Find("idle");
        if (found == null) return;

        var (anim, flip) = (found.Id, found.Flip);
        FlipH = flip;
        Offset = OffsetFor(found.Name, flip);
        bool same = anim == _shown;
        if (same && IsPlaying() && !restart) return;

        if (!restart && !same && _shown != null && SpriteFrames.GetFrameCount(anim) == SpriteFrames.GetFrameCount(_shown))
        {
            // Turning while running: keep the stride phase instead of restarting the cycle
            int frame = Frame;
            float progress = FrameProgress;
            Play(_shown = anim);
            SetFrameAndProgress(frame, progress);
            return;
        }
        if (restart) Stop();   // Play alone goes on where the same animation is
        Play(_shown = anim);
    }

    /// <summary>Takes over the direction another figure was facing (the Sundered swaps figures mid-dash).</summary>
    public void CopyFacing(ActorVisual other)
    {
        _facing = other._facing;
        _facesLeft = other._facesLeft;
        ApplyAnimation(restart: true);
    }

    private void Face(Vector2 v)
    {
        _facing = DirectionName(v);
        if (Mathf.Abs(v.X) > 0.1f * v.Length()) _facesLeft = v.X < 0;
    }

    /// <summary>Offset that centres the body for an animation; a mirrored frame needs it mirrored too.</summary>
    private Vector2 OffsetFor(string anim, bool flip)
    {
        var offset = _def?.Offset is { Length: 2 } o ? new Vector2(o[0], o[1]) : Vector2.Zero;
        if (_def != null && _def.Animations.TryGetValue(anim, out var a))
        {
            if (a.OffsetX is float x) offset.X = x;
            if (a.OffsetY is float y) offset.Y = y;
        }
        return flip ? new Vector2(-offset.X, offset.Y) : offset;
    }

    private sealed record Found(string Name, StringName Id, bool Flip);
    private readonly Dictionary<(string State, string Facing, bool FacesLeft), Found> _found = new();   // asked for every tick
    private StringName _shown;   // what plays now

    /// <summary>The best animation for a state in the current facing direction, or null.</summary>
    private Found Find(string state)
    {
        var key = (state, _facing, _facesLeft);
        if (_found.TryGetValue(key, out var known)) return known;
        string name = ResolveAnimation(state, out bool flip);
        return _found[key] = name == null ? null : new Found(name, name, flip);
    }

    private string ResolveAnimation(string state, out bool flip)
    {
        flip = false;
        if (SpriteFrames == null) return null;

        string exact = $"{state}_{_facing}";
        if (SpriteFrames.HasAnimation(exact)) return exact;

        if (_facing == "left" && SpriteFrames.HasAnimation($"{state}_right"))
        {
            flip = true;
            return $"{state}_right";
        }
        if (_facing == "right" && SpriteFrames.HasAnimation($"{state}_left"))
        {
            flip = true;
            return $"{state}_left";
        }
        if (SpriteFrames.HasAnimation(state))
        {
            flip = _facesLeft;
            return state;
        }
        // Side views without up/down rows: use the horizontal variant
        foreach (var d in Directions)
        {
            if (SpriteFrames.HasAnimation($"{state}_{d}")) return $"{state}_{d}";
        }
        return null;
    }

    private static string DirectionName(Vector2 v)
    {
        if (Mathf.Abs(v.X) >= Mathf.Abs(v.Y)) return v.X < 0 ? "left" : "right";
        return v.Y < 0 ? "up" : "down";
    }
}
