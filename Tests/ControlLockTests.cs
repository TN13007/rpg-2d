using System;
using System.Collections.Generic;
using RPG2D.Features.Exploration;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class ControlLockTests
    {
        [Fact]
        public void IsLocked_WhenNoOwnerHasAcquiredALock_ReturnsFalse()
        {
            ControlLock controlLock = new();

            Assert.False(controlLock.IsLocked);
            Assert.Empty(controlLock.GetOutstandingOwnerTags());
        }

        [Fact]
        public void Acquire_WhenTwoOwnersHoldLocks_RemainsLockedUntilBothRelease()
        {
            ControlLock controlLock = new();
            IDisposable dialogueToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable shopToken = controlLock.Acquire(LockOwners.Shop);

            shopToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Dialogue }, controlLock.GetOutstandingOwnerTags());

            dialogueToken.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Dispose_WhenCalledMoreThanOnce_DoesNotReleaseAnotherOwnersLock()
        {
            ControlLock controlLock = new();
            IDisposable firstToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable secondToken = controlLock.Acquire(LockOwners.Shop);

            secondToken.Dispose();
            secondToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Dialogue }, controlLock.GetOutstandingOwnerTags());

            firstToken.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Dispose_WhenTokensAreReleasedInReverseOrder_ReleasesOnlyTheirOwnLocks()
        {
            ControlLock controlLock = new();
            IDisposable dialogueToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable shopToken = controlLock.Acquire(LockOwners.Shop);

            dialogueToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Shop }, controlLock.GetOutstandingOwnerTags());

            shopToken.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void GetOutstandingOwnerTags_WhenOneOwnerAcquiresMultipleTokens_ReturnsEachAcquisition()
        {
            ControlLock controlLock = new();
            IDisposable firstToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable secondToken = controlLock.Acquire(LockOwners.Dialogue);

            Assert.Equal(
                new[] { LockOwners.Dialogue, LockOwners.Dialogue },
                controlLock.GetOutstandingOwnerTags()
            );

            firstToken.Dispose();
            secondToken.Dispose();
        }

        [Fact]
        public void Acquire_WhenSameOwnerAcquiresTwoLocks_DisposingOneKeepsTheOtherActive()
        {
            ControlLock controlLock = new();
            IDisposable firstToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable secondToken = controlLock.Acquire(LockOwners.Dialogue);

            firstToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Dialogue }, controlLock.GetOutstandingOwnerTags());

            secondToken.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Acquire_WhenOwnerTagIsNull_ThrowsArgumentExceptionWithoutChangingState()
        {
            ControlLock controlLock = new();
            IDisposable existingToken = controlLock.Acquire(LockOwners.Dialogue);

            Assert.Throws<ArgumentException>(() => controlLock.Acquire(null!));

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Dialogue }, controlLock.GetOutstandingOwnerTags());

            existingToken.Dispose();
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("\t")]
        [InlineData("\r\n")]
        public void Acquire_WhenOwnerTagIsBlank_ThrowsArgumentExceptionWithoutChangingState(
            string ownerTag
        )
        {
            ControlLock controlLock = new();

            Assert.Throws<ArgumentException>(() => controlLock.Acquire(ownerTag));

            Assert.False(controlLock.IsLocked);
            Assert.Empty(controlLock.GetOutstandingOwnerTags());
        }

        [Fact]
        public void GetOutstandingOwnerTags_WhenStateChanges_ReturnsDetachedReadOnlySnapshot()
        {
            ControlLock controlLock = new();
            IDisposable token = controlLock.Acquire(LockOwners.Dialogue);
            IReadOnlyList<string> snapshot = controlLock.GetOutstandingOwnerTags();

            token.Dispose();
            controlLock.Acquire(LockOwners.Shop).Dispose();

            Assert.Equal(new[] { LockOwners.Dialogue }, snapshot);
            Assert.Empty(controlLock.GetOutstandingOwnerTags());
            Assert.Throws<NotSupportedException>(
                () => ((IList<string>)snapshot).Add(LockOwners.Study)
            );
        }
    }
}
