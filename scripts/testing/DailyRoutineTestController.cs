using Godot;
using RPG2D.Bootstrap;
using RPG2D.Core;
using RPG2D.Features.Activity;

namespace RPG2D.Testing
{
    /// <summary>
    /// Small standalone scene for exercising the daily routine actions.
    /// </summary>
    public partial class DailyRoutineTestController : Control
    {
        private GameSession _session = null!;
        private Label _statusLabel = null!;
        private Label _resultLabel = null!;
        private SpinBox _durationInput = null!;

        public override void _Ready()
        {
            _session = GetNode<GameSessionHost>("/root/GameSessionHost").Session;
            BuildInterface();
            RefreshStatus();
        }

        private void BuildInterface()
        {
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            MarginContainer margin = new();
            margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            margin.AddThemeConstantOverride("margin_left", 32);
            margin.AddThemeConstantOverride("margin_top", 32);
            margin.AddThemeConstantOverride("margin_right", 32);
            margin.AddThemeConstantOverride("margin_bottom", 32);
            AddChild(margin);

            VBoxContainer content = new();
            content.AddThemeConstantOverride("separation", 16);
            margin.AddChild(content);

            Label title = new()
            {
                Text = "Daily Routine Test",
                ThemeTypeVariation = "HeaderLarge"
            };
            content.AddChild(title);

            _statusLabel = new Label();
            content.AddChild(_statusLabel);

            HBoxContainer durationRow = new();
            durationRow.AddChild(new Label { Text = "Thời lượng Rest / Wait (phút):" });
            _durationInput = new SpinBox
            {
                MinValue = 1,
                MaxValue = 1440,
                Step = 5,
                Value = 120,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            durationRow.AddChild(_durationInput);
            content.AddChild(durationRow);

            HBoxContainer actions = new();
            actions.AddChild(CreateButton("Work (60 phút)", OnWorkPressed));
            actions.AddChild(CreateButton("Tắm (15 phút)", OnBathePressed));
            actions.AddChild(CreateButton("Rest", OnRestPressed));
            actions.AddChild(CreateButton("Wait", OnWaitPressed));
            content.AddChild(actions);

            _resultLabel = new Label
            {
                Text = "Chọn một hành động để xem kết quả.",
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            content.AddChild(_resultLabel);
        }

        private static Button CreateButton(string label, Callable callable)
        {
            Button button = new() { Text = label, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            button.Pressed += () => callable.Call();
            return button;
        }

        private void OnWorkPressed()
        {
            ShowResult(_session.DailyRoutine.TryWork());
        }

        private void OnBathePressed()
        {
            ShowResult(_session.DailyRoutine.TryBathe());
        }

        private void OnRestPressed()
        {
            ShowResult(_session.DailyRoutine.TryRest((int)_durationInput.Value));
        }

        private void OnWaitPressed()
        {
            ShowResult(_session.DailyRoutine.TryWait((int)_durationInput.Value));
        }

        private void ShowResult(ActivityResult result)
        {
            _resultLabel.Text = result.Message;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            WorldClock clock = _session.WorldClock;
            int hour = clock.MinuteOfDay / 60;
            int minute = clock.MinuteOfDay % 60;
            var player = _session.CharacterData.PlayerState;

            _statusLabel.Text =
                $"Day {clock.DayIndex}  {hour:00}:{minute:00}\n" +
                $"Energy: {player.Energy}    Fatigue: {player.Fatigue:0.##}\n" +
                $"Cleanliness: {player.Cleanliness}    Work Skill: {player.WorkSkill}\n" +
                $"Currency: {_session.PlayerData.Currency}";
        }
    }
}