using Godot;
using RPG2D.Features.Exploration;

namespace RPG2D.Testing
{
    /// <summary>
    /// Minimal grid-map scene for testing four-direction Player movement.
    /// </summary>
    public partial class GridMapTestController : Control
    {
        private const int TileSize = 52;
        private const int MapOriginTop = 116;

        private static readonly string[] _mapRows =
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

        private static readonly Color _walkableColor = new("#667b75");
        private static readonly Color _blockedColor = new("#29343d");
        private static readonly Color _gridLineColor = new("#18232b");
        private static readonly Color _playerColor = new("#f2b84b");
        private static readonly Color _playerCenterColor = new("#fff2ce");

        private GridMap _map = null!;
        private Label _titleLabel = null!;
        private Label _helpLabel = null!;
        private Label _positionLabel = null!;
        private int _playerX = 1;
        private int _playerY = 1;

        public override void _Ready()
        {
            _map = new GridMap(_mapRows);
            BuildInterface();
            UpdatePositionLabel();
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 mapSize = new(_map.Width * TileSize, _map.Height * TileSize);
            Vector2 viewportSize = GetViewportRect().Size;
            Vector2 mapOrigin = new(
                (viewportSize.X - mapSize.X) / 2.0f,
                MapOriginTop
            );

            for (int y = 0; y < _map.Height; y++)
            {
                for (int x = 0; x < _map.Width; x++)
                {
                    Rect2 tileRect = new(
                        mapOrigin + new Vector2(x * TileSize, y * TileSize),
                        new Vector2(TileSize, TileSize)
                    );

                    Color tileColor = _map.IsWalkable(x, y)
                        ? _walkableColor
                        : _blockedColor;

                    DrawRect(tileRect, tileColor);
                    DrawRect(tileRect, _gridLineColor, false, 1.0f);
                }
            }

            Vector2 playerCenter = mapOrigin + new Vector2(
                (_playerX + 0.5f) * TileSize,
                (_playerY + 0.5f) * TileSize
            );

            DrawCircle(playerCenter, 17.0f, _playerColor);
            DrawCircle(playerCenter, 6.0f, _playerCenterColor);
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

        private void BuildInterface()
        {
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            MouseFilter = MouseFilterEnum.Ignore;

            _titleLabel = new Label
            {
                Text = "GRID MAP — PLAYER MOVEMENT",
                Position = new Vector2(32, 24)
            };
            _titleLabel.AddThemeFontSizeOverride("font_size", 24);
            AddChild(_titleLabel);

            _helpLabel = new Label
            {
                Text = "Di chuyển: WASD hoặc phím mũi tên | Mỗi lần nhấn = 1 ô",
                Position = new Vector2(32, 62)
            };
            AddChild(_helpLabel);

            _positionLabel = new Label
            {
                Position = new Vector2(32, 92)
            };
            AddChild(_positionLabel);
        }

        private void MovePlayer(Vector2I direction)
        {
            if (!_map.TryMove(
                _playerX,
                _playerY,
                direction.X,
                direction.Y,
                out int nextX,
                out int nextY))
            {
                return;
            }

            _playerX = nextX;
            _playerY = nextY;
            UpdatePositionLabel();
            QueueRedraw();
        }

        private void UpdatePositionLabel()
        {
            _positionLabel.Text = $"Player cell: ({_playerX}, {_playerY})";
        }
    }
}
