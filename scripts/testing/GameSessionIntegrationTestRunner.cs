using System;
using System.Threading.Tasks;
using Godot;
using RPG2D.Bootstrap;
using RPG2D.Core;
using RPG2D.Features.Activity;
using RPG2D.Features.Character;
using RPG2D.Features.Exploration;
using RPG2D.Features.Interaction;
using RPG2D.Features.Interaction.Data;
using RPG2D.Features.Shop;
using RPG2D.Features.PlayerData;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;

namespace RPG2D.Testing
{
    /// <summary>
    /// Headless integration runner that verifies session identity and dependency injection
    /// across direct SceneTree.ChangeSceneToFile calls.
    /// </summary>
    public partial class GameSessionIntegrationTestRunner : Node
    {
        private const string GridMapScenePath =
            "res://scenes/prototypes/grid_map_test.tscn";
        private const string PlayerMovementScenePath =
            "res://scenes/prototypes/player_movement_test.tscn";
        private const string TerminalInteractionScenePath =
            "res://scenes/prototypes/terminal_interaction_test.tscn";
        private const string WorldMapScenePath =
            "res://scenes/prototypes/world_map_test.tscn";
        private const string HouseInteriorScenePath =
            "res://scenes/prototypes/house_interior_test.tscn";
        private static readonly Vector2I _houseReturnCell = new(10, 4);
        private static readonly Vector2I _houseInteriorSpawnCell = new(5, 5);

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;

            if (!IsIntegrationTestRequested())
            {
                return;
            }

            _ = RunIntegrationTestsAsync();
        }

        private static bool IsIntegrationTestRequested()
        {
            foreach (string argument in OS.GetCmdlineUserArgs())
            {
                if (string.Equals(
                    argument,
                    "--session-integration-test",
                    StringComparison.Ordinal
                ))
                {
                    return true;
                }
            }

            return false;
        }

