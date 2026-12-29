using Godot;
using System.Collections.Generic;
using Veilbound.Enemies;
using Veilbound.Systems;

namespace Veilbound.Player;

/// <summary>How a blade strikes. Tap and Cut belong to the Anvil Path.</summary>
public enum BladeBlow { Slash, Tap, Cut }

/// <summary>
/// One attack the hero made: the slash, or all the tears of one shot, share it. Echoes, shards, bell shots and
/// familiars have none, so powers never count them. It keeps the element it was made with: a tear still in the
/// air when the Sundered changes form stays a soul tear.
/// </summary>
public sealed class HeroAttack
{
    public HeroElement Element { get; init; }
    /// <summary>What one plain hit of this attack deals: what makes a hit heavy (HitWeights.Of).</summary>
    public float BaseDamage { get; init; }
    /// <summary>This attack is the Wanderer's Bright Star.</summary>
    public bool Star { get; init; }
    /// <summary>True once it has hit anything (powers that count attacks count it once).</summary>
    public bool HasHit { get; set; }
    /// <summary>A fully charged fireball.</summary>
    public bool Charged { get; init; }
    public BladeBlow Blow { get; init; }
    /// <summary>What it counts for with Rally: the held cut is worth two swings.</summary>
    public int Swings => Blow == BladeBlow.Cut ? 2 : 1;
    /// <summary>It has counted for Rally (RallyCount).</summary>
    public bool StruckBack { get; set; }
    private readonly HashSet<ulong> _foes = new();
    /// <summary>True the first time this attack hits that foe: a second tear or a returning shot doesn't count again.</summary>
    public bool FirstHitOn(BaseEnemy foe) => _foes.Add(foe.GetInstanceId());
}

/// <summary>
/// The heroes' powers. Everything counts hits, nothing is random, so the same run plays the same. Damage from a power
/// has proc coefficient 0: it can't set off another power or an on-hit relic (a kill still counts as a kill).
/// </summary>
public sealed class HeroPowers
{
    // Wanderer
    public const int StarEvery = 4;
    public const float StarDamage = 1.25f;
    // Vow-Keeper
    public const int IceHits = 4;
    public const float IceDamage = 13f;
    public const float ChillRadius = 60f;
    public const float ChillTime = 1f;
    // Mummer: a flat hit in blade runs, a share of the hero's damage in ranged runs
    public const int WispEvery = 3;
    public const float WispBlade = 10f;
    public const float WispShare = 0.3f;
    // Stormcantor
    public const float GroundShare = 0.25f;
    public const float ArcRange = 160f;
    // Tithe Warden
    public const int TollEvery = 5;
    public const int TollCoins = 3;
    public const float TollDamage = 6f;
    // The Sundered
    public const int MarkMax = 3;
    public const float MarkDamage = 12f;
    /// <summary>Counts on a foe fade this long after the last hit, in seconds.</summary>
    public const float CountTime = 4f;
    private const float HuntRange = 420f;

    private readonly PlayerController _hero;
    // The counts live in PlayerStats, so a saved run goes on where it stopped
    private PlayerStats Counts => _hero.Stats;

    public HeroPowers(PlayerController hero) => _hero = hero;

    /// <summary>Starts an attack: call once per slash or shot, and hand the result to everything it sends out.</summary>
    public HeroAttack Begin(HeroElement element, float share = 1f, bool charged = false, BladeBlow blow = BladeBlow.Slash)
    {
        Counts.PowerAttacks++;
        return new HeroAttack { Element = element, BaseDamage = Counts.Damage * share, Charged = charged, Blow = blow, Star = element?.Power == HeroPower.BrightStar && Counts.PowerAttacks % StarEvery == 0 };
    }

    /// <summary>The next attack (Bright Star) or hit (Wisp, Toll) sets off the power.</summary>
    public bool Ready => _hero.Hero?.Element?.Power switch
    {
        HeroPower.BrightStar => Counts.PowerAttacks % StarEvery == StarEvery - 1,
        HeroPower.Wisp => Counts.PowerHits % WispEvery == WispEvery - 1,
        HeroPower.Toll => Counts.PowerHits % TollEvery == TollEvery - 1,
        _ => false
    };

