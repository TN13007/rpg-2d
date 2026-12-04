using System;
using RPG2D.Features.Activity;
using RPG2D.Features.Character;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;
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
            CharacterDatabase characterDatabase,
            CharacterData characterData,
            WorldClock worldClock,
            ShopState shopState,
            DailyRoutine dailyRoutine
        )
        {
            ItemDatabase = itemDatabase ?? throw new ArgumentNullException(nameof(itemDatabase));
            PlayerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            CharacterDatabase = characterDatabase ??
                throw new ArgumentNullException(nameof(characterDatabase));
            CharacterData = characterData ?? throw new ArgumentNullException(nameof(characterData));
            if (!ReferenceEquals(CharacterDatabase, CharacterData.Database))
            {
                throw new ArgumentException(
                    "CharacterData must be created from the same CharacterDatabase owned by this session.",
                    nameof(characterData)
                );
            }

            WorldClock = worldClock ?? throw new ArgumentNullException(nameof(worldClock));
            ShopState = shopState ?? throw new ArgumentNullException(nameof(shopState));
            DailyRoutine = dailyRoutine ?? throw new ArgumentNullException(nameof(dailyRoutine));
        }

        public ItemDatabase ItemDatabase { get; }
        public PlayerDataState PlayerData { get; }
        public CharacterDatabase CharacterDatabase { get; }
        public CharacterData CharacterData { get; }
        public WorldClock WorldClock { get; }
        public ShopState ShopState { get; }
        public DailyRoutine DailyRoutine { get; }
    }
}
