using System;
using Godot;
using RPG2D.Core;
using RPG2D.Features.Exploration;

namespace RPG2D.Bootstrap
{
    /// <summary>
    /// Composition boundary for a gameplay scene that contains a Player.
    /// It obtains the application session once and injects only the dependencies
    /// required by the Player interaction feature.
    /// </summary>
    [Tool]
    public partial class GameplaySceneRoot : Node2D
    {
        [Export]
        public NodePath PlayerInteractionControllerPath { get; set; } = new();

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

            interactionController.Configure(Session.PlayerData, Session.ItemDatabase, Session.ShopState);
        }
    }
}
