using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace RPG2D.Features.Exploration
{
    /// <summary>
    /// Tracks independent owners that temporarily prevent the Player from moving.
    /// </summary>
    public sealed class ControlLock
    {
        private readonly Dictionary<long, ControlLockEntry> _activeLocks = new();
        private long _nextTokenId;

        /// <summary>
        /// Gets whether at least one owner currently holds a lock.
        /// </summary>
        public bool IsLocked => _activeLocks.Count > 0;

        /// <summary>
        /// Acquires an independently disposable lock for the specified owner.
        /// </summary>
        /// <param name="ownerTag">A diagnostic label, preferably from <see cref="LockOwners"/>.</param>
        /// <param name="reason">A short explanation of why movement is locked.</param>
        /// <returns>A unique handle that releases only this acquisition.</returns>
        public IDisposable Acquire(string ownerTag, string reason)
        {
            if (string.IsNullOrWhiteSpace(ownerTag))
            {
                throw new ArgumentException("A lock owner tag is required.", nameof(ownerTag));
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A lock reason is required.", nameof(reason));
            }

            long tokenId = checked(++_nextTokenId);
            _activeLocks.Add(tokenId, new ControlLockEntry(tokenId, ownerTag, reason));

            return new ControlLockToken(this, tokenId);
        }

        /// <summary>
        /// Returns a stable snapshot of outstanding locks for diagnostics.
        /// </summary>
        public IReadOnlyList<ControlLockEntry> GetActiveLocks()
        {
            return Array.AsReadOnly(_activeLocks.Values.ToArray());
        }

        private void Release(long tokenId)
        {
            _activeLocks.Remove(tokenId);
        }

        private sealed class ControlLockToken : IDisposable
        {
            private ControlLock? _owner;
            private readonly long _tokenId;

            public ControlLockToken(ControlLock owner, long tokenId)
            {
                _owner = owner;
                _tokenId = tokenId;
            }

            public void Dispose()
            {
                ControlLock? owner = Interlocked.Exchange(ref _owner, null);
                owner?.Release(_tokenId);
            }
        }
    }

    /// <summary>
    /// Diagnostic information about one outstanding control lock.
    /// </summary>
    public sealed record ControlLockEntry(long TokenId, string OwnerTag, string Reason);

    /// <summary>
    /// Shared diagnostic labels for gameplay systems that own Player control locks.
    /// </summary>
    public static class LockOwners
    {
        public const string Dialogue = "Dialogue";
        public const string Shop = "Shop";
        public const string Study = "Study";
    }
}
