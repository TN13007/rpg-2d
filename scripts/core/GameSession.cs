using System;
using RPG2D.Features.PlayerData;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;

namespace RPG2D.Core
{
    /// <summary>
    /// Holds references to the runtime objects that belong to one application session.
    /// This type does not create, locate or coordinate those objects.
    /// </summary>
    public sealed class GameSession
    {
        public GameSession(
            ItemDatabase itemDatabase,
            PlayerDataState playerData,
            WorldClock worldClock
        )
        {
            ItemDatabase = itemDatabase ?? throw new ArgumentNullException(nameof(itemDatabase));
            PlayerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            WorldClock = worldClock ?? throw new ArgumentNullException(nameof(worldClock));
        }

        public ItemDatabase ItemDatabase { get; }
        public PlayerDataState PlayerData { get; }
        public WorldClock WorldClock { get; }
    }
}
