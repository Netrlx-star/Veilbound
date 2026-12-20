using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// One foot that stays planted on the floor while the body moves over it, then steps. When the body
/// pulls the planted foot more than <see cref="Threshold"/> from its rest spot, it steps along an arc
/// (about <see cref="StepTime"/>) to the rest spot plus a little of the body's velocity, so it lands
/// ahead, not behind. The landing spot follows the rest spot during the step, so the foot lands where
/// the body is now, not where it was when the step began. Positions are in one space chosen by the
/// owner (usually world pixels).
/// </summary>
public sealed class LegStepper
{
    public float Threshold { get; set; } = 18f;
    public float StepTime { get; set; } = 0.18f;
    /// <summary>Seconds of body velocity added to the landing spot (capped at <see cref="MaxLead"/> thresholds).</summary>
    public float Predict { get; set; } = 0.12f;
    public float MaxLead { get; set; } = 0.6f;

    /// <summary>Where the foot is drawn now.</summary>
    public Vector2 Foot { get; private set; }
    /// <summary>Where the foot stands (the landing spot while stepping).</summary>
    public Vector2 Planted { get; private set; }
    public bool Stepping { get; private set; }
    /// <summary>0..1 height of the step's arc (0 while planted).</summary>
    public float Lift { get; private set; }
    /// <summary>Steps taken so far (tests).</summary>
    public int Steps { get; private set; }
    /// <summary>Times the foot was put down instantly by <see cref="Plant"/> (tests).</summary>
    public int Plants { get; private set; }

    private Vector2 _from, _lead;
    private float _t, _duration = 0.18f;

    public LegStepper(Vector2 start)
    {
        Foot = Planted = start;
    }

    /// <summary>How far the planted foot is from its rest spot.</summary>
    public float Pull(Vector2 rest) => (Planted - rest).Length();

    /// <summary>How far past its threshold the foot has been pulled (0 if not, or while stepping).</summary>
    public float Excess(Vector2 rest) => Stepping ? 0f : Mathf.Max(0f, Pull(rest) - Threshold);

    /// <summary>Starts a step toward the rest spot; <paramref name="duration"/> overrides <see cref="StepTime"/> (a quicker step at speed).</summary>
    public void BeginStep(Vector2 rest, Vector2 velocity, float duration = -1f)
    {
        _duration = duration > 0f ? duration : StepTime;
        _lead = (velocity * Predict).LimitLength(Threshold * MaxLead);
        _from = Planted;
        Planted = rest + _lead;
        _t = 0f;
        Stepping = true;
        Steps++;
    }

    /// <summary>Advances a step in flight; <paramref name="rest"/> is the rest spot this frame.</summary>
    public void Tick(float dt, Vector2 rest)
    {
        if (!Stepping) { Foot = Planted; Lift = 0f; return; }
        Planted = rest + _lead;                    // keep aiming where the body is now
        _t = Mathf.Min(1f, _t + dt / Mathf.Max(0.01f, _duration));
        float eased = _t * _t * (3f - 2f * _t);   // smoothstep: lift off and set down gently
        Foot = _from.Lerp(Planted, eased);
        Lift = Mathf.Sin(_t * Mathf.Pi);
        if (_t >= 1f) { Stepping = false; Foot = Planted; Lift = 0f; }
    }

    /// <summary>Puts the foot down at once (spawn, teleport).</summary>
    public void Plant(Vector2 at)
    {
        Foot = Planted = at;
        Stepping = false;
        Lift = 0f;
        Plants++;
    }
}

/// <summary>
/// Coordinates a set of <see cref="LegStepper"/>s in alternating groups (a spider's tetrapod gait:
/// one group of feet steps while the other stays down). A group lifts only when no foot is in the
/// air; the group pulled furthest goes, and all of its feet pulled past half a threshold step
/// together, so the group also lands together and the other group always gets its turn. At speed
/// the steps get quicker (down to <see cref="MinStepTime"/>) so the feet keep up. When the body jumps
/// in one frame (a teleport), or a foot is left absurdly far behind, the feet are put down at their
/// rest spots at once.
/// </summary>
public sealed class LegGait
{
    public LegStepper[] Legs { get; }
    private readonly int[] _group;
    private readonly int _groups;
    private readonly Vector2[] _lastRest;
    private bool _hasLastRest;

