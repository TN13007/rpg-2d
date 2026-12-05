using System;
using System.Collections.Generic;
using Godot;
using RPG2D.Bootstrap;
using RPG2D.Features.Exploration;
using RPG2D.Features.Interaction;
using GridMapRules = RPG2D.Features.Exploration.GridMap;

namespace RPG2D.Testing
{
    /// <summary>
    /// Grid-based exploration test. Movement, wall feedback and same-cell
    /// interaction are exercised together with the existing dialogue UI.
    /// </summary>
    [Tool]
    public partial class GridMapTestController : GameplaySceneRoot
    {
        private const int AtlasSourceId = 0;
        private const int FloorAtlasX = 0;
        private const int WallAtlasX = 1;
        private const int TileSize = 32;
        private const string WalkableDataKey = "walkable";

        private const float InitialMoveRepeatDelay = 0.22f;
        private const float MoveRepeatInterval = 0.12f;
        private const float WallBumpDistance = 5.0f;
        private const double WallBumpDuration = 0.16;

        private static readonly string[] _defaultMapRows =
        {
            "############",
            "#..........#",
            "#..####....#",
            "#..#..#....#",
            "#..#..#....#",
            "#..........#",
            "#....##....#",
            "############"
        };

        private static readonly string[] _worldMapRows =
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
        };

        private static readonly string[] _houseInteriorRows =
        {
            "############",
            "#..........#",
            "#..##......#",
            "#..........#",
            "#..........#",
            "#..........#",
            "#..........#",
            "######.#####"
        };

        private TileMapLayer _groundLayer = null!;
        private PlayerController _playerController = null!;
        private PlayerAnimationController _playerAnimationController = null!;
        private PlayerInteractionController _playerInteractionController = null!;
        private Label _positionLabel = null!;
        private Label _interactionLabel = null!;
        private Tween? _wallBumpTween;
        private Node? _currentInteractable;

        [Export] public Vector2I PlayerStartCell { get; set; } = new(1, 1);
        [Export] public Vector2I TerminalCell { get; set; } = new(9, 1);
        [Export] public Vector2I NpcCell { get; set; } = new(2, 5);
        [Export] public string TerminalDialogueId { get; set; } = "terminal_intro";

        [Export] public bool IsWorldMap { get; set; }
        [Export] public bool IsHouseInterior { get; set; }
        [Export] public Vector2I ExitCell { get; set; } = new(6, 7);
        [Export] public string ExteriorScenePath { get; set; } = "res://scenes/prototypes/world_map_test.tscn";
        [Export] public Vector2I ExteriorReturnCell { get; set; } = new(10, 4);

        public Vector2I CurrentPlayerCell => _playerCell;

        private Vector2I _playerCell = new(1, 1);
        private Vector2I _lastMoveDirection = Vector2I.Zero;
        private float _moveRepeatTimer;

        public override void _Ready()
        {
            if (Engine.IsEditorHint())
            {
                ConfigureEditorPreview();
                return;
            }

            base._Ready();

            _groundLayer = GetNode<TileMapLayer>("GroundLayer");
            _groundLayer.ZIndex = -1;

            if (IsWorldMap)
            {
                PopulateMap(_worldMapRows);
            }
            else if (IsHouseInterior)
            {
                PopulateMap(_houseInteriorRows);
            }
            else if (_groundLayer.GetUsedCells().Count == 0)
            {
                PopulateMap(_defaultMapRows);
            }

            _playerController = GetNode<PlayerController>("GroundLayer/WorldObjects/Player");
            _playerAnimationController =
                _playerController.GetNode<PlayerAnimationController>("PlayerAnimationController");
            _playerInteractionController =
                _playerController.GetNode<PlayerInteractionController>("PlayerInteractionController");

            _playerController.SetPhysicsProcess(false);
            _playerController.GetNode<Camera2D>("Camera2D").Enabled = false;
            _playerInteractionController.EnableGridInteractionMode();

            GameSessionHost sessionHost = GetNode<GameSessionHost>("/root/GameSessionHost");
            Vector2I requestedStartCell = sessionHost.ConsumePlayerStartCell(PlayerStartCell);
            _playerCell = IsWalkable(requestedStartCell.X, requestedStartCell.Y)
                ? requestedStartCell
                : FindNearestWalkableCell(requestedStartCell, new HashSet<Vector2I>());

            PlaceInteractables();
            CenterMap();
            BuildInterface();
            UpdatePlayerPosition();
            UpdateCurrentInteractable();
            UpdatePositionLabel();
        }

