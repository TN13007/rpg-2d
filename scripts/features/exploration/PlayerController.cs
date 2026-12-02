using System.Collections.Generic;
using Godot;

namespace RPG2D.Features.Exploration
{
    public partial class PlayerController : CharacterBody2D
    {
        private readonly ControlLock _controlLock = new();
        private PlayerAnimationController _animationController = null!;

        /// <summary>
        /// The shared lock used by features that temporarily take movement control from the Player.
        /// </summary>
        public ControlLock ControlLock => _controlLock;

        [Export]
        public float MoveSpeed { get; set; } = 90.0f;

        public override void _Ready()
        {
            _animationController = GetNode<PlayerAnimationController>("PlayerAnimationController");
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_controlLock.IsLocked)
            {
                Velocity = Vector2.Zero;
                MoveAndSlide();
                _animationController.UpdateFromMovement(Vector2.Zero);
                return;
            }

            Vector2 movement = Input.GetVector(
                "move_left",
                "move_right",
                "move_up",
                "move_down"
            );

            if (movement.LengthSquared() > 1.0f)
            {
                movement = movement.Normalized();
            }

            Velocity = movement * MoveSpeed;
            MoveAndSlide();

            _animationController.UpdateFromMovement(movement);
        }

#if DEBUG
        public override void _ExitTree()
        {
            IReadOnlyList<string> outstandingOwnerTags = _controlLock.GetOutstandingOwnerTags();
            if (outstandingOwnerTags.Count > 0)
            {
                GD.PushWarning(
                    $"Player exited with outstanding control locks: {string.Join(", ", outstandingOwnerTags)}."
                );
            }
        }
#endif
    }
}
