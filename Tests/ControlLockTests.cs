using System;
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

            dialogueToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Shop }, controlLock.GetOutstandingOwnerTags());

            shopToken.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Dispose_WhenCalledMoreThanOnce_DoesNotReleaseAnotherOwnersLock()
        {
            ControlLock controlLock = new();
            IDisposable firstToken = controlLock.Acquire(LockOwners.Dialogue);
            IDisposable secondToken = controlLock.Acquire(LockOwners.Shop);

            firstToken.Dispose();
            firstToken.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Equal(new[] { LockOwners.Shop }, controlLock.GetOutstandingOwnerTags());

            secondToken.Dispose();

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

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void Acquire_WhenOwnerTagIsBlank_ThrowsArgumentException(string ownerTag)
        {
            ControlLock controlLock = new();

            Assert.Throws<ArgumentException>(() => controlLock.Acquire(ownerTag));
            Assert.False(controlLock.IsLocked);
        }
    }
}