        private async Task RunIntegrationTestsAsync()
        {
            SceneTree sceneTree = GetTree();
            int exitCode = 0;

            try
            {
                VerifyAuthoredMapLayouts();

                // Wait until _Ready has finished before replacing the active scene.
                await WaitForFrames(sceneTree, 1);

                GameSessionHost sessionHost =
                    sceneTree.Root.GetNode<GameSessionHost>("GameSessionHost");
                GameSession originalSession = sessionHost.Session;
                PlayerDataState originalPlayerData = originalSession.PlayerData;
                ItemDatabase originalItemDatabase = originalSession.ItemDatabase;
                WorldClock originalWorldClock = originalSession.WorldClock;
                ShopState originalShopState = originalSession.ShopState;
                DailyRoutine originalDailyRoutine = originalSession.DailyRoutine;
                CharacterDatabase originalCharacterDatabase = originalSession.CharacterDatabase;
                CharacterData originalCharacterData = originalSession.CharacterData;
                CharacterRuntimeState originalPlayerCharacterState = originalCharacterData.PlayerState;
                if (!originalPlayerCharacterState.TryChangeEnergy(-15))
                {
                    throw new InvalidOperationException("Could not prepare CharacterData persistence test.");
                }
                DialogueDatabase dialogueDatabase = DialogueDatabase.Load();
                VerifySceneTransitionDialogue(
                    dialogueDatabase,
                    "player_movement_terminal",
                    TerminalInteractionScenePath
                );
                VerifySceneTransitionDialogue(
                    dialogueDatabase,
                    "terminal_intro",
                    PlayerMovementScenePath
                );

                ShopDefinition integrationShop = ShopDatabase.FromJson("""
                    {
                      "id": "integration_shop",
                      "name": "Integration Shop",
                      "items": [{ "itemId": "item_a", "price": 10, "stock": 5 }],
                      "buybackPrices": []
                    }
                    """);
                originalShopState.GetOrInitializeStock(integrationShop);
                originalShopState.DecrementStock(integrationShop, "item_a", 2);

                ChangeScene(sceneTree, PlayerMovementScenePath);
                await WaitForFrames(sceneTree, 2);

                AssertSame(
                    sessionHost,
                    sceneTree.Root.GetNode<GameSessionHost>("GameSessionHost"),
                    "GameSessionHost after changing to PlayerMovementTest"
                );
                AssertSame(
                    originalSession,
                    sessionHost.Session,
                    "GameSession after changing to PlayerMovementTest"
                );
                AssertSame(
                    originalCharacterDatabase,
                    sessionHost.Session.CharacterDatabase,
                    "CharacterDatabase after changing scenes"
                );
                AssertSame(
                    originalCharacterData,
                    sessionHost.Session.CharacterData,
                    "CharacterData after changing scenes"
                );
                AssertSame(
                    originalPlayerCharacterState,
                    sessionHost.Session.CharacterData.PlayerState,
                    "Player CharacterRuntimeState after changing scenes"
                );
                if (sessionHost.Session.CharacterData.PlayerState.Energy != 85)
                {
                    throw new InvalidOperationException(
                        "Player character Energy did not retain its runtime value after changing scenes."
                    );
                }
                VerifySceneInjection(
                    sceneTree,
                    originalSession,
                    originalPlayerData,
                    originalItemDatabase,
                    "PlayerMovementTest"
                );
                VerifyTerminalDialogue(
                    sceneTree,
                    "GroundLayer/WorldObjects/Terminal",
                    "player_movement_terminal",
                    "PlayerMovementTest"
                );

                int dayBeforePause = originalWorldClock.DayIndex;
                int minuteBeforePause = originalWorldClock.MinuteOfDay;
                sceneTree.Paused = true;
                await WaitForFrames(sceneTree, 2);
                sceneTree.Paused = false;

                if (originalWorldClock.DayIndex != dayBeforePause ||
                    originalWorldClock.MinuteOfDay != minuteBeforePause)
                {
                    throw new InvalidOperationException(
                        "WorldClock changed while SceneTree.Paused was true without an Advance call."
                    );
                }

                ChangeScene(sceneTree, TerminalInteractionScenePath);
                await WaitForFrames(sceneTree, 2);

                AssertSame(
                    sessionHost,
                    sceneTree.Root.GetNode<GameSessionHost>("GameSessionHost"),
                    "GameSessionHost after changing to TerminalInteractionTest"
                );
                AssertSame(
                    originalSession,
                    sessionHost.Session,
                    "GameSession after changing to TerminalInteractionTest"
                );
                AssertSame(
                    originalWorldClock,
                    sessionHost.Session.WorldClock,
                    "WorldClock after changing scenes"
                );
                AssertSame(
                    originalShopState,
                    sessionHost.Session.ShopState,
                    "ShopState after changing scenes"
                );
                AssertSame(
                    originalDailyRoutine,
                    sessionHost.Session.DailyRoutine,
                    "DailyRoutine after changing scenes"
                );
                if (originalShopState.GetStock(integrationShop, "item_a") != 3)
                {
                    throw new InvalidOperationException(
                        "Shop stock did not retain its remaining quantity after changing scenes."
                    );
                }
                AssertSame(
                    originalCharacterDatabase,
                    sessionHost.Session.CharacterDatabase,
                    "CharacterDatabase after changing scenes"
                );
                AssertSame(
                    originalCharacterData,
                    sessionHost.Session.CharacterData,
                    "CharacterData after changing scenes"
                );
                AssertSame(
                    originalPlayerCharacterState,
                    sessionHost.Session.CharacterData.PlayerState,
                    "Player CharacterRuntimeState after changing scenes"
                );
                if (sessionHost.Session.CharacterData.PlayerState.Energy != 85)
                {
                    throw new InvalidOperationException(
                        "Player character Energy did not retain its runtime value after changing scenes."
                    );
                }
                VerifySceneInjection(
                    sceneTree,
                    originalSession,
                    originalPlayerData,
                    originalItemDatabase,
                    "TerminalInteractionTest"
                );
                VerifyTerminalDialogue(
                    sceneTree,
                    "GroundLayer/WorldObjects/Terminal",
                    "terminal_intro",
                    "TerminalInteractionTest"
                );

                ChangeScene(sceneTree, HouseInteriorScenePath);
                await WaitForFrames(sceneTree, 2);
                VerifyNavigationScene(
                    sceneTree,
                    false,
                    _houseInteriorSpawnCell,
                    "Directly launched HouseInteriorTest"
                );

                Error fallbackExitResult = sessionHost.ExitInterior(
                    WorldMapScenePath,
                    _houseReturnCell
                );
                if (fallbackExitResult != Error.Ok)
                {
                    throw new InvalidOperationException(
                        $"Could not leave a directly launched interior: {fallbackExitResult}."
                    );
                }
                await WaitForFrames(sceneTree, 2);
                VerifyNavigationScene(
                    sceneTree,
                    true,
                    _houseReturnCell,
                    "WorldMapTest after fallback exit"
                );

                GridMapTestController worldMap =
                    sceneTree.CurrentScene as GridMapTestController
                    ?? throw new InvalidOperationException("WorldMapTest has an unexpected root type.");
                HouseEntranceController house =
                    worldMap.GetNode<HouseEntranceController>("GroundLayer/WorldObjects/House");
                PlayerController player =
                    worldMap.GetNode<PlayerController>("GroundLayer/WorldObjects/Player");
                house.Interact(player);
                await WaitForFrames(sceneTree, 2);
                VerifyNavigationScene(
                    sceneTree,
                    isWorldMap: false,
                    _houseInteriorSpawnCell,
                    "HouseInteriorTest after using the house entrance"
                );

                Error storedExitResult = sessionHost.ExitInterior(
                    WorldMapScenePath,
                    Vector2I.Zero
                );
                if (storedExitResult != Error.Ok)
                {
                    throw new InvalidOperationException(
                        $"Could not return from the entered house: {storedExitResult}."
                    );
                }
                await WaitForFrames(sceneTree, 2);
                VerifyNavigationScene(
                    sceneTree,
                    isWorldMap: true,
                    _houseReturnCell,
                    "WorldMapTest after returning from the house"
                );

                GD.Print("GameSession scene-change integration test passed.");
            }
            catch (Exception exception)
            {
                exitCode = 1;
                GD.PushError($"GameSession scene-change integration test failed: {exception}");
            }
            finally
            {
                sceneTree.Paused = false;
            }

            sceneTree.Quit(exitCode);
        }

