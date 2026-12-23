using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Bosses;

/// <summary>A piece of a beaten boss, not yet in the scene, and where it was on the figure.</summary>
public readonly record struct LoosePart(Node2D Picture, Transform2D At);

/// <summary>
/// The kill of a boss, 3 s of real time (a pause stops it): a freeze, slow motion while cracks run over the frozen figure,
/// six parts that come off faster and faster, one large burst, a moment of silence, and only then <see cref="Ended"/>:
/// the room opens. While it plays no hit reaches the hero and the music is silent. Only for show: the victory itself counted at
/// the blow. However it ends, time and view go back to normal.
/// </summary>
public partial class BossFinale : Node2D
{
    public const float FreezeEnd = 0.2f, PartsFrom = 1.2f, PartsEnd = 2.4f, BurstAt = 2.5f, End = 3.0f;
    /// <summary>When each of the six parts comes off.</summary>
    private static readonly float[] PartAt = { 1.2f, 1.55f, 1.84f, 2.07f, 2.25f, 2.4f };
    private const float Clock = 3600f;

    private static BossFinale _active;
    /// <summary>A boss is falling apart right now.</summary>
    public static bool Playing => _active != null && IsInstanceValid(_active) && _active.IsInsideTree() && !_active.IsQueuedForDeletion();

    private BossBase _boss;
    private Sprite2D _body;
    private Color _color;
    private Action _ended;
    private Vector2 _centre;
    private PointLight2D _aura;
    private float _auraEnergy;
    private SceneTreeTimer _clock;
    private float _skipped, _closer, _closerAtBurst;
    private int _freeze, _slow, _partsOff;
    private Func<LoosePart[]>[] _parts = [];
    private bool _slowed, _burst;
    private readonly List<Vector2[]> _cracks = new();
    private CrackLayer _crackLayer;
    private readonly RandomNumberGenerator _dice = new();   // its own: a run's dice must not notice the show

    /// <summary>Seconds since the blow, in real time.</summary>
    private float Now => _clock == null ? 0f : Clock - (float)_clock.TimeLeft + _skipped;

    public static void Play(BossBase boss, Sprite2D body, Color color, Action ended)
    {
        var show = new BossFinale { Name = "BossFinale", ZIndex = 6, _boss = boss, _body = body, _color = color, _ended = ended, _centre = boss.GlobalPosition };
        show.AddToGroup("boss_finale");
        _active = show;
        (boss.GetParent() ?? boss.GetTree().CurrentScene).AddChild(show);
    }

    public override void _Ready()
    {
        _dice.Randomize();
        // Real time, but none while the game is paused
        _clock = GetTree().CreateTimer(Clock, processAlways: false, processInPhysics: false, ignoreTimeScale: true);
        _freeze = Systems.TimeScaleService.Push(this, 0.05f, Clock);
        _slow = Systems.TimeScaleService.Push(this, 0.35f, Clock);
        Systems.ScreenFlash.Pulse(this);
        _aura = _boss.GetNodeOrNull<PointLight2D>("BossAura");
        _auraEnergy = _aura?.Energy ?? 0f;
        foreach (var child in _boss.GetChildren())
        {
            if (child is Spine.BossStateRing ring) ring.Visible = false;   // it can no longer be hit
            // What fades out goes on fading: a blow's bright trace may not stand still beside the figure
            if (child is SovereignSweep or Rig.AfterimagePool or CpuParticles2D or GpuParticles2D) child.ProcessMode = ProcessModeEnum.Pausable;
        }
        // The figure stays as the blow found it
        _boss.SetDeferred(Node.PropertyName.ProcessMode, (int)ProcessModeEnum.Disabled);
    }

    public override void _ExitTree()
    {
        Systems.TimeScaleService.Pop(_freeze);
        Systems.TimeScaleService.Pop(_slow);
        Systems.CameraShaker.Closer(0f);
        if (_active == this) _active = null;
    }

