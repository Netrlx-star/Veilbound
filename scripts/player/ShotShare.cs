namespace Veilbound.Player;

/// <summary>
/// What more shots are worth. A volley shares the hero's damage out, a blade swings harder instead. It is applied where the attack is made,
/// never to the Damage stat: familiars and the Bloodbound Dagger keep theirs.
/// </summary>
public static class ShotShare
{
    /// <summary>The damage of each tear of a volley.</summary>
    public static float Tear(int shots) => shots switch { <= 1 => 1f, 2 => 0.70f, 3 => 0.55f, 4 => 0.47f, 5 => 0.40f, _ => 2f / shots };

    /// <summary>The damage of one swing, or of the charged fireball, which stays one shot.</summary>
    public static float Blade(int shots) => shots switch { <= 1 => 1f, 2 => 1.15f, 3 => 1.20f, _ => 1.35f };
}
