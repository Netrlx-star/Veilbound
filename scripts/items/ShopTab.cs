using Godot;

namespace Veilbound.Items;

/// <summary>
/// Paying in the shop. Whoever has too few coins may take one ware on the Broker's tab: they pay what they have, and every
/// second coin they get goes to the Broker until the debt is paid. One debt at a time, and none for the Tithe Warden, whose coins are health.
/// </summary>
public static class ShopTab
{
    public enum Offer { Pay, Tab, No }

    /// <summary>How long the hero stands at a ware before it goes on the tab, so nobody takes one in passing.</summary>
    public const float HoldTime = 1.0f;

    public static readonly Color PayColor = new(1.0f, 0.88f, 0.35f), NoColor = new(0.92f, 0.35f, 0.35f), TabColor = new(0.80f, 0.62f, 1.0f);

    public static Offer For(Player.PlayerController hero, int price) =>
        hero.Stats.Coins >= price ? Offer.Pay
        : hero.Stats.Debt == 0 && hero.Hero?.CoinsAsHealth != true ? Offer.Tab : Offer.No;

    /// <summary>Takes the price from the hero; what is missing becomes debt.</summary>
    public static void Pay(Player.PlayerController hero, int price)
    {
        int paid = Mathf.Min(hero.Stats.Coins, price);
        hero.Stats.Coins -= paid;
        if (paid < price)
        {
            hero.Stats.Debt = price - paid;
            hero.Stats.DebtHalf = false;
        }
        hero.NotifyStatsChanged();
    }

    /// <summary>What the price tag asks for.</summary>
    public static string Prompt(Offer offer, int price, int fullPrice)
    {
        string was = fullPrice > price ? $" · was {fullPrice}¢" : "";
        return offer switch
        {
            Offer.Pay => $"[Walk In: {price}¢{was}]",
            Offer.Tab => $"[Stay: on the tab, {price}¢{was}]",
            _ => $"[Need More: {price}¢{was}]"
        };
    }

    public static string Tag(int price, int fullPrice) => fullPrice > price ? $"SALE {price}¢" : $"{price}¢";
    public static Color ColorOf(Offer offer) => offer switch { Offer.Pay => PayColor, Offer.Tab => TabColor, _ => NoColor };
}

/// <summary>The ring that fills around a ware while the hero stands there to take it on the tab.</summary>
public partial class TabRing : Node2D
{
    /// <summary>Seconds the hero has stood here.</summary>
    public float Held { get; private set; }

    public bool Full => Held >= ShopTab.HoldTime;

    /// <summary>Once per physics tick: whether the hero stands here with only the tab left to pay.</summary>
    public void Tick(bool waiting, double delta)
    {
        float held = waiting ? Held + (float)delta : 0f;
        if (held == Held) return;
        Held = held;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Held <= 0f) return;
        DrawArc(Vector2.Zero, 24f, 0f, Mathf.Tau, 40, new Color(0f, 0f, 0f, 0.55f), 5f);
        DrawArc(Vector2.Zero, 24f, -Mathf.Pi / 2f, -Mathf.Pi / 2f + Mathf.Tau * Mathf.Min(1f, Held / ShopTab.HoldTime), 40, ShopTab.TabColor, 3f);
    }
}
