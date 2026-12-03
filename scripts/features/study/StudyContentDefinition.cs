namespace RPG2D.Features.Study
{
    /// <summary>
    /// Describes the content handed to a future study mini-game.
    /// </summary>
    public sealed class StudyContentDefinition
    {
        public StudyContentDefinition(string id, string title, string description)
        {
            Id = id;
            Title = title;
            Description = description;
        }

        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
    }
}
