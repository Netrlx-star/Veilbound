using Godot;
using System.Collections.Generic;

namespace Veilbound.Player;

/// <summary>All tears of one shot of the Hanging Stars Path.</summary>
public sealed class StarShot
{
    public List<Projectile> Tears { get; } = new();
    public bool Hangs => Tears.Exists(t => GodotObject.IsInstanceValid(t) && t.Hangs);
}

/// <summary>
/// The Wanderer's Path, Hanging Stars: a shot stops on its way and hangs there. When the hero stops attacking, all fly back to where they are now.
/// One that hangs too long goes out without coming back, and so does the oldest when there are too many: holding the button loses half the damage.
/// </summary>
public sealed class HangingStars
{
    /// <summary>Damage on each way, and how far a shot flies before it hangs, both as a share of the ordinary tear's.</summary>
    public const float Share = 0.6f, Reach = 0.6f;
    public const float HangTime = 2.5f, CallAfter = 0.25f, HomeSpeed = 1.25f;
    public const int Most = 6;

    private readonly PlayerController _hero;
    private readonly List<StarShot> _shots = new();   // the oldest first
    private float _idle;
    private bool _heard;   // the sound comes once each time the hero stops

    public HangingStars(PlayerController hero) => _hero = hero;

    /// <summary>The hero has stopped attacking: whatever hangs flies home.</summary>
    public bool Called { get; private set; }
    public int Hanging => _shots.FindAll(s => s.Hangs).Count;

    public StarShot Begin()
    {
        _shots.RemoveAll(s => !s.Tears.Exists(GodotObject.IsInstanceValid));
        var shot = new StarShot();
        _shots.Add(shot);
        return shot;
    }

    public void Tick(float delta, bool attacking)
    {
        _idle = attacking ? 0f : _idle + delta;
        Called = _idle >= CallAfter;
        if (!Called) _heard = false;
    }

    /// <summary>A star flies home.</summary>
    public void Turned()
    {
        if (_heard) return;
        _heard = Called;
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.StarsHome);
    }

    /// <summary>A tear has just stopped. One shot too many: the oldest makes room.</summary>
    public void Stopped()
    {
        if (Hanging > Most) LetGo(_shots.Find(s => s.Hangs));
    }

    /// <summary>These have hung long enough. With the Returning Sickle they come home, else they go out.</summary>
    public void LetGo(StarShot shot)
    {
        bool home = _hero.Stats.Behaviours.Contains("boomerang");
        foreach (var tear in shot.Tears)
            if (GodotObject.IsInstanceValid(tear) && tear.Hangs) { if (home) tear.GoHome(); else tear.GoOut(); }
    }

    /// <summary>Another room: nothing follows the hero there.</summary>
    public void Clear()
    {
        foreach (var shot in _shots)
            foreach (var tear in shot.Tears)
                if (GodotObject.IsInstanceValid(tear)) tear.QueueFree();
        _shots.Clear();
    }
}
