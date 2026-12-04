using Godot;
using RPG2D.Core;
using RPG2D.Features.Activity;
using RPG2D.Features.Character;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;

namespace RPG2D.Bootstrap
{
    /// <summary>
    /// Creates and retains the runtime session for the lifetime of the application.
    /// Registered as a Godot autoload so it survives direct scene changes.
    /// </summary>
    public partial class GameSessionHost : Node
    {
        public GameSession Session { get; private set; } = null!;

        public override void _Ready()
        {
            ItemDatabase itemDatabase = ItemDatabase.Load();
            PlayerData playerData = PlayerDataDatabase.Load(itemDatabase);
            CharacterDatabase characterDatabase = CharacterDatabase.Load();
            CharacterData characterData = new(characterDatabase);
            WorldClock worldClock = new();

            ShopState shopState = new();
            shopState.WarningRaised += warning => GD.PushWarning(warning);

            DailyRoutine dailyRoutine = new(
                worldClock,
                playerData,
                characterData.PlayerState
            );

            Session = new GameSession(
                itemDatabase,
                playerData,
                characterDatabase,
                characterData,
                worldClock,
                shopState,
                dailyRoutine
            );
        }
    }
}
