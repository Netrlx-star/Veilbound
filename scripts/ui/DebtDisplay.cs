using Godot;

namespace Veilbound.UI;

/// <summary>What the hero owes the Broker, right of the coins: "-12". Hidden without a debt. Added to the HUD by HudSkin.</summary>
public partial class DebtDisplay : Label
{
    private int _shown = -1;

    public override void _Process(double delta)
    {
        int debt = Player.PlayerController.Instance?.Stats.Debt ?? 0;
        if (debt == _shown) return;
        _shown = debt;
        Visible = debt > 0;
        Text = $"-{debt}";
    }
}
