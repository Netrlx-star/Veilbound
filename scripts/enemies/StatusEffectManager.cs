using Godot;
using System.Collections.Generic;

namespace Veilbound.Enemies;

public enum StatusEffectType
{
    None,
    Poison, // Toxic DoT: deals damage every 0.7s, sickly green glow
    Burn,   // Fiery DoT: rapid ticking damage, fiery orange glow
    Slow,   // Frost/Web: cuts movement speed & projectile speed by 45%, cyan glow
    Bleed,  // Blood rupture: stacks up to 3; on 3rd stack explodes for 12 burst damage
    Freeze  // Frozen solid / stunned: cannot move for the duration, pale ice glow (items, not relic tears)
}

public class ActiveStatus
{
    public StatusEffectType Type;
    public float Duration;
    public float TickTimer;
    public float DamagePerTick;
    public int Stacks;
    /// <summary>A power's chill, not a relic's: relics that look for slowed foes to freeze ignore it.</summary>
    public bool Weak;
}

/// <summary>
/// Status effect controller that runs on enemies.
/// Manages Poison, Burn, Slow, and Bleed stack effects, color modulation, and damage ticks.
/// </summary>
public partial class StatusEffectManager : Node
{
    private readonly Dictionary<StatusEffectType, ActiveStatus> _activeEffects = new();
    private BaseEnemy _enemy;
    private Sprite2D _sprite;
    private HBoxContainer _statusTray;
    private float _originalSpeed;

    public override void _Ready()
    {
        _enemy = GetParent<BaseEnemy>();
        _sprite = _enemy?.GetNodeOrNull<Sprite2D>("Sprite2D");
        if (_enemy != null)
        {
            _originalSpeed = _enemy.MoveSpeed;

            _statusTray = new HBoxContainer
            {
                Alignment = BoxContainer.AlignmentMode.Center,
                Position = new Vector2(-50, -30),
                Size = new Vector2(100, 16),
                ZIndex = 20
            };
            _statusTray.AddThemeConstantOverride("separation", 4);
            _enemy.AddChild(_statusTray);
        }
    }

    public bool HasEffect(StatusEffectType type) => _activeEffects.ContainsKey(type);

    /// <summary>Slowed by a relic, not only by a hero power's chill.</summary>
    public bool HasRelicSlow => _activeEffects.TryGetValue(StatusEffectType.Slow, out var slow) && !slow.Weak;

    /// <summary>A short slow from a hero power. It never replaces or lengthens a relic's.</summary>
    public void ApplyChill(float duration)
    {
        if (HasRelicSlow) return;
        ApplyEffect(StatusEffectType.Slow, duration, 0f);
        if (_activeEffects.TryGetValue(StatusEffectType.Slow, out var slow)) slow.Weak = true;
    }

    // ── What a hero's power has counted on this foe (Icebreak's hits, Reckoning's marks) ──
    private float _countTimer;
    private Systems.HeroElement _countElement;
    /// <summary>Hits or marks counted so far; fades HeroPowers.CountTime after the last.</summary>
    public int PowerCount { get; private set; }

    /// <summary>Counts one more, up to a most, and returns the count.</summary>
    public int AddPowerCount(Systems.HeroElement element, int max)
    {
        PowerCount = Mathf.Min(max, PowerCount + 1);
        _countTimer = Player.HeroPowers.CountTime;
        _countElement = element;
        UpdateStatusBadges();
        return PowerCount;
    }

    public void ClearPowerCount()
    {
        if (PowerCount == 0) return;
        PowerCount = 0;
        UpdateStatusBadges();
    }

    public void RefreshBaseSpeed(float newBaseSpeed)
    {
        _originalSpeed = newBaseSpeed;
    }

    /// <summary>What the 3rd stack of Bleed bursts for.</summary>
    public const float RuptureDamage = 12f;

    public void ApplyEffect(StatusEffectType type, float duration, float damagePerTick = 1.0f)
    {
        if (_enemy == null || type == StatusEffectType.None) return;

        if (_activeEffects.TryGetValue(type, out var existing))
        {
            existing.Duration = Mathf.Max(existing.Duration, duration);
            existing.Weak = false;
            if (type == StatusEffectType.Bleed)
            {
                existing.Stacks++;
                if (existing.Stacks >= 3)
                {
                    // Bleed rupture burst!
                    float burst = _enemy.TakeDamage(RuptureDamage, false);
                    ShowDamage(burst, new Color(0.95f, 0.2f, 0.3f), true, $"RUPTURE! {Mathf.Max(1, Mathf.RoundToInt(burst))}");
                    Systems.CameraShaker.Shake(0.22f);
                    _activeEffects.Remove(type);
                    UpdateModulation();
                    return;
                }
            }
        }
        else
        {
            _activeEffects[type] = new ActiveStatus
            {
                Type = type,
                Duration = duration,
                TickTimer = 0.0f,
                DamagePerTick = damagePerTick,
                Stacks = 1
            };
        }

        UpdateModulation();
    }

    /// <summary>The number for damage that was really dealt; nothing when it was all held back.</summary>
    private void ShowDamage(float dealt, Color color, bool crit = false, string text = "")
    {
        if (dealt > 0f && _enemy.ShowsDamageNumbers)
            UI.FloatingCombatText.Spawn(GetTree().CurrentScene, _enemy.GlobalPosition, dealt, color, crit, text);
    }

