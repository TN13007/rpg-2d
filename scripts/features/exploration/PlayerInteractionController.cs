using System;
using System.Collections.Generic;
using Godot;
using RPG2D.Features.Interaction;
using RPG2D.Features.Interaction.Data;
using RPG2D.Features.PlayerData;
using RPG2D.Features.Shop;
using RPG2D.Core;
using RPG2D.Features.Study;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;

namespace RPG2D.Features.Exploration
{
    public partial class PlayerInteractionController : Node
    {
        private const float InteractionRange = 20.0f;
        private const uint WorldCollisionMask = 1u;
        private const uint InteractionCollisionMask = 2u;

        private PlayerController _playerController = null!;
        private PlayerAnimationController _playerAnimationController = null!;
        private ShapeCast2D _interactionShapeCast = null!;
        private DialogueInteractableController? _currentInteractable;
        private TerminalInteractionUI _interactionUi = null!;
        private DialogueDatabase _dialogueDatabase = null!;
        private PlayerDataState _playerData = null!;
        private ItemDatabase _itemDatabase = null!;
        private bool _isConfigured;
        private ShopController _shopController = null!;
        private WorldClock _worldClock = null!;
        private StudyClassDatabase _studyClassDatabase = null!;
        private StudySessionData _studySessionData = null!;
        private StudySessionUI _studySessionUi = null!;
        private DialogueDefinition? _currentDialogue;
        private IReadOnlyList<DialogueChoiceDefinition> _choiceOptions =
            Array.Empty<DialogueChoiceDefinition>();

        private int _selectedChoiceIndex;
        private bool _isInteractionOpen;
        private IDisposable? _dialogueLockToken;

        internal PlayerDataState ConfiguredPlayerData => _playerData;
        internal ItemDatabase ConfiguredItemDatabase => _itemDatabase;
        internal bool HasStudyClass(string classId)
        {
            return _studyClassDatabase.TryGetClass(classId, out _);
        }

        public void Configure(
            PlayerDataState playerData,
            ItemDatabase itemDatabase,
            ShopState shopState,
            WorldClock worldClock,
            Node sceneRoot
        )
        {
            if (_isConfigured)
            {
                throw new InvalidOperationException(
                    "PlayerInteractionController has already been configured."
                );
            }

            _playerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            _itemDatabase = itemDatabase ?? throw new ArgumentNullException(nameof(itemDatabase));
            ArgumentNullException.ThrowIfNull(shopState);
            _worldClock = worldClock ?? throw new ArgumentNullException(nameof(worldClock));
            ArgumentNullException.ThrowIfNull(sceneRoot);
            _studyClassDatabase = StudyClassDatabase.Load(_dialogueDatabase, sceneRoot);
            _studySessionData = new StudySessionData();
            _shopController.Configure(
                _playerData,
                _itemDatabase,
                shopState,
                _playerController.ControlLock
            );
            _isConfigured = true;
        }

        public override void _Ready()
        {
            ProcessMode = ProcessModeEnum.Always;
            _playerController = GetParent<PlayerController>();
            _playerAnimationController =
                _playerController.GetNode<PlayerAnimationController>("PlayerAnimationController");
            _interactionShapeCast = GetNode<ShapeCast2D>("../InteractionShapeCast2D");
            _interactionShapeCast.CollisionMask = WorldCollisionMask | InteractionCollisionMask;
            _interactionShapeCast.CollideWithAreas = true;
            _interactionShapeCast.CollideWithBodies = true;

            _dialogueDatabase = DialogueDatabase.Load();

            _interactionUi = new TerminalInteractionUI();
            AddChild(_interactionUi);
            _interactionUi.ChoiceHovered += SelectChoice;
            _interactionUi.ChoiceConfirmed += OnChoiceConfirmed;

            _shopController = new ShopController();
            AddChild(_shopController);
            _shopController.LeaveRequested += ReturnToDialogueMenu;

            _studySessionUi = new StudySessionUI();
            AddChild(_studySessionUi);
            _studySessionUi.CompleteRequested += CompleteStudySession;
            _studySessionUi.CancelRequested += CancelStudySession;
        }

        public override void _Process(double delta)
        {
            if (!_isConfigured)
            {
                return;
            }

            if (_studySessionData?.ActiveSession != null)
            {
                HandleStudySessionInput();
                return;
            }

            if (_isInteractionOpen)
            {
                HandleInteractionInput();
                return;
            }

            UpdateCurrentInteractable();

            if (_currentInteractable != null && Input.IsActionJustPressed("interact"))
            {
                OpenInteraction();
            }
        }

