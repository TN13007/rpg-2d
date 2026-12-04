using Godot;
using GridMapRules = RPG2D.Features.Exploration.GridMap;

namespace RPG2D.Testing
{
    /// <summary>
    /// Minimal TileMapLayer prototype for testing four-direction Player movement.
    /// The TileSet's "walkable" custom data is the movement authority.
    /// </summary>
    public partial class GridMapTestController : Node2D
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

        private static readonly Color _playerColor = new("#f2b84b");
        private static readonly Color _playerCenterColor = new("#fff2ce");

        private TileMapLayer _groundLayer = null!;
        private Label _positionLabel = null!;
        private Tween? _wallBumpTween;

        [Export] public Vector2I PlayerStartCell { get; set; } = new(1, 1);

        private Vector2I _playerCell = new(1, 1);
        private Vector2I _lastMoveDirection = Vector2I.Zero;
        private float _moveRepeatTimer;
        private Vector2 _playerVisualOffset = Vector2.Zero;

        public override void _Ready()
        {
            _groundLayer = GetNode<TileMapLayer>("GroundLayer");
            _groundLayer.ZIndex = -1;

            // Keep a playable fallback for a new/empty scene. Once tiles are painted
            // in the editor, the authored TileMapLayer is used as-is.
            if (_groundLayer.GetUsedCells().Count == 0)
            {
                PopulateDefaultMap();
            }

            _playerCell = PlayerStartCell;
            if (!IsWalkable(_playerCell.X, _playerCell.Y))
            {
                GD.PushWarning($"Player start cell {_playerCell} is blocked or empty. Moving Player to the first walkable cell.");
                foreach (Vector2I cell in _groundLayer.GetUsedCells())
                {
                    if (IsWalkable(cell.X, cell.Y))
                    {
                        _playerCell = cell;
                        break;
                    }
                }
            }

            CenterMap();
            BuildInterface();
            UpdatePositionLabel();
            QueueRedraw();
        }

        public override void _Process(double delta)
        {
            Vector2I direction = GetMoveDirection();

            if (direction == Vector2I.Zero)
            {
                _lastMoveDirection = Vector2I.Zero;
                _moveRepeatTimer = 0.0f;
                return;
            }

            // A newly pressed direction moves immediately, then waits before repeating.
            if (direction != _lastMoveDirection)
            {
                _lastMoveDirection = direction;
                MovePlayer(direction);
                _moveRepeatTimer = InitialMoveRepeatDelay;
                return;
            }

            _moveRepeatTimer -= (float)delta;
            if (_moveRepeatTimer <= 0.0f)
            {
                MovePlayer(direction);
                _moveRepeatTimer = MoveRepeatInterval;
            }
        }

        public override void _Draw()
        {
            Vector2 playerCenter =
                _groundLayer.Position +
                _groundLayer.MapToLocal(_playerCell) +
                _playerVisualOffset;

            DrawCircle(playerCenter, 11.0f, _playerColor);
            DrawCircle(playerCenter, 4.0f, _playerCenterColor);
        }

        private Vector2I GetMoveDirection()
        {
            Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");

            if (input == Vector2.Zero)
            {
                return Vector2I.Zero;
            }

            // Keep movement strictly grid-based: one cardinal cell at a time.
            if (Mathf.Abs(input.X) >= Mathf.Abs(input.Y))
            {
                return input.X < 0.0f ? Vector2I.Left : Vector2I.Right;
            }

            return input.Y < 0.0f ? Vector2I.Up : Vector2I.Down;
        }

        private void PopulateDefaultMap()
        {
            for (int y = 0; y < _defaultMapRows.Length; y++)
            {
                for (int x = 0; x < _defaultMapRows[y].Length; x++)
                {
                    int atlasX = _defaultMapRows[y][x] == '.' ? FloorAtlasX : WallAtlasX;
                    _groundLayer.SetCell(new Vector2I(x, y), AtlasSourceId, new Vector2I(atlasX, 0));
                }
            }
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
                Text = "TILEMAP — PLAYER MOVEMENT",
                Position = new Vector2(24, 20)
            };
            titleLabel.AddThemeFontSizeOverride("font_size", 22);
            AddChild(titleLabel);

            Label helpLabel = new()
            {
                Text = "Hold WASD / Arrow keys to move | Dark tiles block movement",
                Position = new Vector2(24, 54)
            };
            AddChild(helpLabel);

            _positionLabel = new Label
            {
                Position = new Vector2(24, 82)
            };
            AddChild(_positionLabel);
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
            UpdatePositionLabel();
            QueueRedraw();
        }

        private void PlayWallBump(Vector2I direction)
        {
            // Do not restart the tween on every held-key repeat. Let each impact
            // finish so the short recoil and shake remain visible.
            if (_wallBumpTween is not null && _wallBumpTween.IsRunning())
            {
                return;
            }

            Vector2 pushOffset = new(direction.X * WallBumpDistance, direction.Y * WallBumpDistance);
            Vector2 recoilOffset = -pushOffset * 0.35f;

            _wallBumpTween = CreateTween();
            _wallBumpTween.SetTrans(Tween.TransitionType.Sine);
            _wallBumpTween.TweenMethod(
                Callable.From<Vector2>(SetPlayerVisualOffset),
                _playerVisualOffset,
                pushOffset,
                WallBumpDuration * 0.25
            );
            _wallBumpTween.TweenMethod(
                Callable.From<Vector2>(SetPlayerVisualOffset),
                pushOffset,
                recoilOffset,
                WallBumpDuration * 0.25
            );
            _wallBumpTween.TweenMethod(
                Callable.From<Vector2>(SetPlayerVisualOffset),
                recoilOffset,
                pushOffset * 0.2f,
                WallBumpDuration * 0.2
            );
            _wallBumpTween.TweenMethod(
                Callable.From<Vector2>(SetPlayerVisualOffset),
                pushOffset * 0.2f,
                Vector2.Zero,
                WallBumpDuration * 0.3
            );
        }

        private void StopWallBump()
        {
            if (_wallBumpTween is not null && _wallBumpTween.IsRunning())
            {
                _wallBumpTween.Kill();
            }

            SetPlayerVisualOffset(Vector2.Zero);
        }

        private void SetPlayerVisualOffset(Vector2 offset)
        {
            _playerVisualOffset = offset;
            QueueRedraw();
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
