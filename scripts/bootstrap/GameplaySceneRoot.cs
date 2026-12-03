using System;
using Godot;
using RPG2D.Core;
using RPG2D.Features.Exploration;
using RPG2D.Features.Study;

namespace RPG2D.Bootstrap
{
    /// <summary>
    /// Composition boundary for a gameplay scene that contains a Player.
    /// It obtains the application session once and injects only the dependencies
    /// required by the Player interaction feature.
    /// </summary>
    public partial class GameplaySceneRoot : Node2D
    {
        [Export]
        public NodePath PlayerInteractionControllerPath { get; set; } = new();

        [Export]
        public NodePath ClassroomTestControllerPath { get; set; } = new();

        public GameSession Session { get; private set; } = null!;

        public override void _Ready()
        {
            GameSessionHost sessionHost = GetNode<GameSessionHost>("/root/GameSessionHost");
            Session = sessionHost.Session;

            if (string.IsNullOrWhiteSpace(PlayerInteractionControllerPath.ToString()))
            {
                throw new InvalidOperationException(
                    "GameplaySceneRoot requires a PlayerInteractionControllerPath."
                );
            }

            PlayerInteractionController interactionController =
                GetNode<PlayerInteractionController>(PlayerInteractionControllerPath);

            interactionController.Configure(
                Session.PlayerData,
                Session.ItemDatabase,
                Session.ShopState,
                Session.WorldClock,
                this
            );

            if (!string.IsNullOrWhiteSpace(ClassroomTestControllerPath.ToString()))
            {
                ClassroomTestController classroomTestController =
                    GetNode<ClassroomTestController>(ClassroomTestControllerPath);
                classroomTestController.Configure(Session.WorldClock);
            }
        }
    }
}