        public override void _Process(double delta)
        {
            if (_playerController.ControlLock.IsLocked)
            {
                _moveRepeatTimer = 0.0f;
                _lastMoveDirection = Vector2I.Zero;
                return;
            }

            Vector2I direction = GetMoveDirection();

            if (direction == Vector2I.Zero)
            {
                _lastMoveDirection = Vector2I.Zero;
                _moveRepeatTimer = 0.0f;
            }
            else if (direction != _lastMoveDirection)
            {
                _lastMoveDirection = direction;
                MovePlayer(direction);
                if (!IsInsideTree())
                {
                    return;
                }

                _moveRepeatTimer = InitialMoveRepeatDelay;
            }
            else
            {
                _moveRepeatTimer -= (float)delta;
                if (_moveRepeatTimer <= 0.0f)
                {
                    MovePlayer(direction);
                    if (!IsInsideTree())
                    {
                        return;
                    }

                    _moveRepeatTimer = MoveRepeatInterval;
                }
            }

            UpdateCurrentInteractable();

            if (Input.IsActionJustPressed("interact") &&
                _currentInteractable is IInteractable interactable)
            {
                interactable.Interact(_playerController);
            }
        }

        private Vector2I GetMoveDirection()
        {
            Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");

            if (input == Vector2.Zero)
            {
                return Vector2I.Zero;
            }

            if (Mathf.Abs(input.X) >= Mathf.Abs(input.Y))
            {
                return input.X < 0.0f ? Vector2I.Left : Vector2I.Right;
            }

            return input.Y < 0.0f ? Vector2I.Up : Vector2I.Down;
        }

        private void ConfigureEditorPreview()
        {
            _groundLayer = GetNode<TileMapLayer>("GroundLayer");
            _groundLayer.ZIndex = -1;

            if (IsWorldMap)
            {
                PopulateMap(_worldMapRows);
            }
            else if (IsHouseInterior)
            {
                PopulateMap(_houseInteriorRows);
            }
            else
            {
                PopulateMap(_defaultMapRows);
            }

            _groundLayer.Position = Vector2.Zero;

            PlayerController player = GetNode<PlayerController>("GroundLayer/WorldObjects/Player");
            player.Position = _groundLayer.MapToLocal(PlayerStartCell);

            Node2D terminal = GetNode<Node2D>("GroundLayer/WorldObjects/Terminal");
            Node2D npc = GetNode<Node2D>("GroundLayer/WorldObjects/Npc");
            Node2D house = GetNode<Node2D>("GroundLayer/WorldObjects/House");

            house.Visible = IsWorldMap;
            terminal.Visible = !IsWorldMap;
            npc.Visible = !IsWorldMap;

            if (IsWorldMap)
            {
                return;
            }

            HashSet<Vector2I> reservedCells = new() { PlayerStartCell };
            Vector2I terminalCell = FindNearestWalkableCell(TerminalCell, reservedCells);
            reservedCells.Add(terminalCell);
            Vector2I npcCell = FindNearestWalkableCell(NpcCell, reservedCells);

            terminal.Position = _groundLayer.MapToLocal(terminalCell);
            npc.Position = _groundLayer.MapToLocal(npcCell);
        }

