using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// Shows what the fight announces through <see cref="GameEvents"/>: hits, kills, shots that end, bombs, broken things and a
/// hurt hero, by the table of the hit-weight design. Only pictures, with a random generator of its own. Never gold, violet,
/// red or pink: gold means "parry", the others belong to enemies.
/// </summary>
public partial class HitEffects : Node2D
{
    /// <summary>More victims than this at one time get two pieces each instead of a full burst.</summary>
    public const int FullBursts = 6;

    private static readonly Color Pale = new(0.96f, 0.95f, 0.90f), Clay = new(0.72f, 0.52f, 0.38f), Stone = new(0.62f, 0.62f, 0.66f);
    private const float TwoFrames = 2f / 60f, Life = SparkLayer.BrightLife;

    private readonly RandomNumberGenerator _rng = new();
    private readonly Queue<float> _fullUntil = new();
    private SparkLayer _sparks, _dust;
    private FloorRemains _remains;
    private float _clock;

    public override void _EnterTree()
    {
        GameEvents.HitLanded += OnHit;
        GameEvents.ShotEnded += OnShotEnded;
        GameEvents.BombExploded += OnBomb;
        GameEvents.ObstacleDestroyed += OnObstacle;
        GameEvents.BulletReturned += OnBulletReturned;
        GameEvents.HeroStruck += OnHeroStruck;
        GameEvents.DustKicked += OnDust;
        GameEvents.RoomEntered += OnRoomEntered;
    }

    public override void _ExitTree()
    {
        GameEvents.HitLanded -= OnHit;
        GameEvents.ShotEnded -= OnShotEnded;
        GameEvents.BombExploded -= OnBomb;
        GameEvents.ObstacleDestroyed -= OnObstacle;
        GameEvents.BulletReturned -= OnBulletReturned;
        GameEvents.HeroStruck -= OnHeroStruck;
        GameEvents.DustKicked -= OnDust;
        GameEvents.RoomEntered -= OnRoomEntered;
    }

    public override void _Ready()
    {
        AddToGroup("hit_effects");
        AddChild(_remains = new FloorRemains());
        AddChild(_dust = new SparkLayer { Ground = true });
        AddChild(_sparks = new SparkLayer());
    }

    public override void _Process(double delta) => _clock += (float)delta;

    private void OnRoomEntered(int x, int y, int type)
    {
        _sparks.Clear();
        _dust.Clear();
        _remains.Clear();
    }

    // ── Moments ──

    private void OnHit(Enemies.BaseEnemy enemy, HitInfo hit, float damage, bool killed)
    {
        bool boss = enemy is Bosses.BossBase;
        Vector2 at = enemy.GlobalPosition, way = hit.Direction.Normalized();
        // The gold parry cue stays uncovered: the hit is still heard and counted
        if (!enemy.ShowingCueFlash)
        {
            if (hit.Weight == HitWeight.Tick)
                Fly(SparkShape.Dust, at, -Mathf.Pi / 2f, 0.7f, 2, 1.8f, 10f, 18f, enemy.StatusManager?.Tint ?? Pale, 6f);
            else
            {
                // At the edge of the picture (wider than the body that collides): inside, white on a white flash can't be seen
                bool full = killed || enemy.FlashedFully;
                if (full) Contact(at - way * (enemy.HalfWidth * 1.4f + 5f), hit);
                Burst(at, hit, enemy.HalfWidth, full);
            }
        }
        if (killed && !boss) Fall(at, way, enemy.Material);
    }

    /// <summary>A white shape for two frames: round for shots, a cut for blades, a fork for lightning.</summary>
    private void Contact(Vector2 at, HitInfo hit)
    {
        float strength = SettingsManager.FlashStrength;
        if (strength <= 0f) return;
        float size = hit.Weight switch { HitWeight.Heavy => 13f, HitWeight.Medium => 10f, _ => 7f };
        var (shape, angle, scale) = hit.Element?.Shape == ElementShape.Bolt ? (SparkShape.Fork, hit.Direction.Angle(), 1.8f)
            : hit.Source == Player.HitSource.Blade ? (SparkShape.Streak, hit.Direction.Angle() + Mathf.Pi / 2f + _rng.RandfRange(-0.4f, 0.4f), 2.6f)
            : (SparkShape.Round, 0f, 1f);
        _sparks.Add(new Spark { Shape = shape, At = at, Angle = angle, Size = size * scale, Life = TwoFrames, Color = new Color(1f, 1f, 1f, strength) });
    }

