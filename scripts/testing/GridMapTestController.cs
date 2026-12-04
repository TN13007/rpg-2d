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
        [Export] public Vector2I PlayerStartCell { get; set; } = new(1, 1);

        private Vector2I _playerCell = new(1, 1);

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

        public override void _Draw()
        {
            Vector2 playerCenter = _groundLayer.Position + _groundLayer.MapToLocal(_playerCell);
            DrawCircle(playerCenter, 11.0f, _playerColor);
            DrawCircle(playerCenter, 4.0f, _playerCenterColor);
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event is not InputEventKey keyEvent ||
                !keyEvent.Pressed ||
                keyEvent.Echo)
            {
                return;
            }

            Vector2I direction;
            if (keyEvent.IsActionPressed("move_up"))
            {
                direction = Vector2I.Up;
            }
            else if (keyEvent.IsActionPressed("move_down"))
            {
                direction = Vector2I.Down;
            }
            else if (keyEvent.IsActionPressed("move_left"))
            {
                direction = Vector2I.Left;
            }
            else if (keyEvent.IsActionPressed("move_right"))
            {
                direction = Vector2I.Right;
            }
            else
            {
                return;
            }

            MovePlayer(direction);
            GetViewport().SetInputAsHandled();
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
                Text = "WASD / Arrow keys: move one cell | Dark tiles block movement",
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
                return;
            }

            _playerCell = new Vector2I(nextX, nextY);
            UpdatePositionLabel();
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
