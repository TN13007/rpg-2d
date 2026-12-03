using System;
using Godot;

namespace RPG2D.Features.Study
{
    public partial class StudySessionUI : Node
    {
        public event Action? CompleteRequested;
        public event Action? CancelRequested;

        private PanelContainer _panel = null!;
        private Label _titleLabel = null!;
        private Label _descriptionLabel = null!;

        public override void _Ready()
        {
            BuildInterface();
        }

        public void ShowSession(StudySession session)
        {
            _titleLabel.Text = session.ContentTitle;
            _descriptionLabel.Text =
                $"{session.ContentDescription}\n\nContent ID: {session.ContentId}\n" +
                "Space — Hoàn tất    Esc — Hủy buổi học";
            _panel.Visible = true;
        }

        public void HideSession()
        {
            _panel.Visible = false;
        }

        private void BuildInterface()
        {
            CanvasLayer canvasLayer = new();
            AddChild(canvasLayer);

            _panel = new PanelContainer
            {
                Visible = false,
                AnchorLeft = 0.15f,
                AnchorTop = 0.3f,
                AnchorRight = 0.85f,
                AnchorBottom = 0.7f
            };
            canvasLayer.AddChild(_panel);

            VBoxContainer content = new();
            content.AddThemeConstantOverride("separation", 12);
            _panel.AddChild(content);

            _titleLabel = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center
            };
            content.AddChild(_titleLabel);

            _descriptionLabel = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            content.AddChild(_descriptionLabel);

            HBoxContainer actions = new();
            actions.Alignment = BoxContainer.AlignmentMode.Center;
            actions.AddThemeConstantOverride("separation", 12);
            content.AddChild(actions);

            Button completeButton = new()
            {
                Text = "Hoàn tất",
                CustomMinimumSize = new Vector2(120, 36)
            };
            completeButton.Pressed += () => CompleteRequested?.Invoke();
            actions.AddChild(completeButton);

            Button cancelButton = new()
            {
                Text = "Hủy buổi học",
                CustomMinimumSize = new Vector2(120, 36)
            };
            cancelButton.Pressed += () => CancelRequested?.Invoke();
            actions.AddChild(cancelButton);
        }
    }
}
