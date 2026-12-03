using System;
using RPG2D.Core;
using RPG2D.Features.Exploration;

namespace RPG2D.Features.Study
{
    /// <summary>
    /// Owns the single active Study Session for this Player interaction flow.
    /// </summary>
    public sealed class StudySessionData
    {
        public StudySession? ActiveSession { get; private set; }

        public StudyStartResult TryStart(
            StudyClassDefinition? classDefinition,
            string? interactedSeatId,
            int minuteOfDay,
            ControlLock controlLock,
            string contentTitle,
            string contentDescription
        )
        {
            ArgumentNullException.ThrowIfNull(controlLock);

            if (minuteOfDay < 0 || minuteOfDay >= WorldClock.MinutesPerDay)
            {
                throw new ArgumentOutOfRangeException(nameof(minuteOfDay));
            }

            if (ActiveSession != null)
            {
                return StudyStartResult.Rejected(StudyStartReason.AlreadyRunning);
            }

            if (classDefinition == null ||
                string.IsNullOrWhiteSpace(classDefinition.AssignedSeatId))
            {
                return StudyStartResult.Rejected(StudyStartReason.NoAssignedSeat);
            }

            if (!string.Equals(
                classDefinition.AssignedSeatId,
                interactedSeatId,
                StringComparison.OrdinalIgnoreCase
            ))
            {
                return StudyStartResult.Rejected(StudyStartReason.WrongSeat);
            }

            if (!classDefinition.HasValidTimeWindow)
            {
                return StudyStartResult.Rejected(StudyStartReason.NoAssignedSeat);
            }

            if (minuteOfDay < classDefinition.StartMinute)
            {
                return StudyStartResult.Rejected(StudyStartReason.ClassNotStarted);
            }

            if (minuteOfDay >= classDefinition.EndMinute)
            {
                return StudyStartResult.Rejected(StudyStartReason.ClassEnded);
            }

            IDisposable token = controlLock.Acquire(LockOwners.Study);
            ActiveSession = new StudySession(
                classDefinition,
                contentTitle,
                contentDescription,
                token
            );
            return StudyStartResult.Success(ActiveSession);
        }

        public bool EndActiveSession(StudySessionEndReason reason)
        {
            if (ActiveSession == null)
            {
                return false;
            }

            StudySession session = ActiveSession;
            ActiveSession = null;

            if (reason == StudySessionEndReason.Completed)
            {
                session.Complete();
            }
            else
            {
                session.Cancel();
            }

            return true;
        }
    }
}
