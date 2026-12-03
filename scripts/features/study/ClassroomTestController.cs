using Godot;
using RPG2D.Core;

namespace RPG2D.Features.Study
{
    /// <summary>
    /// Provides deterministic time controls for the classroom prototype only.
    /// Each key advances the shared clock; opening UI never changes time.
    /// </summary>
    public partial class ClassroomTestController : Node
    {
        private WorldClock _worldClock = null!;
        private Label _clockLabel = null!;

        public override void _Ready()
        {
            CanvasLayer canvasLayer = new();
            AddChild(canvasLayer);

            _clockLabel = new Label
            {
                Position = new Vector2(16, 16),
                Size = new Vector2(560, 56),
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            canvasLayer.AddChild(_clockLabel);
        }

        public void Configure(WorldClock worldClock)
        {
            _worldClock = worldClock;
            UpdateClockLabel();
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (_worldClock == null ||
                @event is not InputEventKey keyEvent ||
                !keyEvent.Pressed ||
                keyEvent.Echo)
            {
                return;
            }

            int targetMinute = keyEvent.Keycode switch
            {
                Key.F5 => (7 * 60) + 30,
                Key.F6 => 8 * 60,
                Key.F7 => (8 * 60) + 30,
                Key.F8 => 9 * 60,
                _ => -1
            };

            if (targetMinute < 0 || targetMinute <= _worldClock.MinuteOfDay)
            {
                return;
            }

            _worldClock.Advance(targetMinute - _worldClock.MinuteOfDay);
            UpdateClockLabel();
            GetViewport().SetInputAsHandled();
        }

        private void UpdateClockLabel()
        {
            if (_clockLabel == null || _worldClock == null)
            {
                return;
            }

            int hour = _worldClock.MinuteOfDay / 60;
            int minute = _worldClock.MinuteOfDay % 60;
            _clockLabel.Text =
                $"Giờ trong game: {hour:00}:{minute:00} | F5 07:30 (trước giờ) | " +
                "F6 08:00 (bắt đầu) | F7 08:30 (đang học) | F8 09:00 (kết thúc)";
        }
    }
}
