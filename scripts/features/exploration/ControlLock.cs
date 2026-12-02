using System;
using System.Collections.Generic;

namespace RPG2D.Features.Exploration
{
    /// <summary>
    /// Tracks independent owners that temporarily prevent the Player from moving.
    /// </summary>
    public sealed class ControlLock
    {
        private readonly Dictionary<long, string> _activeLocks = new();
        private long _nextTokenId;

        public bool IsLocked => _activeLocks.Count > 0;

        /// <summary>
        /// Acquires an independent lock. The returned handle releases only this acquisition.
        /// </summary>
        public IDisposable Acquire(string ownerTag)
        {
            if (string.IsNullOrWhiteSpace(ownerTag))
            {
                throw new ArgumentException("A lock owner tag is required.", nameof(ownerTag));
            }

            long tokenId = checked(_nextTokenId + 1);
            _nextTokenId = tokenId;
            _activeLocks.Add(tokenId, ownerTag);

            return new LockToken(this, tokenId);
        }

        /// <summary>
        /// Returns a snapshot of the owner tags for all outstanding acquisitions.
        /// Duplicate tags represent separate active tokens.
        /// </summary>
        public IReadOnlyList<string> GetOutstandingOwnerTags()
        {
            return new List<string>(_activeLocks.Values).AsReadOnly();
        }

        private void Release(long tokenId)
        {
            _activeLocks.Remove(tokenId);
        }

        private sealed class LockToken : IDisposable
        {
            private ControlLock? _controlLock;
            private readonly long _tokenId;

            public LockToken(ControlLock controlLock, long tokenId)
            {
                _controlLock = controlLock;
                _tokenId = tokenId;
            }

            public void Dispose()
            {
                ControlLock? controlLock = _controlLock;
                if (controlLock == null)
                {
                    return;
                }

                _controlLock = null;
                controlLock.Release(_tokenId);
            }
        }
    }

    /// <summary>
    /// Centralized diagnostic labels for Player control-lock owners.
    /// </summary>
    public static class LockOwners
    {
        public const string Dialogue = "Dialogue";
        public const string Shop = "Shop";
        public const string Study = "Study";
    }
}