    private void Burst(Vector2 at, HitInfo hit, float from, bool allowed)
    {
        while (_fullUntil.Count > 0 && _fullUntil.Peek() <= _clock) _fullUntil.Dequeue();
        bool full = allowed && _fullUntil.Count < FullBursts, heavy = hit.Weight == HitWeight.Heavy;
        if (full) _fullUntil.Enqueue(_clock + Life);
        if (hit.Element != null) AddChild(new Player.ElementBurst { Element = hit.Element, Position = at, Big = heavy, Few = !full });
        else Fly(SparkShape.Line, at, 0f, Mathf.Pi, full ? heavy ? 10 : 6 : 2, heavy ? 4.5f : 3.5f, 18f, heavy ? 36f : 26f, Pale, from);
    }

    /// <summary>What an enemy leaves in the air when it dies: droplets, shreds of wing, chips or dust.</summary>
    private void Fall(Vector2 at, Vector2 way, HitMaterial material)
    {
        var (shape, color, size) = material switch
        {
            HitMaterial.Slime => (SparkShape.Dust, new Color(0.52f, 0.80f, 0.46f), 4.5f),
            HitMaterial.Wings => (SparkShape.Line, new Color(0.80f, 0.78f, 0.74f), 4f),
            HitMaterial.Stone => (SparkShape.Chip, Stone, 4.5f),
            HitMaterial.Shell => (SparkShape.Chip, new Color(0.76f, 0.74f, 0.64f), 4f),
            HitMaterial.Metal => (SparkShape.Line, new Color(0.82f, 0.88f, 0.94f), 4.5f),
            _ => (SparkShape.Dust, new Color(0.82f, 0.77f, 0.70f), 3.2f)
        };
        // Soft bodies burst to all sides, the others are knocked along the blow
        bool round = way == Vector2.Zero || material is HitMaterial.Slime or HitMaterial.Wings;
        Fly(shape, at, way.Angle(), round ? Mathf.Pi : 1.2f, 14, size, 24f, 54f, color, 6f);
    }

    private void OnShotEnded(Vector2 at, Vector2 way, HeroElement element, bool wall)
    {
        var shape = element == null ? SparkShape.Line : SparkShape.Element;
        if (wall) Fly(shape, at, (-way).Angle(), 1.1f, 4, 3f, 10f, 24f, Pale, 2f, element);
        else Fly(shape, at, way.Angle(), 0.8f, 2, 2.4f, 4f, 9f, Pale, 0f, element);
    }

    private void OnBomb(Vector2 at, float radius)
    {
        float strength = SettingsManager.FlashStrength;
        for (int i = Few(12); i > 0; i--)
        {
            var way = Vector2.FromAngle(_rng.Randf() * Mathf.Tau);
            _sparks.Add(new Spark
            {
                Shape = SparkShape.Smoke, At = at + way * _rng.RandfRange(10f, radius * 0.55f), Way = way * 16f + new Vector2(0f, -18f),
                Size = _rng.RandfRange(11f, 19f), Life = _rng.RandfRange(0.45f, 0.75f), Color = new Color(0.30f, 0.28f, 0.30f, 0.65f)
            });
        }
        // The disc is as wide as the area that hurts the hero; the ring ends where the blast stops reaching enemies
        if (strength > 0f)
            _sparks.Add(new Spark { Shape = SparkShape.Disc, At = at, Size = radius * Items.BombEntity.HeroShare, Life = TwoFrames, Color = new Color(1f, 1f, 1f, 0.9f * strength) });
        _sparks.Add(new Spark { Shape = SparkShape.Ring, At = at, Size = radius, Life = 0.25f, Color = new Color(1f, 0.93f, 0.84f, 0.95f) });
        Fly(SparkShape.Line, at, 0f, Mathf.Pi, 16, 10f, 50f, 85f, new Color(1f, 0.93f, 0.84f), 14f);
        _remains.Add(at, radius * 0.42f, _rng.Randf() * Mathf.Tau, scorch: true);
    }

