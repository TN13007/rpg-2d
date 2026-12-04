using RPG2D.Core;
using RPG2D.Features.Activity;
using RPG2D.Features.Character;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class GameSessionTests
    {
        private static CharacterDatabase CreateCharacterDatabase()
        {
            return CharacterDatabase.FromJson("""
                {
                  "schemaVersion": 1,
                  "tagIds": [],
                  "characters": [
                    {
                      "id": "player_test",
                      "displayName": "Player",
                      "age": 20,
                      "role": "Player",
                      "personalityTags": [],
                      "preferenceTags": [],
                      "boundaryTags": []
                    }
                  ]
                }
                """);
        }

        [Fact]
        public void Constructor_WhenGivenRuntimeObjects_RetainsTheSameReferences()
        {
            ItemDatabase itemDatabase = ItemDatabase.FromJson(
                """{"schemaVersion":1,"items":[]}"""
            );
            PlayerDataState playerData = new();
            CharacterDatabase characterDatabase = CreateCharacterDatabase();
            CharacterData characterData = new(characterDatabase);
            WorldClock worldClock = new(dayIndex: 2, minuteOfDay: 480);
            ShopState shopState = new();
            DailyRoutine dailyRoutine = new(worldClock, playerData, characterData.PlayerState);

            GameSession session = new(
                itemDatabase,
                playerData,
                characterDatabase,
                characterData,
                worldClock,
                shopState,
                dailyRoutine
            );

            Assert.Same(itemDatabase, session.ItemDatabase);
            Assert.Same(playerData, session.PlayerData);
            Assert.Same(characterDatabase, session.CharacterDatabase);
            Assert.Same(characterData, session.CharacterData);
            Assert.Same(worldClock, session.WorldClock);
            Assert.Same(shopState, session.ShopState);
            Assert.Same(dailyRoutine, session.DailyRoutine);
        }

        [Fact]
        public void Constructor_WhenCharacterDataUsesDifferentDatabase_ThrowsArgumentException()
        {
            ItemDatabase itemDatabase = ItemDatabase.FromJson(
                """{"schemaVersion":1,"items":[]}"""
            );
            PlayerDataState playerData = new();
            CharacterDatabase sessionDatabase = CreateCharacterDatabase();
            CharacterDatabase runtimeDatabase = CreateCharacterDatabase();
            CharacterData characterData = new(runtimeDatabase);

            Assert.Throws<System.ArgumentException>(() =>
                new GameSession(
                    itemDatabase,
                    playerData,
                    sessionDatabase,
                    characterData,
                    new WorldClock(),
                    new ShopState(),
                    new DailyRoutine(new WorldClock(), playerData, characterData.PlayerState)
                ));
        }

        [Fact]
        public void Constructor_WhenRequiredReferenceIsNull_ThrowsArgumentNullException()
        {
            ItemDatabase itemDatabase = ItemDatabase.FromJson(
                """{"schemaVersion":1,"items":[]}"""
            );
            PlayerDataState playerData = new();
            CharacterDatabase characterDatabase = CreateCharacterDatabase();
            CharacterData characterData = new(characterDatabase);
            WorldClock worldClock = new();
            DailyRoutine dailyRoutine = new(worldClock, playerData, characterData.PlayerState);

            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(null!, playerData, characterDatabase, characterData, worldClock, new ShopState(), dailyRoutine));
            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(itemDatabase, null!, characterDatabase, characterData, worldClock, new ShopState(), dailyRoutine));
            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(itemDatabase, playerData, null!, characterData, worldClock, new ShopState(), dailyRoutine));
            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(itemDatabase, playerData, characterDatabase, null!, worldClock, new ShopState(), dailyRoutine));
            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(itemDatabase, playerData, characterDatabase, characterData, null!, new ShopState(), dailyRoutine));
            Assert.Throws<System.ArgumentNullException>(() =>
                new GameSession(itemDatabase, playerData, characterDatabase, characterData, worldClock, new ShopState(), null!));
        }
    }
}