        private static void VerifyAuthoredMapLayouts()
        {
            VerifyAuthoredMapLayout(GridMapScenePath, new[]
            {
                "############",
                "#..........#",
                "#..####....#",
                "#..#..#....#",
                "#..#..#....#",
                "#..........#",
                "#....##....#",
                "############"
            }, "GridMapTest");

            VerifyAuthoredMapLayout(WorldMapScenePath, new[]
            {
                "##############",
                "#............#",
                "#............#",
                "#..####......#",
                "#............#",
                "#............#",
                "#............#",
                "#............#",
                "##############"
            }, "WorldMapTest");

            VerifyAuthoredMapLayout(HouseInteriorScenePath, new[]
            {
                "############",
                "#..........#",
                "#..##......#",
                "#..........#",
                "#..........#",
                "#..........#",
                "#..........#",
                "######.#####"
            }, "HouseInteriorTest");
        }

        private static void VerifyAuthoredMapLayout(
            string scenePath,
            string[] expectedRows,
            string sceneName)
        {
            PackedScene packedScene = ResourceLoader.Load<PackedScene>(scenePath)
                ?? throw new InvalidOperationException($"Could not load {sceneName}.");

            Node sceneRoot = packedScene.Instantiate();
            try
            {
                TileMapLayer groundLayer = sceneRoot.GetNode<TileMapLayer>("GroundLayer");
                int expectedWidth = expectedRows[0].Length;
                int expectedHeight = expectedRows.Length;
                Rect2I usedRect = groundLayer.GetUsedRect();

                if (usedRect.Position != Vector2I.Zero ||
                    usedRect.Size != new Vector2I(expectedWidth, expectedHeight) ||
                    groundLayer.GetUsedCells().Count != expectedWidth * expectedHeight)
                {
                    throw new InvalidOperationException(
                        $"{sceneName} must contain its own {expectedWidth}x{expectedHeight} authored TileMap."
                    );
                }

                for (int y = 0; y < expectedHeight; y++)
                {
                    for (int x = 0; x < expectedWidth; x++)
                    {
                        Vector2I cell = new(x, y);
                        int expectedAtlasX = expectedRows[y][x] == '.' ? 0 : 1;

                        if (groundLayer.GetCellSourceId(cell) != 0 ||
                            groundLayer.GetCellAtlasCoords(cell) != new Vector2I(expectedAtlasX, 0))
                        {
                            throw new InvalidOperationException(
                                $"{sceneName} has incorrect authored tile data at cell {cell}."
                            );
                        }
                    }
                }
            }
            finally
            {
                sceneRoot.Free();
            }
        }