    /// <summary>Powers whose count is kept on each foe.</summary>
    public static bool CountsOnFoes(HeroPower power) => power is HeroPower.Rupture or HeroPower.Icebreak or HeroPower.Reckoning;

    /// <summary>The hero's next hit on this foe sets off the power.</summary>
    public bool ReadyOn(BaseEnemy foe) => foe.StatusManager is { } status && _hero.Hero?.Element?.Power switch
    {
        HeroPower.Rupture => status.BleedStacks >= (HeroPaths.Has(HeroPaths.Anvil) ? 1 : 2),   // the held cut bursts any bleeding foe
        HeroPower.Icebreak => status.PowerCount >= IceHits - 1,
        HeroPower.Reckoning => _hero.InBodyForm && status.PowerCount >= MarkMax - 1,   // only a body hit cuts, and it makes the last mark itself
        _ => false
    };

    /// <summary>Called by the hit pipeline after one of the hero's own attacks landed.</summary>
    public void OnHit(BaseEnemy foe, HitContext hit)
    {
        var attack = hit.Attack;
        if (attack?.Element == null || !attack.FirstHitOn(foe)) return;
        bool firstFoe = !attack.HasHit;
        attack.HasHit = true;

        switch (attack.Element.Power)
        {
            case HeroPower.BrightStar:
                if (attack.Star && firstFoe && hit.Dealt > 0f) GameEvents.RaisePowerStruck(new(attack.Element, foe.GlobalPosition, hit.Direction) { HalfWidth = foe.HalfWidth });
                break;

            case HeroPower.Icebreak:
                // A killing hit counts too: the ice still breaks over the foes around
                if (foe.StatusManager == null || foe.StatusManager.AddPowerCount(attack.Element, IceHits) < IceHits) break;
                foe.StatusManager.ClearPowerCount();
                Vector2 at = foe.GlobalPosition;
                // ... and so does its sign: Strike shows none for a foe that is already dead
                if (foe.Dead) GameEvents.RaisePowerStruck(new(attack.Element, at, hit.Direction) { HalfWidth = foe.HalfWidth });
                Strike(foe, IceDamage, attack.Element, "ICEBREAK!", HitWeight.Heavy, hit.Direction);
                Items.ItemEffects.Ring(at, ChillRadius, attack.Element.Color);
                foreach (Node n in _hero.GetTree().GetNodesInGroup("enemies"))
                    if (n is BaseEnemy e && e != foe && !e.Dead && e is not Bosses.BossBase && e.GlobalPosition.DistanceTo(at) <= ChillRadius)
                        e.StatusManager?.ApplyChill(ChillTime);
                break;

            case HeroPower.Wisp:
                if (!firstFoe || ++Counts.PowerHits % WispEvery != 0) break;
                bool blade = _hero.Hero?.Attack == AttackStyle.Blade;
                Hunt(attack.Element, blade ? WispBlade : _hero.Stats.Damage * WispShare, "WISP", HitWeight.Medium, 0f,
                     Items.ItemEffects.Nearest(_hero.GlobalPosition, HuntRange) ?? (foe.Dead ? null : foe));   // a long shot can land out of range
                break;

            case HeroPower.Grounding:
                // The arc to a second foe is the hero's ChainShots rule (ItemEffects); this is what a lone foe gets
                if (foe.Dead || hit.Arced) break;
                Strike(foe, hit.Damage * GroundShare, attack.Element, null, HitWeight.Light, hit.Direction);
                break;

            case HeroPower.Toll:
                if (++Counts.PowerHits % TollEvery != 0) break;
                var foes = NearestFoes(TollCoins);
                for (int i = 0; i < TollCoins && foes.Count > 0; i++)
                    Hunt(attack.Element, TollDamage, "TOLL", HitWeight.Light, (i - 1) * 0.7f, foes[i % foes.Count], Counts.PowerHits, (i + 1) % TollCoins);   // the middle coin lands first and stands on top
                break;

            case HeroPower.Reckoning:
                if (foe.Dead || foe.StatusManager == null) break;
                int marks = foe.StatusManager.AddPowerCount(attack.Element, MarkMax);
                if (marks < MarkMax || hit.Source != HitSource.Blade) break;
                foe.StatusManager.ClearPowerCount();
                Strike(foe, MarkDamage, attack.Element, "RECKONING!", HitWeight.Heavy, hit.Direction);
                break;
        }
    }

