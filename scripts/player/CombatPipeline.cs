using Godot;
using System.Collections.Generic;
using Veilbound.Enemies;

namespace Veilbound.Player;

/// <summary>What dealt a hit.</summary>
/// <summary>How a player projectile is drawn.</summary>
public enum ProjectileLook { Tear, Echo, Moth, Mote, Fireball, Ember }

public enum HitSource
{
    Tear,       // ranged projectile
    Blade,      // melee sword arc
    BladeEcho,  // the crescent wave a melee slash sends out when the hero holds projectile relics
    Proc        // damage caused by another hit's effect (explosions, chains…)
}

/// <summary>
/// One hit on one enemy, passed through <see cref="CombatPipeline"/>. Listeners of
/// GameEvents.PreHit may change Damage or add statuses before it lands.
/// </summary>
public class HitContext
{
    public float Damage;
    /// <summary>Stated by powers and special sources; null: worked out from the attack (HitWeights.Of).</summary>
    public Systems.HitWeight? Weight;
    public HitSource Source;
    public Vector2 Direction = Vector2.Right;
    public float Knockback;
    public List<StatusEffectType> Statuses = new();
    public float StatusDuration = 3.5f;
    /// <summary>Status damage per tick as a share of the hit's damage.</summary>
    public float StatusPotency = 0.4f;

    // ── Proc guard: stops effects from triggering each other forever ──
    /// <summary>How strongly this hit may trigger on-hit effects (1 = fully, 0 = never).</summary>
    public float ProcCoefficient = 1f;
    /// <summary>0 for a hit the player made; +1 for each effect in the chain that caused it.</summary>
    public int ProcDepth;

    /// <summary>The hero's own attack that made this hit; null for echoes, shards, familiars and effects (see HeroPowers).</summary>
    public HeroAttack Attack;
    /// <summary>What the damage counts as when it isn't the hero's own attack.</summary>
    public Systems.DamageSource From = Systems.DamageSource.Relics;
    /// <summary>Colour and shape of the hit effect (null = the plain sparks).</summary>
    public Systems.HeroElement Element;
    /// <summary>The Stormcantor's arc found a second foe, so the first gets no Grounding spark.</summary>
    public bool Arced;
    /// <summary>Shown with the damage instead of a plain number ("ICEBREAK! 13").</summary>
    public string Label;
    /// <summary>Labels that come together stand above each other: 0 is the lowest.</summary>
    public int LabelRow;
    /// <summary>A bleeding foe bursts at once (the Anvil's held cut).</summary>
    public bool Ruptures;
    /// <summary>What the foe really lost: 0 if it couldn't be hurt. Known once the hit has landed.</summary>
    public float Dealt;

    /// <summary>Set by a PreHit listener to stop the hit entirely.</summary>
    public bool Cancelled;

    /// <summary>True when on-hit effects may react to this hit.</summary>
    public bool CanProc => ProcCoefficient > 0f && ProcDepth < CombatPipeline.MaxProcDepth;

    /// <summary>A follow-up hit caused by this one (one step deeper in the chain).</summary>
    public HitContext Chain(float damage, float procCoefficient = 0.5f) => new()
    {
        Damage = damage, Source = HitSource.Proc, Direction = Direction, Knockback = 0f,
        ProcCoefficient = procCoefficient, ProcDepth = ProcDepth + 1
    };
}

/// <summary>
/// The single path every player hit takes: tears, the sword arc, the Blade Echo and item procs.
/// Because melee and ranged share it, on-hit items and synergies work for every hero.
/// </summary>
public static class CombatPipeline
{
    /// <summary>Effects may chain at most this deep (a hit → its proc → that proc's proc stops here).</summary>
    public const int MaxProcDepth = 2;

    /// <summary>Applies a hit to an enemy. Returns the damage dealt (0 if cancelled).</summary>
    public static float HitEnemy(BaseEnemy enemy, HitContext ctx)
    {
        if (enemy == null || ctx == null || enemy.Dead) return 0f;

        if (ctx.CanProc) Systems.GameEvents.RaisePreHit(enemy, ctx);
        if (ctx.Cancelled) return 0f;

        // A refused hit (a boss in its intro, a phase change, a veil) carries no statuses, knockback or healing
        if (enemy.IsInvulnerable) { enemy.TakeHit(ctx.Damage, new(Systems.HitWeight.Light, Systems.DamageSource.None)); return 0f; }

        var player = PlayerController.Instance;
        float damage = ctx.Damage;

        // Glacial Lance synergy: hits on slowed foes shatter for +75%
        if (player != null && player.Stats.HasGlacialLance && ctx.Source != HitSource.Proc &&
            enemy.StatusManager != null && enemy.StatusManager.HasEffect(StatusEffectType.Slow))
        {
            damage *= 1.75f;
            UI.FloatingCombatText.Spawn(enemy.GetTree().CurrentScene, enemy.GlobalPosition + new Vector2(0, -18), "SHATTER",
                new Color(0.6f, 0.9f, 1.0f), true);
        }

        enemy.HitElement = ctx.Element ?? ctx.Attack?.Element;
        float dealt = enemy.TakeHit(damage, new(ctx.Weight ?? Systems.HitWeights.Of(ctx, damage), ctx.Attack != null ? Systems.DamageSource.Attack : ctx.From, ctx.Direction, enemy.HitElement, ctx.Source, ctx.Label == null));
        ctx.Dealt = dealt;
        if (ctx.Label != null && dealt > 0f && enemy.ShowsDamageNumbers)
            UI.FloatingCombatText.SpawnPower(enemy.GetTree().CurrentScene, enemy.OverHead + new Vector2(0, -20f * ctx.LabelRow),
                $"{ctx.Label} {Mathf.Max(1, Mathf.RoundToInt(dealt))}", ctx.Element?.Color ?? Colors.White);
        if (ctx.Knockback > 0f) enemy.ApplyKnockback(ctx.Direction, ctx.Knockback);

        foreach (var status in ctx.Statuses)
            if (status != StatusEffectType.None)
            {
                float potency = ctx.StatusPotency * (status == StatusEffectType.Burn ? (player?.Stats.BurnPotencyMult ?? 1f) : 1f);
                enemy.StatusManager?.ApplyEffect(status, ctx.StatusDuration, ctx.Damage * potency);
            }
        if (ctx.Ruptures) enemy.StatusManager?.Rupture();
        enemy.HitElement = null;   // only now: the Bladesmith's Rupture bursts in a status and shows his element too

        // Bloodbound Rally: the hero's own attacks win back recently lost health, each once (echoes, shards and familiars have none)
        if (ctx.Attack is { StruckBack: false } own && dealt > 0f && player?.Stats.RallyHealth > 0)
        {
            own.StruckBack = true;
            player.StrikeBack(player.Rally.Worth(ctx.Source == HitSource.Blade, own.Charged) * own.Swings);
        }

        ctx.Damage = damage;
        if (ctx.CanProc) Systems.GameEvents.RaiseEnemyHit(enemy, ctx);
        if (ctx.Attack != null) player?.Powers.OnHit(enemy, ctx);
        return damage;
    }
}
