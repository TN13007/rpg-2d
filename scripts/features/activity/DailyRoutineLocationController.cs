using System;
using Godot;
using RPG2D.Bootstrap;
using RPG2D.Core;
using RPG2D.Features.Exploration;
using RPG2D.Features.Interaction;

namespace RPG2D.Features.Activity
{
    public partial class DailyRoutineLocationController : Node2D, IInteractable
    {
        public enum LocationMode
        {
            Home,
            Work
        }

        [Export]
        public LocationMode Mode { get; set; }

        private GameSession _session = null!;
        private CanvasLayer _canvasLayer = null!;
        private PanelContainer _panel = null!;
        private Label _titleLabel = null!;
        private Label _statusLabel = null!;
        private Label _feedbackLabel = null!;
        private SpinBox _durationInput = null!;
        private Button _workButton = null!;
        private Button _restButton = null!;
        private Button _waitButton = null!;
        private Button _nextDayButton = null!;
        private IDisposable? _controlLockToken;
        private bool _isOpen;

        public override void _Ready()
        {
            _session = GetNode<GameSessionHost>("/root/GameSessionHost").Session;
            AddToGroup("grid_interactables");
            BuildInterface();
        }

        public override void _Process(double delta)
        {
            if (_isOpen && Input.IsActionJustPressed("ui_cancel"))
            {
                CloseInteraction();
            }
        }

        public void Interact(Node interactor)
        {
            if (_isOpen || interactor is not PlayerController player)
            {
                return;
            }

            _controlLockToken = player.ControlLock.Acquire(LockOwners.Dialogue);
            _isOpen = true;
            _feedbackLabel.Text = string.Empty;
            RefreshStatus();
            _panel.Visible = true;
        }

        public override void _ExitTree()
        {
            CloseInteraction();
        }

        private void BuildInterface()
        {
            _canvasLayer = new CanvasLayer();
            AddChild(_canvasLayer);

            _panel = new PanelContainer
            {
                Visible = false,
                CustomMinimumSize = new Vector2(480, 280),
                AnchorLeft = 0.5f,
                AnchorTop = 0.5f,
                AnchorRight = 0.5f,
                AnchorBottom = 0.5f,
                OffsetLeft = -240,
                OffsetTop = -140,
                OffsetRight = 240,
                OffsetBottom = 140
            };
            _canvasLayer.AddChild(_panel);

            VBoxContainer content = new();
            content.AddThemeConstantOverride("separation", 10);
            _panel.AddChild(content);

            _titleLabel = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center
            };
            content.AddChild(_titleLabel);

            _statusLabel = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            content.AddChild(_statusLabel);

            _durationInput = new SpinBox
            {
                MinValue = 1,
                MaxValue = 1440,
                Step = 5,
                Value = 410,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            if (Mode == LocationMode.Home)
            {
                content.AddChild(new Label { Text = "Thời lượng Wait / Rest (phút):" });
                content.AddChild(_durationInput);
            }

            _feedbackLabel = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            content.AddChild(_feedbackLabel);

            _workButton = CreateButton("Bắt đầu ca làm (60 phút)", OnWorkPressed);
            _restButton = CreateButton("Nghỉ ngơi", OnRestPressed);
            _waitButton = CreateButton("Chờ theo thời lượng", OnWaitPressed);
            _nextDayButton = CreateButton("Chờ đến ngày tiếp theo", OnNextDayPressed);

            if (Mode == LocationMode.Work)
            {
                _titleLabel.Text = "Nơi làm việc";
                content.AddChild(_workButton);
            }
            else
            {
                _titleLabel.Text = "Nhà";
                content.AddChild(_restButton);
                content.AddChild(_waitButton);
                content.AddChild(_nextDayButton);
            }

            content.AddChild(CreateButton("Đóng (Esc)", CloseInteraction));
        }

        private static Button CreateButton(string text, Action callback)
        {
            Button button = new()
            {
                Text = text,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            button.Pressed += callback;
            return button;
        }

        private void OnWorkPressed()
        {
            ShowResult(_session.DailyRoutine.TryWork());
        }

        private void OnRestPressed()
        {
            ShowResult(_session.DailyRoutine.TryRest((int)_durationInput.Value));
        }

        private void OnWaitPressed()
        {
            ShowResult(_session.DailyRoutine.TryWait((int)_durationInput.Value));
        }

        private void OnNextDayPressed()
        {
            int minutesUntilNextDay = WorldClock.MinutesPerDay - _session.WorldClock.MinuteOfDay;
            ShowResult(_session.DailyRoutine.TryWait(minutesUntilNextDay));
        }

        private void ShowResult(ActivityResult result)
        {
            _feedbackLabel.Text = result.Message;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            WorldClock clock = _session.WorldClock;
            int hour = clock.MinuteOfDay / 60;
            int minute = clock.MinuteOfDay % 60;
            var player = _session.CharacterData.PlayerState;

            _statusLabel.Text =
                $"Ngày {clock.DayIndex} — {hour:00}:{minute:00}\n" +
                $"Energy: {player.Energy}    Fatigue: {player.Fatigue:0.##}\n" +
                $"Cleanliness: {player.Cleanliness}    Work Skill: {player.WorkSkill}\n" +
                $"Currency: {_session.PlayerData.Currency}";
        }

        private void CloseInteraction()
        {
            _isOpen = false;
            if (GodotObject.IsInstanceValid(_panel))
            {
                _panel.Visible = false;
            }

            _controlLockToken?.Dispose();
            _controlLockToken = null;
        }
    }
}
