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

        private string _exteriorScenePath = string.Empty;
        private Vector2I _exteriorReturnCell;
        private Vector2I _pendingPlayerCell;
        private bool _hasPendingPlayerCell;

        public Error EnterInterior(
            string interiorScenePath,
            string exteriorScenePath,
            Vector2I exteriorReturnCell,
            Vector2I interiorSpawnCell)
        {
            if (string.IsNullOrWhiteSpace(interiorScenePath) ||
                string.IsNullOrWhiteSpace(exteriorScenePath))
            {
                return Error.InvalidParameter;
            }

            _exteriorScenePath = exteriorScenePath;
            _exteriorReturnCell = exteriorReturnCell;
            _pendingPlayerCell = interiorSpawnCell;
            _hasPendingPlayerCell = true;

            Error result = GetTree().ChangeSceneToFile(interiorScenePath);
            if (result != Error.Ok)
            {
                _hasPendingPlayerCell = false;
            }

            return result;
        }

        public Error ExitInterior()
        {
            if (string.IsNullOrWhiteSpace(_exteriorScenePath))
            {
                return Error.InvalidParameter;
            }

            _pendingPlayerCell = _exteriorReturnCell;
            _hasPendingPlayerCell = true;

            Error result = GetTree().ChangeSceneToFile(_exteriorScenePath);
            if (result != Error.Ok)
            {
                _hasPendingPlayerCell = false;
            }

            return result;
        }

        public Vector2I ConsumePlayerStartCell(Vector2I fallbackCell)
        {
            if (!_hasPendingPlayerCell)
            {
                return fallbackCell;
            }

            Vector2I requestedCell = _pendingPlayerCell;
            _hasPendingPlayerCell = false;
            return requestedCell;
        }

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