        private void UpdateCurrentInteractable()
        {
            _interactionShapeCast.TargetPosition =
                _playerAnimationController.FacingDirection * InteractionRange;
            _interactionShapeCast.ForceShapecastUpdate();

            DialogueInteractableController? interactable = FindNearestInteractable();
            if (_currentInteractable == interactable)
            {
                return;
            }

            _currentInteractable = interactable;
            _interactionUi.SetPromptVisible(_currentInteractable != null);
        }

        private DialogueInteractableController? FindNearestInteractable()
        {
            int collisionCount = _interactionShapeCast.GetCollisionCount();
            if (collisionCount == 0)
            {
                return null;
            }

            Vector2 facingDirection = _playerAnimationController.FacingDirection.Normalized();
            Vector2 castOrigin = _interactionShapeCast.GlobalPosition;

            DialogueInteractableController? nearestInteractable = null;
            float nearestInteractableDistanceSquared = float.MaxValue;
            HashSet<DialogueInteractableController> checkedInteractables = new();

            for (int index = 0; index < collisionCount; index++)
            {
                if (_interactionShapeCast.GetCollider(index) is not CollisionObject2D collider)
                {
                    continue;
                }

                if (collider is not Area2D ||
                    (collider.CollisionLayer & InteractionCollisionMask) == 0u)
                {
                    continue;
                }

                DialogueInteractableController? interactable = FindInteractableOwner(collider);
                if (interactable == null || !checkedInteractables.Add(interactable))
                {
                    continue;
                }

                Vector2 directionToInteractable = interactable.GlobalPosition - castOrigin;
                if (directionToInteractable.Dot(facingDirection) <= 0.0f)
                {
                    continue;
                }

                if (!HasLineOfSightToInteractable(castOrigin, interactable))
                {
                    continue;
                }

                float distanceSquared = directionToInteractable.LengthSquared();
                if (distanceSquared < nearestInteractableDistanceSquared)
                {
                    nearestInteractable = interactable;
                    nearestInteractableDistanceSquared = distanceSquared;
                }
            }

            return nearestInteractable;
        }

        private bool HasLineOfSightToInteractable(
            Vector2 castOrigin,
            DialogueInteractableController interactable)
        {
            Godot.Collections.Array<Rid> excludedRids = new();
            excludedRids.Add(_playerController.GetRid());

            PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(
                castOrigin,
                interactable.GlobalPosition,
                WorldCollisionMask,
                excludedRids
            );
            query.CollideWithAreas = false;
            query.CollideWithBodies = true;

            Godot.Collections.Dictionary result =
                _playerController.GetWorld2D().DirectSpaceState.IntersectRay(query);

            if (result.Count == 0)
            {
                return true;
            }

            if (result["collider"].AsGodotObject() is not Node hitNode)
            {
                return false;
            }

            // The target's own solid collider is expected to be the first world-layer hit.
            // Any other world collider blocks interaction, even if it is very close to the target.
            return FindInteractableOwner(hitNode) == interactable;
        }

        private static DialogueInteractableController? FindInteractableOwner(Node collider)
        {
            Node? currentNode = collider;

            while (currentNode != null)
            {
                if (currentNode is DialogueInteractableController interactable)
                {
                    return interactable;
                }

                currentNode = currentNode.GetParent();
            }

            return null;
        }

        private void HandleInteractionInput()
        {
            if (Input.IsActionJustPressed("ui_cancel") &&
                _currentInteractable?.CanCancelInteraction == true)
            {
                CloseInteraction();
                return;
            }

            if (_shopController.IsOpen)
            {
                _shopController.HandleInput();
                return;
            }

            if (Input.IsActionJustPressed("interaction_menu_up"))
            {
                MoveSelection(-1);
                return;
            }

            if (Input.IsActionJustPressed("interaction_menu_down"))
            {
                MoveSelection(1);
                return;
            }

            if (Input.IsActionJustPressed("interaction_confirm"))
            {
                ConfirmSelection();
            }
        }

        private void MoveSelection(int direction)
        {
            if (_choiceOptions.Count == 0)
            {
                return;
            }

            _selectedChoiceIndex =
                (_selectedChoiceIndex + direction + _choiceOptions.Count) % _choiceOptions.Count;
            _interactionUi.SetSelectedChoice(_selectedChoiceIndex);
        }

