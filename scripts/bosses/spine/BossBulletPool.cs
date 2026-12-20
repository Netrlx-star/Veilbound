using System.Collections.Generic;
using Godot;
using Veilbound.Enemies;

namespace Veilbound.Bosses.Spine;

/// <summary>
/// Reused enemy bullets for a boss fight: bullets that hit a wall, the player, expire or get cleared
/// go back to the pool instead of being freed, so a dense pattern doesn't create and destroy
/// hundreds of nodes. Up to <see cref="Capacity"/> bullets are pooled; past that, extra bullets are
/// plain (freed normally). Other code may still free a pooled bullet outright (items that erase
/// shots): the pool notices and replaces it. Lives as a child of its boss and frees its bullets
/// when the boss is gone.
/// </summary>
public partial class BossBulletPool : Node
{
    public const int Capacity = 256;
    private const int Prewarm = 48;

    private static PackedScene _scene;
    private readonly List<EnemyProjectile> _all = new();
    private readonly Stack<EnemyProjectile> _free = new();

    /// <summary>Pooled bullets that exist (in use or waiting).</summary>
    public int Created { get { Prune(); return _all.Count; } }

    /// <summary>Pooled bullets waiting to be used.</summary>
    public int Available
    {
        get
        {
            int n = 0;
            foreach (var p in _free) if (IsInstanceValid(p)) n++;
            return n;
        }
    }

    public override void _Ready()
    {
        Name = "BossBulletPool";
        _scene ??= GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
        // A first batch up front, so the first patterns don't create nodes mid-fight
        CallDeferred(MethodName.Warm, Prewarm);
    }

    private void Warm(int count)
    {
        for (int i = 0; i < count && _all.Count < Capacity; i++) _free.Push(Create());
    }

    private EnemyProjectile Create()
    {
        var p = _scene.Instantiate<EnemyProjectile>();
        p.Pool = this;
        p.StartParked = true;
        GetTree().CurrentScene?.AddChild(p);
        _all.Add(p);
        return p;
    }

    /// <summary>A bullet ready to launch (parked until <see cref="EnemyProjectile.Launch"/>).</summary>
    public EnemyProjectile Get()
    {
        while (_free.Count > 0)
        {
            var p = _free.Pop();
            if (IsInstanceValid(p) && !p.IsQueuedForDeletion()) return p;
        }
        Prune();
        if (_all.Count < Capacity) return Create();

        // Pool exhausted: a plain bullet, freed as usual
        var extra = _scene.Instantiate<EnemyProjectile>();
        extra.StartParked = true;
        GetTree().CurrentScene?.AddChild(extra);
        return extra;
    }

    /// <summary>Takes a bullet back (called by the bullet when it despawns).</summary>
    public void Return(EnemyProjectile p)
    {
        if (!IsInstanceValid(p) || p.IsParked) return;
        p.Park();
        _free.Push(p);
    }

    /// <summary>Sends every bullet in flight back to the pool.</summary>
    public void ReturnAll()
    {
        foreach (var p in _all.ToArray())
            if (IsInstanceValid(p) && !p.IsParked) Return(p);
    }

    private void Prune() => _all.RemoveAll(p => !IsInstanceValid(p) || p.IsQueuedForDeletion());

    public override void _ExitTree()
    {
        foreach (var p in _all)
            if (IsInstanceValid(p)) p.QueueFree();
        _all.Clear();
        _free.Clear();
    }
}
