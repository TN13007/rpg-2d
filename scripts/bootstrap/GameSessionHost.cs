using Godot;
using RPG2D.Core;
using RPG2D.Features.PlayerData;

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

            Session = new GameSession(
                itemDatabase,
                playerData,
                new WorldClock()
            );
        }
    }
}
