using System.Globalization;
using Godot;

namespace Veilbound.Bosses.Rig;

/// <summary>
/// Scene-free checks of the rig toolkit for the GDScript tests
/// (<c>load("res://scripts/bosses/rig/RigLab.cs").new()</c>). Results come back as numbers or
/// invariant-culture strings.
/// </summary>
public partial class RigLab : RefCounted
{
    private static string Inv(System.FormattableString s) => System.FormattableString.Invariant(s);

    /// <summary>A spring stepped at 60 Hz from 0 toward 1 for <paramref name="seconds"/>: "final,max,min".</summary>
    public string Spring(float f, float z, float r, float seconds)
    {
        var s = new SecondOrderDynamics(f, z, r, 0f);
        float max = 0f, min = 0f;
        for (int i = 0; i < (int)(seconds * 60f); i++)
        {
            float v = s.Update(1f / 60f, 1f);
            max = Mathf.Max(max, v);
            min = Mathf.Min(min, v);
        }
        return Inv($"{s.Value:0.0000},{max:0.0000},{min:0.0000}");
    }

    /// <summary>Spring stability with a huge step (a slow frame): the value stays finite and near the target.</summary>
    public float SpringBigStep(float f, float z, float r)
    {
        var s = new SecondOrderDynamics(f, z, r, 0f);
        for (int i = 0; i < 20; i++) s.Update(0.5f, 1f);
        return s.Value;
    }

    /// <summary>Two-bone IK: "upperLength,lowerLength,endToReach,bendSide" for a chain at (0,0).</summary>
    public string Ik(Vector2 target, float upper, float lower, float bend)
    {
        Vector2 end = TwoBoneIk.Reach(Vector2.Zero, target, upper, lower);
        Vector2 joint = TwoBoneIk.Solve(Vector2.Zero, end, upper, lower, bend);
        float side = Mathf.Sign(end.Cross(joint));
        return Inv($"{joint.Length():0.000},{joint.DistanceTo(end):0.000},{end.DistanceTo(target):0.000},{side:0}");
    }

    /// <summary>A 10-link chain whose anchor swings around hard for 3 s: "maxStretch,anchorError,maxSlack".</summary>
    public string Chain()
    {
        var c = new VerletChain(new Vector2(0f, 20f), 10, 6f);
        float worst = 0f, slack = 0f;
        for (int i = 0; i < 180; i++)
        {
            var anchor = new Vector2(Mathf.Sin(i * 0.1f) * 60f, Mathf.Cos(i * 0.07f) * 20f);
            c.Update(1f / 60f, anchor);
            worst = Mathf.Max(worst, c.MaxStretch());
            for (int k = 0; k < c.Points.Length - 1; k++)
                slack = Mathf.Max(slack, (c.SegmentLength - c.Points[k].DistanceTo(c.Points[k + 1])) / c.SegmentLength);
        }
        var last = new Vector2(Mathf.Sin(179 * 0.1f) * 60f, Mathf.Cos(179 * 0.07f) * 20f);
        return Inv($"{worst:0.0000},{c.Points[0].DistanceTo(last):0.0000},{slack:0.0000}");
    }