    public override void _Process(double delta)
    {
        // Paused while the enemy can't be hurt (a boss's phase change): no damage numbers for damage that isn't dealt
        if (_enemy == null || _enemy.IsInvulnerable) return;
        if (PowerCount > 0 && (_countTimer -= (float)delta) <= 0f) ClearPowerCount();
        if (_activeEffects.Count == 0) return;

        var expired = new List<StatusEffectType>();

        ApplySpeed();

        foreach (var kvp in _activeEffects)
        {
            var effect = kvp.Value;
            effect.Duration -= (float)delta;
            effect.TickTimer += (float)delta;

            float tickInterval = effect.Type == StatusEffectType.Burn ? 0.40f : 0.75f;

            if (effect.TickTimer >= tickInterval)
            {
                effect.TickTimer = 0.0f;
                // Deal DoT damage with themed floating text
                if (effect.Type == StatusEffectType.Poison)
                {
                    ShowDamage(_enemy.TakeDamage(effect.DamagePerTick, false), new Color(0.35f, 0.95f, 0.35f));
                }
                else if (effect.Type == StatusEffectType.Burn)
                {
                    ShowDamage(_enemy.TakeDamage(effect.DamagePerTick, false), new Color(1.0f, 0.55f, 0.15f));
                }
            }

            if (effect.Duration <= 0)
            {
                expired.Add(kvp.Key);
            }
        }

        foreach (var type in expired)
        {
            _activeEffects.Remove(type);
        }

        if (expired.Count > 0)
        {
            ApplySpeed();   // now: with no effect left, nothing runs next frame to give the speed back
            UpdateModulation();
        }
    }

    /// <summary>Freeze stops the enemy, Slow cuts its speed; with neither it moves at full speed.</summary>
    private void ApplySpeed()
    {
        _enemy.MoveSpeed = HasEffect(StatusEffectType.Freeze) ? 0f
            : HasEffect(StatusEffectType.Slow) ? _originalSpeed * 0.55f
            : _originalSpeed;
    }

    private void UpdateModulation()
    {
        if (_sprite == null) return;

        if (_activeEffects.ContainsKey(StatusEffectType.Freeze))
        {
            _sprite.Modulate = new Color(0.78f, 0.92f, 1.0f); // Frozen pale ice
        }
        else if (_activeEffects.ContainsKey(StatusEffectType.Poison))
        {
            _sprite.Modulate = new Color(0.4f, 1.0f, 0.4f); // Sickly Green
        }
        else if (_activeEffects.ContainsKey(StatusEffectType.Burn))
        {
            _sprite.Modulate = new Color(1.0f, 0.55f, 0.2f); // Flaming Orange
        }
        else if (_activeEffects.ContainsKey(StatusEffectType.Slow))
        {
            _sprite.Modulate = new Color(0.4f, 0.85f, 1.0f); // Frost Cyan
        }
        else if (_activeEffects.ContainsKey(StatusEffectType.Bleed))
        {
            _sprite.Modulate = new Color(0.95f, 0.25f, 0.35f); // Crimson Bleed
        }
        else
        {
            _sprite.Modulate = _enemy?.BaseSpriteTint ?? Colors.White;
        }

        UpdateStatusBadges();
    }

    private void UpdateStatusBadges()
    {
        if (_statusTray == null) return;

        // Clear existing badge labels
        foreach (Node child in _statusTray.GetChildren())
        {
            child.QueueFree();
        }

        if (PowerCount > 0 && _countElement != null)
        {
            var count = new Label { Text = new string('◆', PowerCount) };
            count.AddThemeFontSizeOverride("font_size", 9);
            count.AddThemeColorOverride("font_color", _countElement.Color);
            count.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.95f));
            count.AddThemeConstantOverride("outline_size", 3);
            _statusTray.AddChild(count);
        }

        foreach (var kvp in _activeEffects)
        {
            var effect = kvp.Value;
            var badge = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.AddThemeFontSizeOverride("font_size", 9);
            badge.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.95f));
            badge.AddThemeConstantOverride("shadow_offset_x", 1);
            badge.AddThemeConstantOverride("shadow_offset_y", 1);

            switch (effect.Type)
            {
                case StatusEffectType.Poison:
                    badge.Text = "💧Poison";
                    badge.AddThemeColorOverride("font_color", new Color(0.35f, 0.95f, 0.40f));
                    break;
                case StatusEffectType.Burn:
                    badge.Text = "🔥Burn";
                    badge.AddThemeColorOverride("font_color", new Color(1.0f, 0.60f, 0.20f));
                    break;
                case StatusEffectType.Slow:
                    badge.Text = "❄️Slow";
                    badge.AddThemeColorOverride("font_color", new Color(0.40f, 0.85f, 1.0f));
                    break;
                case StatusEffectType.Bleed:
                    badge.Text = $"🩸x{effect.Stacks}";
                    badge.AddThemeColorOverride("font_color", new Color(0.95f, 0.25f, 0.35f));
                    break;
                case StatusEffectType.Freeze:
                    badge.Text = "❄️Frozen";
                    badge.AddThemeColorOverride("font_color", new Color(0.85f, 0.95f, 1.0f));
                    break;
            }

            _statusTray.AddChild(badge);
        }
    }
}
