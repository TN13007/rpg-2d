using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using RPG2D.Bootstrap;
using RPG2D.Features.Exploration;
using RPG2D.Features.Shop;

namespace RPG2D.Testing
{
    public partial class ControlLockIntegrationTestRunner : Node
    {
        private const string TestArgument = "--control-lock-integration-test";
        private const string PlayerScenePath = "res://scenes/characters/player.tscn";
        private PlayerController? _testPlayer;

        public override async void _Ready()
        {
            if (!Array.Exists(OS.GetCmdlineUserArgs(), argument => argument == TestArgument))
            {
                return;
            }

            try
            {
                await RunIntegrationTests();
                GD.Print("ControlLock Godot integration tests passed.");
                GetTree().Quit();
            }
            catch (Exception exception)
            {
                Input.ActionRelease("move_right");
                if (_testPlayer != null && GodotObject.IsInstanceValid(_testPlayer))
                {
                    _testPlayer.QueueFree();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }

                GD.PushError($"ControlLock Godot integration tests failed: {exception}");
                GetTree().Quit(1);
            }
        }

        private async Task RunIntegrationTests()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

            PackedScene playerScene = GD.Load<PackedScene>(PlayerScenePath)
                ?? throw new InvalidOperationException($"Could not load '{PlayerScenePath}'.");

            PlayerController player = playerScene.Instantiate<PlayerController>();
            _testPlayer = player;
            GetTree().Root.AddChild(player);
            await WaitPhysicsFrames(2);

            GameSessionHost sessionHost = GetNode<GameSessionHost>("/root/GameSessionHost");
            PlayerInteractionController interactionController =
                player.GetNode<PlayerInteractionController>("PlayerInteractionController");
            interactionController.Configure(
                sessionHost.Session.PlayerData,
                sessionHost.Session.ItemDatabase,
                sessionHost.Session.ShopState,
                sessionHost.Session.WorldClock,
                player
            );

            Vector2 initialPosition = player.GlobalPosition;
            Input.ActionPress("move_right");
            await WaitPhysicsFrames(3);
            Assert(
                player.Velocity.X > 0.0f && player.GlobalPosition.X > initialPosition.X,
                "Player should move when movement input is pressed without a lock."
            );

            IDisposable dialogueToken = player.ControlLock.Acquire(LockOwners.Dialogue);
            IDisposable shopToken = player.ControlLock.Acquire(LockOwners.Shop);
            Vector2 lockedPosition = player.GlobalPosition;
            await WaitPhysicsFrames(2);
            Assert(player.Velocity == Vector2.Zero, "Player velocity should be zero while locked.");
            Assert(
                player.GlobalPosition.DistanceTo(lockedPosition) < 0.01f,
                "Player position should not change while locked."
            );

            AnimationNodeStateMachinePlayback playback = player
                .GetNode<AnimationTree>("AnimationTree")
                .Get("parameters/playback")
                .As<AnimationNodeStateMachinePlayback>();
            Assert(
                playback.GetCurrentNode() == new StringName("Idle"),
                "Player animation should transition to Idle while locked."
            );

            dialogueToken.Dispose();
            await WaitPhysicsFrames(2);
            Assert(
                player.ControlLock.IsLocked && player.Velocity == Vector2.Zero,
                "Releasing one of two owners must not restore Player movement."
            );

            shopToken.Dispose();
            await WaitPhysicsFrames(3);
            Assert(
                !player.ControlLock.IsLocked &&
                player.Velocity.X > 0.0f &&
                player.GlobalPosition.X > lockedPosition.X,
                "Player movement should resume after the final lock is released."
            );
            Input.ActionRelease("move_right");

            ShopController shopController = player
                .GetNode<Node>("PlayerInteractionController")
                .GetChildren()
                .OfType<ShopController>()
                .SingleOrDefault()
                ?? throw new InvalidOperationException("PlayerInteractionController did not create a ShopController.");
            Assert(
                shopController.Open(ShopMode.Buying),
                "Configured Shop should open in the integration scene."
            );
            Assert(
                player.ControlLock.GetOutstandingOwnerTags().Contains(LockOwners.Shop),
                "Opening Shop should acquire its own Shop token."
            );

            shopController.Close();
            Assert(
                !player.ControlLock.GetOutstandingOwnerTags().Contains(LockOwners.Shop),
                "Closing Shop should release its Shop token."
            );
            Assert(shopController.Open(ShopMode.Buying), "Shop should be reopenable after closing.");

            shopController.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Assert(
                !player.ControlLock.GetOutstandingOwnerTags().Contains(LockOwners.Shop),
                "Removing ShopController from the SceneTree should release its Shop token."
            );

            player.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _testPlayer = null;
        }

        private async Task WaitPhysicsFrames(int count)
        {
            for (int index = 0; index < count; index++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