    public override void _Process(double delta)
    {
        float now = Now;
        if (now >= PartsFrom && !_burst && Input.IsActionJustPressed(Systems.Names.Dash))
        {
            _skipped += BurstAt - Mathf.Min(now, BurstAt);
            now = Now;
        }

        if (now >= FreezeEnd && !_slowed)
        {
            _slowed = true;
            Systems.TimeScaleService.Pop(_freeze);
            if (IsInstanceValid(_boss))
            {
                if (_body?.Material is ShaderMaterial look) look.SetShaderParameter("flash", 0f);
                _parts = _boss.FinaleParts();
                FindCracks();
            }
        }
        if (now >= PartsFrom) Systems.TimeScaleService.Pop(_slow);
        if (_crackLayer != null && !_burst)
        {
            _crackLayer.Grown = Mathf.Clamp((now - FreezeEnd) / (PartsFrom - FreezeEnd), 0f, 1f);
            _crackLayer.QueueRedraw();
        }
        if (!_burst && now < BurstAt)
            while (_partsOff < _parts.Length && _partsOff < PartAt.Length && now >= PartAt[_partsOff]) TakePart(_parts[_partsOff++]);
        if (IsInstanceValid(_aura) && !_burst) _aura.Energy = _auraEnergy * (1f - 0.6f * Mathf.Clamp((now - PartsFrom) / (BurstAt - PartsFrom), 0f, 1f));

        if (now < BurstAt) _closerAtBurst = _closer = Mathf.SmoothStep(PartsFrom, PartsEnd, now);
        else _closer = _closerAtBurst * (1f - Mathf.SmoothStep(BurstAt, End, now));   // from where the dash button found it
        Systems.CameraShaker.Closer(_closer);

        if (now >= BurstAt && !_burst)
        {
            _burst = true;
            _crackLayer?.QueueFree();
            _crackLayer = null;
            if (IsInstanceValid(_boss)) _boss.FinalBurst();
        }
        if (now < End) return;
        SetProcess(false);
        QueueFree();
        _ended?.Invoke();
    }

    // ── Cracks ──

    /// <summary>Six jagged lines that never leave the body's picture.</summary>
    private void FindCracks()
    {
        if (_body?.Texture?.GetImage() is not { } picture || picture.IsEmpty()) return;
        if (picture.IsCompressed()) picture.Decompress();
        var size = picture.GetSize();
        for (int n = 0; n < 6; n++)
        {
            Vector2 at = new Vector2(size.X, size.Y) * 0.5f + Vector2.FromAngle(_dice.RandfRange(0f, Mathf.Tau)) * _dice.RandfRange(0f, 5f);
            float way = n * Mathf.Tau / 6f + _dice.RandfRange(-0.4f, 0.4f);
            var line = new List<Vector2>();
            for (int k = 0; k < 9; k++)
            {
                if (at.X < 0 || at.Y < 0 || at.X >= size.X || at.Y >= size.Y || picture.GetPixel((int)at.X, (int)at.Y).A < 0.5f) break;
                line.Add(at - new Vector2(size.X, size.Y) * 0.5f + _body.Offset);
                at += Vector2.FromAngle(way + _dice.RandfRange(-0.9f, 0.9f)) * 3.5f;
            }
            if (line.Count > 1) _cracks.Add(line.ToArray());
        }
        _crackLayer = new CrackLayer { Name = "Cracks", Lines = _cracks, Color = _color.Lerp(Colors.White, 0.55f), Material = Systems.RoomLighting.Unlit };
        AddChild(_crackLayer);
        _crackLayer.GlobalTransform = _body.GlobalTransform;
    }

    private sealed partial class CrackLayer : Node2D
    {
        public List<Vector2[]> Lines;
        public Color Color;
        public float Grown;

        public override void _Draw()
        {
            foreach (var line in Lines)
                for (int i = 0; i < line.Length - 1 && i < Grown * line.Length; i++) Rig.PixelSnap.Line(this, line[i], line[i + 1], Color, 1);
        }
    }

    // ── Parts ──

