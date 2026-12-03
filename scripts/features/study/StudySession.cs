using System;
using RPG2D.Features.Exploration;

namespace RPG2D.Features.Study
{
    public enum StudySessionEndReason
    {
        Completed,
        Cancelled
    }

    /// <summary>
    /// One active study activity. It owns and releases only its own Player control token.
    /// </summary>
    public sealed class StudySession : IDisposable
    {
        private IDisposable? _controlLockToken;

        internal StudySession(
            StudyClassDefinition classDefinition,
            string contentTitle,
            string contentDescription,
            IDisposable controlLockToken
        )
        {
            ClassId = classDefinition.Id;
            ContentId = classDefinition.ContentId;
            ContentTitle = contentTitle;
            ContentDescription = contentDescription;
            _controlLockToken = controlLockToken;
        }

        public string ClassId { get; }
        public string ContentId { get; }
        public string ContentTitle { get; }
        public string ContentDescription { get; }
        public bool IsActive => _controlLockToken != null;
        public StudySessionEndReason? EndReason { get; private set; }

        public void Complete()
        {
            End(StudySessionEndReason.Completed);
        }

        public void Cancel()
        {
            End(StudySessionEndReason.Cancelled);
        }

        public void Dispose()
        {
            Cancel();
        }

        private void End(StudySessionEndReason reason)
        {
            if (_controlLockToken == null)
            {
                return;
            }

            IDisposable token = _controlLockToken;
            _controlLockToken = null;
            EndReason = reason;
            token.Dispose();
        }
    }

    public enum StudyStartReason
    {
        Started,
        NoAssignedSeat,
        WrongSeat,
        ClassNotStarted,
        ClassEnded,
        AlreadyRunning
    }

    public sealed class StudyStartResult
    {
        private StudyStartResult(StudyStartReason reason, StudySession? session)
        {
            Reason = reason;
            Session = session;
        }

        public StudyStartReason Reason { get; }
        public StudySession? Session { get; }
        public bool Started => Reason == StudyStartReason.Started;

        public static StudyStartResult Success(StudySession session)
        {
            return new StudyStartResult(
                StudyStartReason.Started,
                session ?? throw new ArgumentNullException(nameof(session))
            );
        }

        public static StudyStartResult Rejected(StudyStartReason reason)
        {
            if (reason == StudyStartReason.Started)
            {
                throw new ArgumentException("A rejected result cannot use Started.", nameof(reason));
            }

            return new StudyStartResult(reason, null);
        }
    }
}
