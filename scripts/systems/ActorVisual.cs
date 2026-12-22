using Godot;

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
    private string _oneShot;          // playing a non-looping state (hurt/attack/death)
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

    /// <summary>Plays a non-looping state (hurt, attack, cast) once, then returns to idle/run.</summary>
    public void PlayOneShot(string state, Vector2? facing = null)
    {
        if (_locked) return;
        if (facing is Vector2 f && f != Vector2.Zero) Face(f);
        if (ResolveAnimation(state, out _, out _) == null) return; // pack has no such animation
        _oneShot = state;
        ApplyAnimation(restart: true);
    }

    /// <summary>Plays the death animation and freezes on its last frame.</summary>
    public void PlayDeath()
    {
        if (_locked) return;
        if (ResolveAnimation("death", out _, out _) == null) return;
        _oneShot = "death";
        ApplyAnimation(restart: true);
        _locked = true;
    }

    /// <summary>Stops or continues the animation (the short hold of a victim).</summary>
    public void Hold(bool on) => SpeedScale = on ? 0f : 1f;

    private Tween _flashTween;

    /// <summary>Short white hit flash (shader based, keeps Modulate tints).</summary>
    public void Flash(float strength = 1.0f, double duration = 0.12)
    {
        strength *= SettingsManager.FlashStrength;
        if (strength <= 0f || Material is not ShaderMaterial mat) return;
        _flashTween?.Kill();
        mat.SetShaderParameter("flash", strength);
        _flashTween = CreateTween();
        _flashTween.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter("flash", v)), strength, 0.0f, duration);
    }

    /// <summary>
    /// Tween that dissolves the art away texel by texel; returns null when the shader is missing
    /// (callers then fall back to an alpha fade).
    /// </summary>
    public Tween Dissolve(double duration)
    {
        if (Material is not ShaderMaterial mat) return null;
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(v => mat.SetShaderParameter("dissolve", v)), 0.0f, 1.0f, duration);
        return tween;
    }

    /// <summary>Current value of a shader parameter (debug/test helper).</summary>
    public float ShaderValue(string name) =>
        Material is ShaderMaterial mat ? (float)mat.GetShaderParameter(name) : -1.0f;

    /// <summary>True while a hurt/attack/cast/death animation is playing.</summary>
    public bool IsPlayingOneShot => _oneShot != null;

    /// <summary>Seconds the death animation takes in the current facing (0 if the pack has none).</summary>
    public float DeathDuration
    {
        get
        {
            string anim = ResolveAnimation("death", out _, out _);
            if (anim == null) return 0.0f;
            float fps = (float)SpriteFrames.GetAnimationSpeed(anim);
            return fps > 0 ? SpriteFrames.GetFrameCount(anim) / fps : 0.0f;
        }
    }

    /// <summary>Current frame texture (for afterimages/ghosts) or null.</summary>
    public Texture2D CurrentFrameTexture =>
        SpriteFrames != null && Animation != "" ? SpriteFrames.GetFrameTexture(Animation, Frame) : null;

    private void OnAnimationFinished()
    {
        if (_locked) return; // death holds the last frame
        _oneShot = null;
        ApplyAnimation(restart: true);
    }

    private void ApplyAnimation(bool restart)
    {
        string state = _oneShot ?? _state;
        string anim = ResolveAnimation(state, out bool flip, out _)
                      ?? ResolveAnimation("idle", out flip, out _);
        if (anim == null) return;

        FlipH = flip;
        Offset = OffsetFor(anim, flip);
        if (Animation == anim && IsPlaying() && !restart) return;

        if (!restart && Animation != anim && SpriteFrames.GetFrameCount(anim) == SpriteFrames.GetFrameCount(Animation))
        {
            // Turning while running: keep the stride phase instead of restarting the cycle
            int frame = Frame;
            float progress = FrameProgress;
            Play(anim);
            SetFrameAndProgress(frame, progress);
            return;
        }
        Play(anim);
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
        if (_def != null && _def.Animations.TryGetValue(anim, out var a) && a.OffsetX is float x) offset.X = x;
        return flip ? new Vector2(-offset.X, offset.Y) : offset;
    }

    /// <summary>Finds the best animation for a state in the current facing direction.</summary>
    private string ResolveAnimation(string state, out bool flip, out string direction)
    {
        flip = false;
        direction = _facing;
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