    /// <summary>A foot farther than this many thresholds from rest is re-planted instantly (a safety net).</summary>
    public float SnapFactor { get; set; } = 8f;
    /// <summary>A body jump of more than this many thresholds in one frame counts as a teleport.</summary>
    public float TeleportFactor { get; set; } = 2.5f;
    public float MinStepTime { get; set; } = 0.06f;

    /// <summary>Teleports detected (tests).</summary>
    public int Teleports { get; private set; }
    /// <summary>Feet re-planted by the safety net (tests; should stay 0 in normal walking).</summary>
    public int SafetyPlants { get; private set; }

    public LegGait(LegStepper[] legs, int[] groups)
    {
        Legs = legs;
        _group = groups;
        _lastRest = new Vector2[legs.Length];
        foreach (int g in groups) _groups = Mathf.Max(_groups, g + 1);
    }

    public int GroupOf(int leg) => _group[leg];

    /// <summary>True when legs of two different groups are in the air at the same time (never, by design).</summary>
    public bool GroupsOverlap()
    {
        int airborne = -1;
        for (int i = 0; i < Legs.Length; i++)
        {
            if (!Legs[i].Stepping) continue;
            if (airborne >= 0 && airborne != _group[i]) return true;
            airborne = _group[i];
        }
        return false;
    }

    /// <summary>The step length to use at a body speed: about the time it takes to cross one threshold.</summary>
    public float StepTimeFor(float speed)
    {
        float baseTime = Legs[0].StepTime;
        return speed > 1f ? Mathf.Clamp(Legs[0].Threshold / speed, MinStepTime, baseTime) : baseTime;
    }

    /// <summary>
    /// One frame: <paramref name="rests"/> are where the feet belong now, <paramref name="velocity"/>
    /// is the body's real velocity (measured on the physics tick, not per render frame).
    /// </summary>
    public void Update(Vector2[] rests, Vector2 velocity, float dt)
    {
        // Teleport: the body jumped this frame, so put every foot down where it belongs
        if (_hasLastRest)
        {
            float jump = 0f;
            for (int i = 0; i < Legs.Length; i++) jump = Mathf.Max(jump, (rests[i] - _lastRest[i]).Length());
            if (jump > Legs[0].Threshold * TeleportFactor)
            {
                Teleports++;
                for (int i = 0; i < Legs.Length; i++) Legs[i].Plant(rests[i]);
            }
        }
        for (int i = 0; i < Legs.Length; i++)
        {
            if (Legs[i].Pull(rests[i]) > Legs[i].Threshold * SnapFactor) { SafetyPlants++; Legs[i].Plant(rests[i]); }
            _lastRest[i] = rests[i];
        }
        _hasLastRest = true;

        bool anyAirborne = false;
        foreach (var leg in Legs) anyAirborne |= leg.Stepping;
        if (!anyAirborne)
        {
            int best = -1;
            float bestNeed = 0f;
            for (int g = 0; g < _groups; g++)
            {
                float need = 0f;
                for (int i = 0; i < Legs.Length; i++) if (_group[i] == g) need += Legs[i].Excess(rests[i]);
                if (need > bestNeed) { bestNeed = need; best = g; }
            }
            if (best >= 0)
            {
                float stepTime = StepTimeFor(velocity.Length());
                for (int i = 0; i < Legs.Length; i++)
                    if (_group[i] == best && Legs[i].Pull(rests[i]) > Legs[i].Threshold * 0.5f)
                        Legs[i].BeginStep(rests[i], velocity, stepTime);
            }
        }

        for (int i = 0; i < Legs.Length; i++) Legs[i].Tick(dt, rests[i]);
    }
}
