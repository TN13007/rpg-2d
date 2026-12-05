using Godot;
using RPG2D.Bootstrap;
using RPG2D.Features.Interaction;

namespace RPG2D.Features.Exploration
{
    /// <summary>
    /// Enters a separate interior scene and remembers where the Player should
    /// return on the exterior map.
    /// </summary>
    public partial class HouseEntranceController : Node2D, IInteractable
    {
        [Export]
        public string InteriorScenePath { get; set; } =
            "res://scenes/prototypes/house_interior_test.tscn";

        [Export]
        public string ExteriorScenePath { get; set; } =
            "res://scenes/prototypes/world_map_test.tscn";

        [Export]
        public Vector2I ExteriorReturnCell { get; set; } = new(10, 4);

        [Export]
        public Vector2I InteriorSpawnCell { get; set; } = new(5, 5);

        public override void _Ready()
        {
            AddToGroup("grid_interactables");
        }

        public void Interact(Node interactor)
        {
            GameSessionHost sessionHost = GetNode<GameSessionHost>("/root/GameSessionHost");
            Error result = sessionHost.EnterInterior(
                InteriorScenePath,
                ExteriorScenePath,
                ExteriorReturnCell,
                InteriorSpawnCell
            );

            if (result != Error.Ok)
            {
                GD.PushError($"Could not enter house interior: {result}.");
            }
        }
    }
}
