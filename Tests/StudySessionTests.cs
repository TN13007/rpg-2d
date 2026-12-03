using RPG2D.Features.Exploration;
using RPG2D.Features.Study;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class StudySessionTests
    {
        private static StudyClassDefinition CreateClass(
            string assignedSeatId = "seat_ari",
            int startMinute = 480,
            int endMinute = 540
        )
        {
            return new StudyClassDefinition(
                "morning_class",
                startMinute,
                endMinute,
                assignedSeatId,
                "study_seat_intro",
                "study_basics"
            );
        }

        [Theory]
        [InlineData(479, StudyStartReason.ClassNotStarted)]
        [InlineData(480, StudyStartReason.Started)]
        [InlineData(510, StudyStartReason.Started)]
        [InlineData(539, StudyStartReason.Started)]
        [InlineData(540, StudyStartReason.ClassEnded)]
        [InlineData(600, StudyStartReason.ClassEnded)]
        public void TryStart_WhenTimeChangesAcrossBoundaries_ReturnsExpectedReason(
            int minuteOfDay,
            StudyStartReason expectedReason
        )
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult result = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                minuteOfDay,
                controlLock,
                "Study basics",
                "A placeholder for the future mini-game."
            );

            Assert.Equal(expectedReason, result.Reason);
            Assert.Equal(expectedReason == StudyStartReason.Started, controlLock.IsLocked);
        }

        [Fact]
        public void TryStart_WhenClassHasNoAssignedSeat_ReturnsNoAssignedSeat()
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult result = studyData.TryStart(
                CreateClass(assignedSeatId: string.Empty),
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.Equal(StudyStartReason.NoAssignedSeat, result.Reason);
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void TryStart_WhenPlayerUsesAnotherSeat_ReturnsWrongSeat()
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult result = studyData.TryStart(
                CreateClass(),
                "seat_other",
                510,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.Equal(StudyStartReason.WrongSeat, result.Reason);
            Assert.Null(studyData.ActiveSession);
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void TryStart_WhenAssignedSeatIsMissing_ReturnsNoAssignedSeat()
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult result = studyData.TryStart(
                null,
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.Equal(StudyStartReason.NoAssignedSeat, result.Reason);
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void TryStart_WhenSessionAlreadyExists_ReturnsAlreadyRunning()
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult first = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );
            StudyStartResult second = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.True(first.Started);
            Assert.Equal(StudyStartReason.AlreadyRunning, second.Reason);
            Assert.Single(controlLock.GetOutstandingOwnerTags());
        }

        [Theory]
        [InlineData(StudySessionEndReason.Completed)]
        [InlineData(StudySessionEndReason.Cancelled)]
        public void EndActiveSession_WhenSessionEnds_ReleasesOnlyStudyToken(
            StudySessionEndReason endReason
        )
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();
            System.IDisposable dialogueToken = controlLock.Acquire(LockOwners.Dialogue);

            StudyStartResult start = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.True(start.Started);
            Assert.Equal(2, controlLock.GetOutstandingOwnerTags().Count);

            Assert.True(studyData.EndActiveSession(endReason));

            Assert.Null(studyData.ActiveSession);
            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Dialogue }, controlLock.GetOutstandingOwnerTags());

            dialogueToken.Dispose();
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void TryStart_AfterPreviousSessionEnds_AllowsAnotherSessionInSameClassWindow()
        {
            StudySessionData studyData = new();
            ControlLock controlLock = new();

            StudyStartResult first = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                510,
                controlLock,
                "Study basics",
                "Description"
            );
            studyData.EndActiveSession(StudySessionEndReason.Completed);

            StudyStartResult second = studyData.TryStart(
                CreateClass(),
                "seat_ari",
                520,
                controlLock,
                "Study basics",
                "Description"
            );

            Assert.True(first.Started);
            Assert.True(second.Started);
            Assert.True(controlLock.IsLocked);
            studyData.EndActiveSession(StudySessionEndReason.Cancelled);
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void StudyClassDefinition_IsActiveAt_UsesHalfOpenInterval()
        {
            StudyClassDefinition definition = CreateClass();

            Assert.False(definition.IsActiveAt(479));
            Assert.True(definition.IsActiveAt(480));
            Assert.True(definition.IsActiveAt(539));
            Assert.False(definition.IsActiveAt(540));
        }
    }
}
