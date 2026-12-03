using System;

namespace RPG2D.Features.Study
{
    /// <summary>
    /// Authored time window and seat/content references for one scheduled class.
    /// </summary>
    public sealed class StudyClassDefinition
    {
        public StudyClassDefinition(
            string id,
            int startMinute,
            int endMinute,
            string assignedSeatId,
            string dialogueId,
            string contentId
        )
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            StartMinute = startMinute;
            EndMinute = endMinute;
            AssignedSeatId = assignedSeatId ?? throw new ArgumentNullException(nameof(assignedSeatId));
            DialogueId = dialogueId ?? throw new ArgumentNullException(nameof(dialogueId));
            ContentId = contentId ?? throw new ArgumentNullException(nameof(contentId));
        }

        public string Id { get; }
        public int StartMinute { get; }
        public int EndMinute { get; }
        public string AssignedSeatId { get; }
        public string DialogueId { get; }
        public string ContentId { get; }

        public bool HasValidTimeWindow =>
            StartMinute >= 0 &&
            StartMinute < WorldClockMinutesPerDay &&
            EndMinute > StartMinute &&
            EndMinute <= WorldClockMinutesPerDay;

        public bool IsActiveAt(int minuteOfDay)
        {
            return HasValidTimeWindow &&
                minuteOfDay >= StartMinute &&
                minuteOfDay < EndMinute;
        }

        private const int WorldClockMinutesPerDay = 24 * 60;
    }
}