        private void SelectChoice(int index)
        {
            if (!_isInteractionOpen ||
                _shopController.IsOpen ||
                index < 0 ||
                index >= _choiceOptions.Count ||
                _selectedChoiceIndex == index)
            {
                return;
            }

            _selectedChoiceIndex = index;
            _interactionUi.SetSelectedChoice(_selectedChoiceIndex);
        }

        private void OnChoiceConfirmed(int index)
        {
            if (index < 0 || index >= _choiceOptions.Count)
            {
                return;
            }

            SelectChoice(index);
            ConfirmSelection();
        }

        private void ConfirmSelection()
        {
            if (_choiceOptions.Count == 0)
            {
                AdvanceDialogue();
                return;
            }

            if (_selectedChoiceIndex < 0 ||
                _selectedChoiceIndex >= _choiceOptions.Count)
            {
                return;
            }

            DialogueChoiceDefinition choice = _choiceOptions[_selectedChoiceIndex];

            if (string.Equals(choice.Action, "changeScene", StringComparison.OrdinalIgnoreCase))
            {
                if (!DialogueChoiceDefinition.IsSupportedScenePath(choice.ScenePath))
                {
                    _interactionUi.SetFeedback("Đường dẫn scene không hợp lệ.");
                    return;
                }

                Error changeSceneResult = GetTree().ChangeSceneToFile(choice.ScenePath);
                if (changeSceneResult != Error.Ok)
                {
                    _interactionUi.SetFeedback(
                        $"Không thể chuyển scene '{choice.ScenePath}': {changeSceneResult}."
                    );
                }

                return;
            }

            if (string.Equals(choice.Action, "startStudy", StringComparison.OrdinalIgnoreCase))
            {
                StartStudySession(choice);
                return;
            }

            if (string.Equals(choice.Action, "openShop", StringComparison.OrdinalIgnoreCase))
            {
                if (!DialogueChoiceDefinition.IsSupportedShopMode(choice.ShopMode) ||
                    !Enum.TryParse(choice.ShopMode, true, out ShopMode shopMode) ||
                    !Enum.IsDefined(shopMode))
                {
                    _interactionUi.SetFeedback("Chế độ cửa hàng không hợp lệ.");
                    return;
                }

                OpenShop(shopMode);
                return;
            }

            if (choice.ClosesInteraction)
            {
                CloseInteraction();
                return;
            }

            if (!string.IsNullOrWhiteSpace(choice.NextDialogueId))
            {
                ShowDialogue(choice.NextDialogueId);
                return;
            }

            _interactionUi.SetFeedback($"Bạn chọn: {choice.Text}");
        }

        private void AdvanceDialogue()
        {
            if (_currentDialogue == null ||
                string.IsNullOrWhiteSpace(_currentDialogue.NextDialogueId))
            {
                return;
            }

            ShowDialogue(_currentDialogue.NextDialogueId);
        }

        private void OpenInteraction()
        {
            if (_currentInteractable == null)
            {
                return;
            }

            if (!_dialogueDatabase.TryGetDialogue(
                _currentInteractable.DialogueId,
                out DialogueDefinition dialogue))
            {
                GD.PushWarning(
                    $"Interactable '{_currentInteractable.Name}' references missing dialogue ID '{_currentInteractable.DialogueId}'."
                );
                return;
            }

            _dialogueLockToken ??= _playerController.ControlLock.Acquire(LockOwners.Dialogue);
            _isInteractionOpen = true;
            ShowDialogue(dialogue);
            _interactionUi.SetPromptVisible(false);
        }

        private void OpenShop(ShopMode mode)
        {
            if (!_shopController.Open(mode))
            {
                _interactionUi.SetFeedback("Không thể mở cửa hàng.");
                return;
            }

            _interactionUi.HideInteraction();
        }

        private void ReturnToDialogueMenu()
        {
            _shopController.Close();

            if (_currentDialogue == null)
            {
                CloseInteraction();
                return;
            }

            ShowDialogue(_currentDialogue);
        }

        private void ShowDialogue(string dialogueId)
        {
            if (!_dialogueDatabase.TryGetDialogue(dialogueId, out DialogueDefinition dialogue))
            {
                GD.PushWarning($"Dialogue references missing nextDialogueId '{dialogueId}'.");
                return;
            }

            ShowDialogue(dialogue);
        }

