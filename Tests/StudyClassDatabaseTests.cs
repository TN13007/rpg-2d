using System.Collections.Generic;
using RPG2D.Features.Study;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class StudyClassDatabaseTests
    {
        private const string ValidClasses = """
            {
              "schemaVersion": 1,
              "classes": [{
                "id": "morning_class",
                "startMinute": 480,
                "endMinute": 540,
                "assignedSeatId": "seat_ari",
                "dialogueId": "study_seat_intro",
                "contentId": "study_basics"
              }]
            }
            """;

        private const string ValidContents = """
            {
              "schemaVersion": 1,
              "contents": [{
                "id": "study_basics",
                "title": "Study basics",
                "description": "Future mini-game handoff."
              }]
            }
            """;

        private static readonly HashSet<string> DialogueIds =
            new(System.StringComparer.OrdinalIgnoreCase) { "study_seat_intro" };

        private static readonly HashSet<string> SeatIds =
            new(System.StringComparer.OrdinalIgnoreCase) { "seat_ari", "seat_other" };

        [Fact]
        public void FromJson_WhenReferencesAndTimeWindowAreValid_LoadsClassAndContent()
        {
            StudyClassDatabase database = StudyClassDatabase.FromJson(
                ValidClasses,
                ValidContents,
                DialogueIds,
                SeatIds,
                out IReadOnlyList<string> diagnostics
            );

            Assert.Empty(diagnostics);
            Assert.True(database.TryGetClass("MORNING_CLASS", out StudyClassDefinition definition));
            Assert.Equal("seat_ari", definition.AssignedSeatId);
            Assert.True(database.TryGetContent("study_basics", out StudyContentDefinition content));
            Assert.Equal("Study basics", content.Title);
        }

        [Theory]
        [InlineData(-1, 540)]
        [InlineData(480, 480)]
        [InlineData(540, 480)]
        [InlineData(0, 1441)]
        public void FromJson_WhenTimeWindowIsInvalid_RejectsClass(
            int startMinute,
            int endMinute
        )
        {
            string classes = ValidClasses
                .Replace("\"startMinute\": 480", $"\"startMinute\": {startMinute}")
                .Replace("\"endMinute\": 540", $"\"endMinute\": {endMinute}");

            StudyClassDatabase database = StudyClassDatabase.FromJson(
                classes,
                ValidContents,
                DialogueIds,
                SeatIds,
                out IReadOnlyList<string> diagnostics
            );

            Assert.False(database.TryGetClass("morning_class", out _));
            Assert.NotEmpty(diagnostics);
        }

        [Theory]
        [InlineData("missing_seat", "study_seat_intro", "study_basics")]
        [InlineData("seat_ari", "missing_dialogue", "study_basics")]
        [InlineData("seat_ari", "study_seat_intro", "missing_content")]
        public void FromJson_WhenAReferenceDoesNotResolve_RejectsClass(
            string seatId,
            string dialogueId,
            string contentId
        )
        {
            string classes = ValidClasses
                .Replace("seat_ari", seatId)
                .Replace("study_seat_intro", dialogueId)
                .Replace("study_basics", contentId);

            StudyClassDatabase database = StudyClassDatabase.FromJson(
                classes,
                ValidContents,
                DialogueIds,
                SeatIds,
                out IReadOnlyList<string> diagnostics
            );

            Assert.False(database.TryGetClass("morning_class", out _));
            Assert.NotEmpty(diagnostics);
        }

        [Fact]
        public void FromJson_WhenAssignedSeatIsMissing_RejectsClassWithDiagnostic()
        {
            string classes = ValidClasses.Replace("\"assignedSeatId\": \"seat_ari\"", "\"assignedSeatId\": \"\"");

            StudyClassDatabase database = StudyClassDatabase.FromJson(
                classes,
                ValidContents,
                DialogueIds,
                SeatIds,
                out IReadOnlyList<string> diagnostics
            );

            Assert.False(database.TryGetClass("morning_class", out _));
            Assert.Contains(diagnostics, message => message.Contains("assigned seat"));
        }
    }
}