        private void PopulateMap(IReadOnlyList<string> rows)
        {
            _groundLayer.Clear();

            for (int y = 0; y < rows.Count; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    int atlasX = rows[y][x] == '.' ? FloorAtlasX : WallAtlasX;
                    _groundLayer.SetCell(new Vector2I(x, y), AtlasSourceId, new Vector2I(atlasX, 0));
                }
            }
        }

        private void PlaceInteractables()
        {
            Node2D terminal = GetNode<Node2D>("GroundLayer/WorldObjects/Terminal");
            Node2D npc = GetNode<Node2D>("GroundLayer/WorldObjects/Npc");
            Node2D house = GetNode<Node2D>("GroundLayer/WorldObjects/House");
            DialogueInteractableController terminalController =
                GetNode<DialogueInteractableController>("GroundLayer/WorldObjects/Terminal");
            terminalController.DialogueId = TerminalDialogueId;

            house.Visible = IsWorldMap;
            if (!IsWorldMap)
            {
                house.RemoveFromGroup("grid_interactables");
            }

            if (IsWorldMap)
            {
                terminal.Visible = false;
                terminal.RemoveFromGroup("grid_interactables");
                npc.Visible = false;
                npc.RemoveFromGroup("grid_interactables");
                return;
            }

            HashSet<Vector2I> reservedCells = new() { _playerCell };

            Vector2I terminalCell = FindNearestWalkableCell(TerminalCell, reservedCells);
            reservedCells.Add(terminalCell);

            Vector2I npcCell = FindNearestWalkableCell(NpcCell, reservedCells);

            terminal.Position = _groundLayer.MapToLocal(terminalCell);
            npc.Position = _groundLayer.MapToLocal(npcCell);
        }

        private Vector2I FindNearestWalkableCell(
            Vector2I preferredCell,
            HashSet<Vector2I> reservedCells)
        {
            Vector2I nearestCell = Vector2I.Zero;
            int nearestDistance = int.MaxValue;

            foreach (Vector2I cell in _groundLayer.GetUsedCells())
            {
                if (reservedCells.Contains(cell) || !IsWalkable(cell.X, cell.Y))
                {
                    continue;
                }

                int distance = Math.Abs(cell.X - preferredCell.X) + Math.Abs(cell.Y - preferredCell.Y);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestCell = cell;
                }
            }

            if (nearestDistance == int.MaxValue)
            {
                throw new InvalidOperationException("The TileMapLayer has no available walkable cell for an interactable.");
            }

            return nearestCell;
        }

        private void CenterMap()
        {
            Rect2I usedRect = _groundLayer.GetUsedRect();
            Vector2 mapPixelSize = new(
                usedRect.Size.X * TileSize,
                usedRect.Size.Y * TileSize
            );
            Vector2 viewportSize = GetViewportRect().Size;

            _groundLayer.Position = new Vector2(
                (viewportSize.X - mapPixelSize.X) / 2.0f - usedRect.Position.X * TileSize,
                (viewportSize.Y - mapPixelSize.Y) / 2.0f + 24.0f - usedRect.Position.Y * TileSize
            );
        }

        private void BuildInterface()
        {
            Label titleLabel = new()
            {
                Text = "GRID — MOVEMENT & INTERACTION",
                Position = new Vector2(24, 16)
            };
            titleLabel.AddThemeFontSizeOverride("font_size", 22);
            AddChild(titleLabel);

            string helpText = IsWorldMap
                ? "Explore the world map  |  Stand on the house icon and press E"
                : IsHouseInterior
                    ? "Explore the house  |  Walk into the doorway at the bottom to leave"
                    : "Hold WASD / Arrow keys to move  |  Stand on an object and press E";

            Label helpLabel = new()
            {
                Text = helpText,
                Position = new Vector2(24, 48)
            };
            AddChild(helpLabel);

            _positionLabel = new Label
            {
                Position = new Vector2(24, 76)
            };
            AddChild(_positionLabel);

            _interactionLabel = new Label
            {
                Position = new Vector2(24, 100)
            };
            AddChild(_interactionLabel);
        }

        private void MovePlayer(Vector2I direction)
        {
            if (!GridMapRules.TryMove(
                _playerCell.X,
                _playerCell.Y,
                direction.X,
                direction.Y,
                IsWalkable,
                out int nextX,
                out int nextY))
            {
                PlayWallBump(direction);
                return;
            }

            StopWallBump();
            _playerCell = new Vector2I(nextX, nextY);
            UpdatePlayerPosition();
            _playerAnimationController.UpdateFromMovement(new Vector2(direction.X, direction.Y));
            _playerAnimationController.UpdateFromMovement(Vector2.Zero);
            UpdatePositionLabel();

            if (IsHouseInterior && _playerCell == ExitCell)
            {
                Error exitResult = GetNode<GameSessionHost>("/root/GameSessionHost").ExitInterior(
                    ExteriorScenePath,
                    ExteriorReturnCell
                );
                if (exitResult != Error.Ok)
                {
                    GD.PushError($"Could not exit the house interior: {exitResult}.");
                }
            }
        }

        private void PlayWallBump(Vector2I direction)
        {
            if (_wallBumpTween is not null && _wallBumpTween.IsRunning())
            {
                return;
            }

            Vector2 basePosition = _groundLayer.MapToLocal(_playerCell);
            Vector2 pushOffset = new(direction.X * WallBumpDistance, direction.Y * WallBumpDistance);
            Vector2 recoilOffset = -pushOffset * 0.35f;

            _wallBumpTween = CreateTween();
            _wallBumpTween.SetTrans(Tween.TransitionType.Sine);
            _wallBumpTween.TweenProperty(
                _playerController,
                "position",
                basePosition + pushOffset,
                WallBumpDuration * 0.25
            );
            _wallBumpTween.TweenProperty(
                _playerController,
                "position",
                basePosition + recoilOffset,
                WallBumpDuration * 0.25
            );
            _wallBumpTween.TweenProperty(
                _playerController,
                "position",
                basePosition + pushOffset * 0.2f,
                WallBumpDuration * 0.2
            );
            _wallBumpTween.TweenProperty(
                _playerController,
                "position",
                basePosition,
                WallBumpDuration * 0.3
            );
        }

        private void StopWallBump()
        {
            if (_wallBumpTween is not null && _wallBumpTween.IsRunning())
            {
                _wallBumpTween.Kill();
            }

            UpdatePlayerPosition();
        }

        private void UpdatePlayerPosition()
        {
            _playerController.Position = _groundLayer.MapToLocal(_playerCell);
        }

        private void UpdateCurrentInteractable()
        {
            if (!IsInsideTree() ||
                !GodotObject.IsInstanceValid(_groundLayer) ||
                !GodotObject.IsInstanceValid(_playerInteractionController))
            {
                return;
            }

            _currentInteractable = null;
            DialogueInteractableController? dialogueInteractable = null;

            foreach (Node node in GetTree().GetNodesInGroup("grid_interactables"))
            {
                if (node is not Node2D interactableNode)
                {
                    continue;
                }

                Vector2I interactableCell = _groundLayer.LocalToMap(
                    _groundLayer.ToLocal(interactableNode.GlobalPosition)
                );

                if (interactableCell != _playerCell)
                {
                    continue;
                }

                _currentInteractable = node;
                dialogueInteractable = node as DialogueInteractableController;
                break;
            }

            _playerInteractionController.SetGridInteractable(dialogueInteractable);

            _interactionLabel.Text = _currentInteractable is null
                ? "Current cell: no interactable"
                : $"Current cell: {_currentInteractable.Name} — press E";
        }

        private bool IsWalkable(int x, int y)
        {
            TileData? tileData = _groundLayer.GetCellTileData(new Vector2I(x, y));
            return tileData is not null && tileData.GetCustomData(WalkableDataKey).AsBool();
        }

        private void UpdatePositionLabel()
        {
            _positionLabel.Text = $"Player cell: ({_playerCell.X}, {_playerCell.Y})";
        }
    }
}
