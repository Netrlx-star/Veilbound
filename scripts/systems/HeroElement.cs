using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>What an element's power does. Handled in Player.HeroPowers, except Burn (CharacterDef.InnateStatuses) and
/// Rupture (SwordSlashArc adds the Bleed, StatusEffectManager bursts it).</summary>
public enum HeroPower { BrightStar, Rupture, Burn, Icebreak, Wisp, Grounding, Toll, Reckoning }

/// <summary>How an element's effects are drawn. Each value is handled once per drawing, in Player.ElementArt.</summary>
public enum ElementShape { Star, Steel, Flame, Frost, Foxfire, Bolt, Coin, Spirit, Shadow }

/// <summary>
/// A hero's element: the colour, shape and sounds of everything their attacks do, and the power that goes with it.
/// Adding one = an entry in <see cref="ElementCatalog"/>, three sounds in HeroSounds.cs, and a shape, sign or power if it needs a new one.
/// </summary>
public sealed class HeroElement
{
    public string Id { get; init; }
    public string Name { get; init; }
    /// <summary>Main colour: attacks, hits, dash trail, the hero's name. Never gold, violet, red or pink:
    /// those mean "parry", "pop" and "danger" (ContentValidator checks).</summary>
    public Color Color { get; init; }
    /// <summary>The bright (or, for shadow, dark) middle of an effect.</summary>
    public Color Core { get; init; }
    public ElementShape Shape { get; init; }
    public HeroPower Power { get; init; }
    public string PowerName { get; init; }
    /// <summary>One short sentence for the menus, with the real numbers.</summary>
    public string PowerText { get; init; }
    public SfxType AttackSfx { get; init; }
    public SfxType DashSfx { get; init; }
    /// <summary>The sound of its power. The picture is drawn in Player.SignatureArt.</summary>
    public SfxType? PowerSfx { get; init; }
    /// <summary>How high the tick sounds that says "the next one counts" (1 = as recorded).</summary>
    public float ReadyPitch { get; init; } = 1f;
}

/// <summary>Every element, by id.</summary>
public static class ElementCatalog
{
    private static readonly string ReckoningText =
        $"both forms mark a foe; at {Player.HeroPowers.MarkMax} marks a body hit cuts for {Player.HeroPowers.MarkDamage:0.#}";

    public static readonly IReadOnlyList<HeroElement> All = new List<HeroElement>
    {
        new() { Id = "starlight", Name = "Starlight", Color = new(0.30f, 0.45f, 1.0f), Core = new(0.93f, 0.96f, 1.0f),
                Shape = ElementShape.Star, Power = HeroPower.BrightStar, PowerName = "Bright Star",
                PowerText = $"every {Player.HeroPowers.StarEvery}th attack hits for {Player.HeroPowers.StarDamage:0.0#}x and pierces a foe",
                AttackSfx = SfxType.StarAttack, DashSfx = SfxType.StarDash,
                PowerSfx = SfxType.StarPower,
                ReadyPitch = 0.95f,
                },
        new() { Id = "steel", Name = "Steel", Color = new(0.78f, 0.81f, 0.86f), Core = new(1f, 1f, 1f),
                Shape = ElementShape.Steel, Power = HeroPower.Rupture, PowerName = "Rupture",
                PowerText = $"the 3rd hit on a foe bursts for {Enemies.StatusEffectManager.RuptureDamage:0}",
                AttackSfx = SfxType.SteelAttack, DashSfx = SfxType.SteelDash,
                PowerSfx = SfxType.SteelPower,
                ReadyPitch = 0.75f,
                },
        new() { Id = "fire", Name = "Fire", Color = new(1.0f, 0.52f, 0.12f), Core = new(1.0f, 0.95f, 0.72f),
                Shape = ElementShape.Flame, Power = HeroPower.Burn, PowerName = "Burn",
                PowerText = "every hit sets the foe on fire",
                AttackSfx = SfxType.FlameAttack, DashSfx = SfxType.FlameDash,
                PowerSfx = SfxType.FlamePower,
                ReadyPitch = 0.65f,
                },
        new() { Id = "frost", Name = "Frost", Color = new(0.62f, 0.84f, 1.0f), Core = new(0.95f, 0.99f, 1.0f),
                Shape = ElementShape.Frost, Power = HeroPower.Icebreak, PowerName = "Icebreak",
                PowerText = $"the {Player.HeroPowers.IceHits}th hit on a foe breaks ice for {Player.HeroPowers.IceDamage:0.#}, chilling others near",
                AttackSfx = SfxType.FrostAttack, DashSfx = SfxType.FrostDash,
                PowerSfx = SfxType.FrostPower,
                ReadyPitch = 1.3f,
                },
        new() { Id = "foxfire", Name = "Foxfire", Color = new(0.20f, 0.85f, 0.75f), Core = new(0.03f, 0.20f, 0.22f),
                Shape = ElementShape.Foxfire, Power = HeroPower.Wisp, PowerName = "Wisp",
                PowerText = $"every {Player.HeroPowers.WispEvery}rd attack that hits sends out a hunting flame",
                AttackSfx = SfxType.FoxfireAttack, DashSfx = SfxType.FoxfireDash,
                PowerSfx = SfxType.FoxfirePower,
                ReadyPitch = 0.85f,
                },
        new() { Id = "lightning", Name = "Lightning", Color = new(0.30f, 0.90f, 1.0f), Core = new(1f, 1f, 1f),
                Shape = ElementShape.Bolt, Power = HeroPower.Grounding, PowerName = "Grounding",
                PowerText = $"with no 2nd foe near, the same foe takes {Player.HeroPowers.GroundShare * 100:0}% more",
                AttackSfx = SfxType.BoltAttack, DashSfx = SfxType.BoltDash,
                PowerSfx = SfxType.BoltPower,
                },
        new() { Id = "coin", Name = "Coin", Color = new(0.10f, 0.70f, 0.42f), Core = new(0.72f, 0.96f, 0.82f),
                Shape = ElementShape.Coin, Power = HeroPower.Toll, PowerName = "Toll",
                PowerText = $"every {Player.HeroPowers.TollEvery}th hit throws {Player.HeroPowers.TollCoins} jade coins for {Player.HeroPowers.TollDamage:0.#} each",
                AttackSfx = SfxType.CoinAttack, DashSfx = SfxType.CoinDash,
                PowerSfx = SfxType.CoinPower,
                ReadyPitch = 1.05f,
                },
        new() { Id = "spirit", Name = "Spirit & Shadow", Color = new(0.80f, 0.86f, 0.88f), Core = new(0.97f, 1f, 1f),
                Shape = ElementShape.Spirit, Power = HeroPower.Reckoning, PowerName = "Reckoning", PowerText = ReckoningText,
                AttackSfx = SfxType.SpiritAttack, DashSfx = SfxType.SpiritDash,
                PowerSfx = SfxType.ShadowPower,
                ReadyPitch = 0.6f,
                },
        // The Sundered's body form
        new() { Id = "shadow", Name = "Spirit & Shadow", Color = new(0.88f, 0.92f, 0.94f), Core = new(0.03f, 0.03f, 0.05f),
                Shape = ElementShape.Shadow, Power = HeroPower.Reckoning, PowerName = "Reckoning", PowerText = ReckoningText,
                AttackSfx = SfxType.ShadowAttack, DashSfx = SfxType.ShadowDash,
                PowerSfx = SfxType.ShadowPower,
                ReadyPitch = 0.55f,
                }
    };

    public static HeroElement Get(string id)
    {
        foreach (var e in All) if (e.Id == id) return e;
        return null;
    }
}
