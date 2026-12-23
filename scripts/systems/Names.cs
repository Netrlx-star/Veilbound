using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Names for the engine that are needed every frame, made once. A text given to the engine becomes a new object each
/// time; tens of thousands of them made the memory cleanup stop the game for 35 ms.
/// </summary>
public static class Names
{
    // Groups
    public static readonly StringName Player = "player", Foes = "enemies", FoeShots = "enemy_projectiles", Pickups = "pickups", Sacs = "boss_sacs";

    // Looks
    public static readonly StringName FontColor = "font_color", Flash = "flash", FlashColor = "flash_color", Dissolve = "dissolve";

    // Sound buses
    public static readonly StringName ScoreBus = SoundMix.Score, BedBus = SoundMix.Bed, HitsBus = SoundMix.Hits, EnemiesBus = SoundMix.Enemies;

    // Keys
    public static readonly StringName MoveUp = "move_up", MoveDown = "move_down", MoveLeft = "move_left", MoveRight = "move_right",
        ShootFacing = "shoot_facing", ShootUp = "shoot_up", ShootDown = "shoot_down", ShootLeft = "shoot_left", ShootRight = "shoot_right",
        Dash = "dash", PlaceBomb = "place_bomb", UseItem = "use_item", UseOmen = "use_omen";
}
