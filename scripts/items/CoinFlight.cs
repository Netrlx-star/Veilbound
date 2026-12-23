using Godot;

namespace Veilbound.Items;

/// <summary>
/// Coins that fly from a won fight to the hero, with a "+3". Only the picture and the sound: the coins are in the purse already.
/// </summary>
public partial class CoinFlight : Node2D
{
    private const int MaxShown = 8;
    private const float Gap = 0.05f, Flight = 0.45f;
    private Texture2D _coin;
    private int _amount, _shown, _landed;
    private float _age;
    private Vector2 _from;

    public static void Fly(Node room, Vector2 from, int amount)
    {
        if (room == null || amount <= 0) return;
        var f = new CoinFlight { _amount = amount, _shown = Mathf.Min(MaxShown, amount), _from = from, ZIndex = 24, TopLevel = true };
        room.CallDeferred(Node.MethodName.AddChild, f);
    }

    public override void _Ready() => _coin = Systems.PlaceholderSprite.CreateCoinTexture();

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (Player.PlayerController.Instance is not { } hero || !IsInstanceValid(hero)) { QueueFree(); return; }
        while (_landed < _shown && _age >= _landed * Gap + Flight)
        {
            if (_landed++ == 0) UI.FloatingCombatText.Spawn(GetTree().CurrentScene, hero.GlobalPosition + new Vector2(0, -30), $"+{_amount}¢", new Color(1.0f, 0.88f, 0.35f), true);
            Systems.AudioManager.Instance?.PlayCoin();
        }
        if (_landed >= _shown) { QueueFree(); return; }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Player.PlayerController.Instance is not { } hero || !IsInstanceValid(hero)) return;
        for (int i = _landed; i < _shown; i++)
        {
            float t = (_age - i * Gap) / Flight;
            if (t <= 0f) continue;
            // out in a small ring first, then to the hero
            var ring = _from + Vector2.FromAngle(Mathf.Tau * i / _shown) * 26f * Mathf.Min(1f, t * 3f);
            DrawTexture(_coin, ring.Lerp(hero.GlobalPosition, t * t * t) - _coin.GetSize() / 2f);
        }
    }
}