    private void TakePart(Func<LoosePart[]> take)
    {
        Vector2 middle = Vector2.Zero;
        var loose = take();
        foreach (var part in loose)
        {
            var flight = new Flight
            {
                Speed = new Vector2(part.At.Origin.X - _centre.X, 0f).Normalized() * _dice.RandfRange(50f, 110f) + new Vector2(_dice.RandfRange(-25f, 25f), -_dice.RandfRange(70f, 130f)),
                Spin = _dice.RandfRange(-5f, 5f)
            };
            AddChild(flight);
            flight.GlobalPosition = part.At.Origin;
            flight.AddChild(part.Picture);
            part.Picture.GlobalTransform = part.At;
            middle += part.At.Origin / loose.Length;
        }
        if (loose.Length == 0) return;

        // A burst of less than 60 px
        var chips = new CpuParticles2D
        {
            OneShot = true, Explosiveness = 0.95f, Amount = Systems.GraphicsQuality.FewerPieces ? 7 : 14, Lifetime = 0.4, Spread = 180f, Gravity = new Vector2(0, 80),
            InitialVelocityMin = 40f, InitialVelocityMax = 120f, ScaleAmountMin = 1.5f, ScaleAmountMax = 3.5f, Color = _color, ZIndex = 1
        };
        AddChild(chips);
        chips.GlobalPosition = middle;
        chips.Emitting = true;
        Systems.CameraShaker.Shake(0.15f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.BossCrack, 0.05f, 0f, 0);
    }

    /// <summary>Flies in an arc, turns and fades.</summary>
    private sealed partial class Flight : Node2D
    {
        public Vector2 Speed;
        public float Spin;
        private float _t;

        public override void _Process(double delta)
        {
            _t += (float)delta;
            Speed += new Vector2(0f, 340f) * (float)delta;
            Position += Speed * (float)delta;
            Rotation += Spin * (float)delta;
            Modulate = new Color(1f, 1f, 1f, Mathf.Clamp((0.75f - _t) / 0.25f, 0f, 1f));
            if (_t >= 0.75f) QueueFree();
        }
    }

    // ── Pictures of parts, for the figures ──

    /// <summary>Takes a whole sprite off its figure.</summary>
    public static LoosePart Take(Sprite2D sprite)
    {
        sprite.Visible = false;
        return new LoosePart(new Sprite2D
        {
            Texture = sprite.Texture, FlipH = sprite.FlipH, Centered = sprite.Centered, Offset = sprite.Offset, TextureFilter = TextureFilterEnum.Nearest
        }, sprite.GlobalTransform);
    }

    /// <summary>Cuts a rectangle (in the texture's pixels) out of a centred sprite.</summary>
    public static LoosePart[] Cut(Sprite2D sprite, Rect2I area)
    {
        if (sprite?.Texture?.GetImage() is not { } picture || picture.IsEmpty()) return [];
        if (picture.IsCompressed()) picture.Decompress();
        area = area.Intersection(new Rect2I(Vector2I.Zero, picture.GetSize()));
        if (!area.HasArea()) return [];
        var piece = picture.GetRegion(area);
        picture.FillRect(area, Colors.Transparent);
        sprite.Texture = ImageTexture.CreateFromImage(picture);
        Vector2 middle = (Vector2)area.Position + (Vector2)area.Size / 2f - (Vector2)picture.GetSize() / 2f;
        if (sprite.FlipH) middle.X = -middle.X;
        return [new LoosePart(new Sprite2D { Texture = ImageTexture.CreateFromImage(piece), FlipH = sprite.FlipH, TextureFilter = TextureFilterEnum.Nearest },
            sprite.GlobalTransform.TranslatedLocal(middle + sprite.Offset))];
    }

    /// <summary>A part that the figure draws with lines (a leg, a shard), in the figure's own coordinates.</summary>
    public static LoosePart Drawn(Node2D figure, Vector2 middle, params (Vector2 From, Vector2 To, Color Color, int Thickness)[] lines) =>
        new(new Limb { Lines = Array.ConvertAll(lines, l => (l.From - middle, l.To - middle, l.Color, l.Thickness)) }, figure.GlobalTransform.TranslatedLocal(middle));

    private sealed partial class Limb : Node2D
    {
        public (Vector2 From, Vector2 To, Color Color, int Thickness)[] Lines;
        public override void _Draw() { foreach (var l in Lines) Rig.PixelSnap.Line(this, l.From, l.To, l.Color, l.Thickness); }
    }

    // ── Debug / test helpers ──

    public float DebugTime() => Now;
    public int DebugPartsOff() => _partsOff;
    public int DebugParts() => _parts.Length;
    public int DebugCracks() => _crackLayer == null ? 0 : _cracks.Count;
}