    /// <summary>Damage from a power: no power and no on-hit relic reacts to it.</summary>
    public static void Strike(BaseEnemy foe, float damage, HeroElement element, string label, HitWeight weight, Vector2 direction, int volley = 0, int row = 0)
    {
        var sign = new PowerHit(element, foe.GlobalPosition, direction) { HalfWidth = foe.HalfWidth, Volley = volley };
        var hit = new HitContext
        {
            Damage = damage, Weight = weight, Direction = direction, Source = HitSource.Proc, From = DamageSource.Power, ProcCoefficient = 0f, ProcDepth = 1,
            Element = element, Label = label, LabelRow = row
        };
        CombatPipeline.HitEnemy(foe, hit);
        if (hit.Dealt > 0f) GameEvents.RaisePowerStruck(sign);
    }

    private void Hunt(HeroElement element, float damage, string label, HitWeight weight, float side, BaseEnemy target, int volley = 0, int row = 0)
    {
        if (target == null) return;
        var spark = new HuntingSpark { Element = element, Damage = damage, Label = label, Weight = weight, Target = target, Side = side, Volley = volley, Row = row };
        _hero.GetTree().CurrentScene?.CallDeferred(Node.MethodName.AddChild, spark);
        spark.Position = _hero.GlobalPosition;
        if (volley == 0) GameEvents.RaisePowerStruck(new(element, _hero.GlobalPosition, target.GlobalPosition - _hero.GlobalPosition) { Launch = true });
    }

    private List<BaseEnemy> NearestFoes(int count)
    {
        var foes = new List<BaseEnemy>();
        foreach (Node n in _hero.GetTree().GetNodesInGroup("enemies"))
            if (n is BaseEnemy e && !e.Dead && e.GlobalPosition.DistanceTo(_hero.GlobalPosition) <= HuntRange) foes.Add(e);
        Vector2 at = _hero.GlobalPosition;
        foes.Sort((a, b) => a.GlobalPosition.DistanceSquaredTo(at).CompareTo(b.GlobalPosition.DistanceSquaredTo(at)));
        if (foes.Count > count) foes.RemoveRange(count, foes.Count - count);
        return foes;
    }
}

/// <summary>
/// The Mummer's wisp and the Tithe Warden's thrown coins: flies at its foe and always arrives. If the foe dies first
/// it turns to the nearest one left, or fades. It circles a boss that can't be hurt right now until it can.
/// </summary>
public partial class HuntingSpark : Node2D
{
    public HeroElement Element;
    public float Damage;
    public string Label;
    public HitWeight Weight;
    public BaseEnemy Target;
    /// <summary>Sets off at an angle, so three coins fan out (radians).</summary>
    public float Side;
    /// <summary>Sparks thrown together share a number and stand their words above each other (see PowerHit, HitContext).</summary>
    public int Volley, Row;

    private const float MaxLife = 2.5f;
    private Vector2 _velocity;
    private float _t;

    public override void _Ready()
    {
        ZIndex = 6;
        Material = RoomLighting.Unlit;
        AddToGroup("hero_sparks");
        Vector2 to = IsInstanceValid(Target) ? Target.GlobalPosition - GlobalPosition : Vector2.Up;
        _velocity = to.Normalized().Rotated(Side) * 220f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        if (!IsInstanceValid(Target) || Target.IsQueuedForDeletion() || Target.Dead) Target = Items.ItemEffects.Nearest(GlobalPosition, 300f);
        if (Target == null || _t > MaxLife) { QueueFree(); return; }

        Vector2 to = Target.GlobalPosition - GlobalPosition;
        // Speeds up and steers harder the longer it flies, so it can't circle its foe
        float speed = 220f + 500f * _t;
        _velocity = _velocity.Lerp(to.Normalized() * speed, Mathf.Min(1f, dt * (6f + 24f * _t)));
        if (!Target.IsInvulnerable && to.Length() <= Mathf.Max(12f, speed * dt))
        {
            HeroPowers.Strike(Target, Damage, Element, Label, Weight, _velocity, Volley, Row);
            QueueFree();
            return;
        }
        GlobalPosition += _velocity * dt;
        Rotation = _velocity.Angle();
        QueueRedraw();
    }

    public override void _Draw() => ElementArt.DrawHunter(this, Element, _t);
}