    private void OnObstacle(Environments.RoomObstacle obstacle)
    {
        bool pot = obstacle.Type == Environments.ObstacleType.Pot;
        Vector2 at = obstacle.GlobalPosition;
        Fly(SparkShape.Chip, at, 0f, Mathf.Pi, pot ? 8 : 10, pot ? 4.5f : 5.5f, 20f, 42f, pot ? Clay : Stone, 6f);
        for (int i = 0; i < 4; i++)
            _remains.Add(at + Vector2.FromAngle(_rng.Randf() * Mathf.Tau) * _rng.RandfRange(6f, 22f), _rng.RandfRange(1.8f, 3.4f), _rng.Randf() * Mathf.Tau, scorch: false);
    }

    private void OnBulletReturned(Vector2 at, Vector2 way)
    {
        _sparks.Add(new Spark { Shape = SparkShape.Star, At = at, Angle = way.Angle(), Size = 15f, Life = 0.12f, Color = new Color(0.92f, 0.98f, 1f) });
        CameraShaker.Kick(way, HitWeights.Kick(HitWeight.Heavy));
    }

    private void OnHeroStruck(Vector2 at) => Fly(SparkShape.Line, at, 0f, Mathf.Pi, 8, 4f, 14f, 26f, Pale, 14f);

    /// <summary>Dull puffs under the figures. With fewer pieces, single steps make none.</summary>
    private void OnDust(Vector2 at, Vector2 way, int puffs)
    {
        if (GraphicsQuality.FewerPieces && puffs <= StepPuffs) return;
        bool round = way == Vector2.Zero;
        puffs = Few(puffs);
        for (int i = 0; i < puffs; i++)
        {
            float a = round ? (i + _rng.Randf()) / puffs * Mathf.Tau : way.Angle() + _rng.RandfRange(-0.7f, 0.7f);
            var d = Vector2.FromAngle(a) * new Vector2(1f, 0.55f);   // flat on the floor, seen from above
            _dust.Add(new Spark
            {
                Shape = SparkShape.Smoke, At = at + d * (round ? 12f : _rng.RandfRange(0f, 7f)), Way = d * _rng.RandfRange(8f, 20f) + new Vector2(0f, -4f),
                Size = _rng.RandfRange(3f, 5.5f), Life = _rng.RandfRange(0.28f, 0.45f), Color = new Color(0.60f, 0.55f, 0.49f, 0.5f)
            });
        }
    }

    /// <summary>Puffs of one step.</summary>
    public const int StepPuffs = 2;

    // ── Building ──

    private static int Few(int full) => GraphicsQuality.FewerPieces ? Mathf.Max(1, full / 2) : full;

    /// <summary>Pieces that fly out around an angle, `spread` to each side, starting `from` pixels away.</summary>
    private void Fly(SparkShape shape, Vector2 at, float angle, float spread, int count, float size, float near, float far, Color color, float from, HeroElement element = null)
    {
        count = Few(count);
        for (int i = 0; i < count; i++)
        {
            float a = angle + spread * (((i + 0.5f + _rng.RandfRange(-0.35f, 0.35f)) / count) * 2f - 1f);
            var way = Vector2.FromAngle(a);
            _sparks.Add(new Spark
            {
                Shape = shape, At = at + way * from, Way = way * _rng.RandfRange(near, far), Angle = a,
                Size = size * _rng.RandfRange(0.8f, 1.15f), Life = Life * _rng.RandfRange(0.75f, 1f), Color = color, Element = element
            });
        }
    }

    // ── For the tests ──

    public int DebugPieces() => _sparks.Count;
    public int DebugBright() => _sparks.Bright;
    public int DebugDust() => _dust.Count;
    public Vector2 DebugDustAt() => _dust.First;
    public int DebugRemains() => _remains.Count;
    public int DebugOf(string shape) => _sparks.Of(System.Enum.Parse<SparkShape>(shape));
    public void DebugClear() { _sparks.Clear(); _dust.Clear(); _remains.Clear(); _fullUntil.Clear(); }
}