        private static void VerifyNavigationScene(
            SceneTree sceneTree,
            bool isWorldMap,
            Vector2I expectedPlayerCell,
            string description)
        {
            if (sceneTree.CurrentScene is not GridMapTestController mapController)
            {
                throw new InvalidOperationException(
                    $"{description} does not use GridMapTestController."
                );
            }

            if (mapController.IsWorldMap != isWorldMap ||
                mapController.IsHouseInterior == isWorldMap)
            {
                throw new InvalidOperationException(
                    $"{description} has incorrect map mode flags."
                );
            }

            if (mapController.CurrentPlayerCell != expectedPlayerCell)
            {
                throw new InvalidOperationException(
                    $"{description} expected Player at {expectedPlayerCell}, " +
                    $"but found {mapController.CurrentPlayerCell}."
                );
            }
        }

        private static void VerifyTerminalDialogue(
            SceneTree sceneTree,
            string terminalPath,
            string expectedDialogueId,
            string sceneName
        )
        {
            if (sceneTree.CurrentScene == null)
            {
                throw new InvalidOperationException(
                    $"{sceneName} has no active scene root."
                );
            }

            DialogueInteractableController terminal =
                sceneTree.CurrentScene.GetNode<DialogueInteractableController>(terminalPath);
            if (!string.Equals(
                terminal.DialogueId,
                expectedDialogueId,
                StringComparison.OrdinalIgnoreCase
            ))
            {
                throw new InvalidOperationException(
                    $"{sceneName} Terminal should use dialogue '{expectedDialogueId}', " +
                    $"but uses '{terminal.DialogueId}'."
                );
            }
        }

        private static void VerifySceneTransitionDialogue(
            DialogueDatabase dialogueDatabase,
            string dialogueId,
            string expectedScenePath
        )
        {
            if (!dialogueDatabase.TryGetDialogue(dialogueId, out DialogueDefinition dialogue))
            {
                throw new InvalidOperationException(
                    $"Dialogue '{dialogueId}' was not loaded."
                );
            }

            foreach (DialogueChoiceDefinition choice in dialogue.Choices)
            {
                if (string.Equals(
                        choice.Action,
                        "changeScene",
                        StringComparison.OrdinalIgnoreCase
                    ) &&
                    string.Equals(
                        choice.ScenePath,
                        expectedScenePath,
                        StringComparison.OrdinalIgnoreCase
                    ))
                {
                    return;
                }
            }

            throw new InvalidOperationException(
                $"Dialogue '{dialogueId}' does not provide a changeScene choice to '{expectedScenePath}'."
            );
        }

        private static void ChangeScene(SceneTree sceneTree, string scenePath)
        {
            Error changeResult = sceneTree.ChangeSceneToFile(scenePath);
            if (changeResult != Error.Ok)
            {
                throw new InvalidOperationException(
                    $"Could not change to scene '{scenePath}': {changeResult}."
                );
            }
        }

        private async Task WaitForFrames(SceneTree sceneTree, int frameCount)
        {
            for (int frame = 0; frame < frameCount; frame++)
            {
                await ToSignal(sceneTree, SceneTree.SignalName.ProcessFrame);
            }
        }

        private static void VerifySceneInjection(
            SceneTree sceneTree,
            GameSession expectedSession,
            PlayerDataState expectedPlayerData,
            ItemDatabase expectedItemDatabase,
            string sceneName
        )
        {
            if (sceneTree.CurrentScene is not GameplaySceneRoot gameplaySceneRoot)
            {
                throw new InvalidOperationException(
                    $"{sceneName} is not using GameplaySceneRoot."
                );
            }

            AssertSame(
                expectedSession,
                gameplaySceneRoot.Session,
                $"{sceneName} composition-root session"
            );

            PlayerInteractionController interactionController =
                FindPlayerInteractionController(sceneTree.CurrentScene, sceneName);

            AssertSame(
                expectedPlayerData,
                interactionController.ConfiguredPlayerData,
                $"{sceneName} injected PlayerData"
            );
            AssertSame(
                expectedItemDatabase,
                interactionController.ConfiguredItemDatabase,
                $"{sceneName} injected ItemDatabase"
            );
        }

        private static PlayerInteractionController FindPlayerInteractionController(
            Node sceneRoot,
            string sceneName
        )
        {
            const string relativePath =
                "GroundLayer/WorldObjects/Player/PlayerInteractionController";

            return sceneRoot.GetNode<PlayerInteractionController>(relativePath);
        }

        private static void AssertSame<T>(T expected, T actual, string description)
            where T : class
        {
            if (!ReferenceEquals(expected, actual))
            {
                throw new InvalidOperationException(
                    $"{description} did not retain the original object reference."
                );
            }
        }
    }
}
