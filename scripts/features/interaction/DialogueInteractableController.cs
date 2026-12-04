using Godot;
using RPG2D.Features.Exploration;

namespace RPG2D.Features.Interaction
{
    /// <summary>
    /// Contract for an object that can react when the Player shares its grid cell.
    /// </summary>
    public interface IInteractable
    {
        void Interact(Node interactor);
    }

    public partial class DialogueInteractableController : Node2D, IInteractable
    {
        [Export]
        public string DialogueId { get; set; } = string.Empty;

        [Export]
        public bool CanCancelInteraction { get; set; } = true;

        public override void _Ready()
        {
            AddToGroup("grid_interactables");
        }

        public void Interact(Node interactor)
        {
            PlayerInteractionController? interactionController =
                interactor.GetNodeOrNull<PlayerInteractionController>("PlayerInteractionController");

            if (interactionController == null)
            {
                GD.PushWarning(
                    $"Cannot interact with '{Name}': the interactor has no PlayerInteractionController child."
                );
                return;
            }

            interactionController.TryOpenInteraction(this);
        }
    }
}