        private void ShowDialogue(DialogueDefinition dialogue)
        {
            _currentDialogue = dialogue;
            _choiceOptions = dialogue.Choices;
            _selectedChoiceIndex = 0;

            List<string> choiceTexts = new();
            foreach (DialogueChoiceDefinition choice in _choiceOptions)
            {
                choiceTexts.Add(choice.Text);
            }

            _interactionUi.ShowInteraction(
                dialogue.Title,
                dialogue.Message,
                choiceTexts,
                _selectedChoiceIndex
            );
        }

        private void CloseInteraction()
        {
            _isInteractionOpen = false;
            _currentDialogue = null;
            _choiceOptions = Array.Empty<DialogueChoiceDefinition>();
            _shopController.Close();
            _interactionUi.HideInteraction();
            ReleaseDialogueLock();
            _interactionUi.SetPromptVisible(_currentInteractable != null);
        }

        public override void _ExitTree()
        {
            ReleaseDialogueLock();
            _studySessionData?.EndActiveSession(StudySessionEndReason.Cancelled);
        }

        private void StartStudySession(DialogueChoiceDefinition choice)
        {
            if (_currentInteractable == null ||
                string.IsNullOrWhiteSpace(_currentInteractable.InteractableId))
            {
                StudyStartResult missingSeat = _studySessionData.TryStart(
                    null,
                    null,
                    _worldClock.MinuteOfDay,
                    _playerController.ControlLock,
                    string.Empty,
                    string.Empty
                );
                PresentStudyStartResult(missingSeat, choice.ClassId, null);
                return;
            }

            string interactedSeatId = _currentInteractable.InteractableId;

            if (!_studyClassDatabase.TryGetClass(choice.ClassId, out StudyClassDefinition classDefinition) ||
                !_studyClassDatabase.TryGetContent(classDefinition.ContentId, out StudyContentDefinition content))
            {
                StudyStartResult missingConfiguration = _studySessionData.TryStart(
                    null,
                    interactedSeatId,
                    _worldClock.MinuteOfDay,
                    _playerController.ControlLock,
                    string.Empty,
                    string.Empty
                );
                PresentStudyStartResult(missingConfiguration, choice.ClassId, null);
                return;
            }

            StudyStartResult result = _studySessionData.TryStart(
                classDefinition,
                interactedSeatId,
                _worldClock.MinuteOfDay,
                _playerController.ControlLock,
                content.Title,
                content.Description
            );
            PresentStudyStartResult(result, choice.ClassId, result.Session);
        }

        private void PresentStudyStartResult(
            StudyStartResult result,
            string classId,
            StudySession? session
        )
        {
            switch (result.Reason)
            {
                case StudyStartReason.Started:
                    CloseInteraction();
                    _interactionUi.SetPromptVisible(false);
                    _studySessionUi.ShowSession(session!);
                    break;
                case StudyStartReason.NoAssignedSeat:
                    GD.PushError($"Study class '{classId}' has no valid assigned seat.");
                    _interactionUi.SetFeedback("Lớp học chưa có chỗ ngồi được phân công hợp lệ.");
                    break;
                case StudyStartReason.WrongSeat:
                    _interactionUi.SetFeedback("Đây không phải chỗ ngồi được phân công cho bạn.");
                    break;
                case StudyStartReason.ClassNotStarted:
                    _interactionUi.SetFeedback("Chưa đến giờ học.");
                    break;
                case StudyStartReason.ClassEnded:
                    _interactionUi.SetFeedback("Tiết học đã kết thúc.");
                    break;
                case StudyStartReason.AlreadyRunning:
                    _interactionUi.SetFeedback("Bạn đang tham gia một buổi học khác.");
                    break;
            }
        }

        private void HandleStudySessionInput()
        {
            if (Input.IsActionJustPressed("ui_cancel"))
            {
                CancelStudySession();
            }
            else if (Input.IsActionJustPressed("interaction_confirm"))
            {
                CompleteStudySession();
            }
        }

        private void CompleteStudySession()
        {
            if (_studySessionData.EndActiveSession(StudySessionEndReason.Completed))
            {
                _studySessionUi.HideSession();
                RefreshCurrentInteractable();
            }
        }

        private void CancelStudySession()
        {
            if (_studySessionData.EndActiveSession(StudySessionEndReason.Cancelled))
            {
                _studySessionUi.HideSession();
                RefreshCurrentInteractable();
            }
        }

        private void RefreshCurrentInteractable()
        {
            _currentInteractable = null;
            UpdateCurrentInteractable();
        }

        private void ReleaseDialogueLock()
        {
            _dialogueLockToken?.Dispose();
            _dialogueLockToken = null;
        }
    }
}
