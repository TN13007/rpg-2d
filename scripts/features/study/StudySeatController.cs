using Godot;
using RPG2D.Features.Interaction;

namespace RPG2D.Features.Study
{
    /// <summary>
    /// A classroom seat that participates in the shared front-facing interactable contract.
    /// </summary>
    public partial class StudySeatController : DialogueInteractableController
    {
        [Export]
        public string SeatId { get; set; } = string.Empty;
    }
}
