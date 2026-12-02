using RPG2D.Core;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class GameSessionTests
    {
        [Fact]
        public void Constructor_WhenGivenRuntimeObjects_RetainsTheSameReferences()
        {
            ItemDatabase itemDatabase = ItemDatabase.FromJson(
                "{\"schemaVersion\":1,\"items\":[]}"
            );
            PlayerDataState playerData = new();
            WorldClock worldClock = new(dayIndex: 2, minuteOfDay: 480);

            ShopState shopState = new();
            GameSession session = new(itemDatabase, playerData, worldClock, shopState);

            Assert.Same(itemDatabase, session.ItemDatabase);
            Assert.Same(playerData, session.PlayerData);
            Assert.Same(worldClock, session.WorldClock);
            Assert.Same(shopState, session.ShopState);
        }

        [Fact]
        public void Constructor_WhenRequiredReferenceIsNull_ThrowsArgumentNullException()
        {
            ItemDatabase itemDatabase = ItemDatabase.FromJson(
                "{\"schemaVersion\":1,\"items\":[]}"
            );
            PlayerDataState playerData = new();
            WorldClock worldClock = new();

            Assert.Throws<System.ArgumentNullException>(
                () => new GameSession(null!, playerData, worldClock, new ShopState())
            );
            Assert.Throws<System.ArgumentNullException>(
                () => new GameSession(itemDatabase, null!, worldClock, new ShopState())
            );
            Assert.Throws<System.ArgumentNullException>(
                () => new GameSession(itemDatabase, playerData, null!, new ShopState())
            );
            Assert.Throws<System.ArgumentNullException>(
                () => new GameSession(itemDatabase, playerData, worldClock, null!)
            );
        }
    }
}