    /// <summary>
    /// Eight legs in two groups (like the Weaver) under a body moving along x at <paramref name="speed"/>
    /// px/s for <paramref name="seconds"/>, stepped at <paramref name="fps"/>. <paramref name="jitter"/>
    /// starts the feet up to that many px off their rest spots (out of sync); <paramref name="squash"/>
    /// squeezes the body by that fraction halfway through for 0.4 s (like a scale tween).
    /// Returns "steps,overlapFrames,maxPull,slideFrames,safetyPlants,teleports,minGroupSteps":
    /// maxPull is the farthest a drawn foot got from its rest spot; slideFrames counts frames in which a
    /// foot that stayed planted moved; minGroupSteps is the step count of the group that stepped least.
    /// </summary>
    public string Gait(float speed, float seconds, float threshold, float fps = 60f, float jitter = 0f, float squash = 0f)
    {
        var rests = new Vector2[8];
        var offsets = new Vector2[8];
        var legs = new LegStepper[8];
        var groups = new int[8];
        var rng = new System.Random(7);
        for (int k = 0; k < 8; k++)
        {
            offsets[k] = new Vector2(k < 4 ? -25f : 25f, -24f + (k % 4) * 14f);
            var start = offsets[k] + new Vector2((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1)) * jitter;
            legs[k] = new LegStepper(start) { Threshold = threshold, StepTime = 0.18f };
            groups[k] = (k < 4) == (k % 4 % 2 == 0) ? 0 : 1;
        }
        var gait = new LegGait(legs, groups);
        Vector2 body = Vector2.Zero, vel = new(speed, 0f);
        float dt = 1f / fps;
        int overlap = 0, slide = 0, frames = (int)(seconds * fps);
        float maxPull = 0f;
        var prevFoot = new Vector2[8];
        var prevSteps = new int[8];
        var prevPlants = new int[8];
        var wasPlanted = new bool[8];
        for (int f = 0; f < frames; f++)
        {
            body += vel * dt;
            float t = f * dt, mid = seconds * 0.5f;
            float scale = squash > 0f && t >= mid && t < mid + 0.4f ? 1f - squash * Mathf.Sin((t - mid) / 0.4f * Mathf.Pi) : 1f;
            for (int k = 0; k < 8; k++)
            {
                rests[k] = body + offsets[k] * new Vector2(scale, 1f);
                wasPlanted[k] = !legs[k].Stepping; prevFoot[k] = legs[k].Foot; prevSteps[k] = legs[k].Steps; prevPlants[k] = legs[k].Plants;
            }
            gait.Update(rests, vel, dt);
            if (gait.GroupsOverlap()) overlap++;
            for (int k = 0; k < 8; k++)
            {
                maxPull = Mathf.Max(maxPull, legs[k].Foot.DistanceTo(rests[k]));
                if (wasPlanted[k] && !legs[k].Stepping && legs[k].Steps == prevSteps[k] && legs[k].Plants == prevPlants[k] &&
                    legs[k].Foot.DistanceTo(prevFoot[k]) > 0.001f) slide++;
            }
        }
        int steps = 0, g0 = 0, g1 = 0;
        for (int k = 0; k < 8; k++) { steps += legs[k].Steps; if (groups[k] == 0) g0 += legs[k].Steps; else g1 += legs[k].Steps; }
        return Inv($"{steps},{overlap},{maxPull:0.00},{slide},{gait.SafetyPlants},{gait.Teleports},{Mathf.Min(g0, g1)}");
    }

    /// <summary>
    /// The gait over speeds 20..200 px/s at 30, 60 and 144 fps, with out-of-sync feet and a squash:
    /// "worstExcess,overlaps,slides,safetyPlants,teleports,starved,worstSpeed,worstFps". worstExcess is the largest
    /// (maxPull - one frame of travel) in thresholds; starved counts runs where a group never stepped.
    /// </summary>
    public string GaitSweep(float threshold)
    {
        float worst = 0f, worstSpeed = 0f, worstFps = 0f;
        int overlaps = 0, slides = 0, safety = 0, teleports = 0, starved = 0;
        foreach (float fps in new[] { 30f, 60f, 144f })
            for (float speed = 20f; speed <= 200f; speed += 20f)
            {
                var r = Gait(speed, 3f, threshold, fps, 4f, 0.25f).Split(',');
                float pull = float.Parse(r[2], CultureInfo.InvariantCulture);
                float excess = (pull - speed / fps) / threshold;
                if (excess > worst) { worst = excess; worstSpeed = speed; worstFps = fps; }
                overlaps += int.Parse(r[1]); slides += int.Parse(r[3]); safety += int.Parse(r[4]); teleports += int.Parse(r[5]);
                if (int.Parse(r[6]) == 0) starved++;
            }
        return Inv($"{worst:0.000},{overlaps},{slides},{safety},{teleports},{starved},{worstSpeed:0},{worstFps:0}");
    }

    public float QuantizeAngle(float angle, int steps) => PixelSnap.QuantizeAngle(angle, steps);
    public int FrameForAngle(float angle, int frames) => PixelSnap.FrameForAngle(angle, frames);
}
