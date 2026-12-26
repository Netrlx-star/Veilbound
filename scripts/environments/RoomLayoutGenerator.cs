using Godot;
using System.Collections.Generic;

namespace Veilbound.Environments;

/// <summary>Puts the stones and pots of a drawn room (RoomLayoutCatalog) into the scene.</summary>
public static class RoomLayoutGenerator
{
    /// <summary>Shots break pots too, so a room full of pots must not be a treasure room.</summary>
    public const int PotsWithSomething = 3;

    public static void Build(Node2D room, RoomLayout layout, bool flipX, bool flipY, RandomNumberGenerator rng)
    {
        var container = new Node2D { Name = "Obstacles" };
        room.AddChild(container);
        var scene = GD.Load<PackedScene>("res://scenes/environments/RoomObstacle.tscn");
        if (scene == null) return;

        var pots = new List<RoomObstacle>();
        for (int r = 0; r < RoomLayoutCatalog.Rows; r++)
            for (int c = 0; c < RoomLayoutCatalog.Cols; c++)
            {
                char tile = layout.At(r, c, flipX, flipY);
                if (tile == '.') continue;
                var obstacle = scene.Instantiate<RoomObstacle>();
                obstacle.Type = tile == 'P' ? ObstacleType.Pot : ObstacleType.Rock;
                obstacle.DropRoll = rng.Randf();
                obstacle.Position = RoomLayoutCatalog.CellCentre(r, c);
                if (tile == 'P') pots.Add(obstacle);
                container.AddChild(obstacle);
            }

        while (pots.Count > PotsWithSomething)
        {
            int i = rng.RandiRange(0, pots.Count - 1);
            pots[i].DropRoll = 1f;   // empty for sure
            pots.RemoveAt(i);
        }
    }
}
