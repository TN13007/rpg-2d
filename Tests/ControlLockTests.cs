using System;
using System.Linq;
using RPG2D.Features.Exploration;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class ControlLockTests
    {
        [Fact]
        public void Acquire_WhenTwoOwnersHoldLocks_RemainsLockedUntilBothRelease()
        {
            ControlLock controlLock = new();

            IDisposable dialogueLock = controlLock.Acquire(LockOwners.Dialogue, "Dialogue is open");
            IDisposable shopLock = controlLock.Acquire(LockOwners.Shop, "Shop is open");

            Assert.True(controlLock.IsLocked);

            dialogueLock.Dispose();

            Assert.True(controlLock.IsLocked);

            shopLock.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Dispose_WhenCalledRepeatedly_DoesNotReleaseAnotherOwnersLock()
        {
            ControlLock controlLock = new();

            IDisposable dialogueLock = controlLock.Acquire(LockOwners.Dialogue, "Dialogue is open");
            IDisposable shopLock = controlLock.Acquire(LockOwners.Shop, "Shop is open");

            dialogueLock.Dispose();
            dialogueLock.Dispose();

            Assert.True(controlLock.IsLocked);
            Assert.Collection(
                controlLock.GetActiveLocks(),
                entry =>
                {
                    Assert.Equal(LockOwners.Shop, entry.OwnerTag);
                    Assert.Equal("Shop is open", entry.Reason);
                }
            );

            shopLock.Dispose();

            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void GetActiveLocks_ReturnsIndependentSnapshotWithOwnerAndReason()
        {
            ControlLock controlLock = new();

            controlLock.Acquire(LockOwners.Study, "Study session is running");

            var snapshot = controlLock.GetActiveLocks();

            Assert.Single(snapshot);
            Assert.Equal(LockOwners.Study, snapshot[0].OwnerTag);
            Assert.Equal("Study session is running", snapshot[0].Reason);
            Assert.True(snapshot[0].TokenId > 0);
        }

        [Theory]
        [InlineData("", "reason")]
        [InlineData("   ", "reason")]
        [InlineData("owner", "")]
        [InlineData("owner", "   ")]
        public void Acquire_WhenOwnerOrReasonIsMissing_ThrowsArgumentException(
            string ownerTag,
            string reason)
        {
            ControlLock controlLock = new();

            Assert.Throws<ArgumentException>(() => controlLock.Acquire(ownerTag, reason));
            Assert.False(controlLock.IsLocked);
        }

        [Fact]
        public void Acquire_CreatesUniqueHandlesForTheSameOwnerTag()
        {
            ControlLock controlLock = new();

            IDisposable firstLock = controlLock.Acquire(LockOwners.Dialogue, "First dialogue");
            IDisposable secondLock = controlLock.Acquire(LockOwners.Dialogue, "Second dialogue");

            Assert.Equal(
                2,
                controlLock.GetActiveLocks()
                    .Select(entry => entry.TokenId)
                    .Distinct()
                    .Count()
            );

            firstLock.Dispose();

            Assert.True(controlLock.IsLocked);

            secondLock.Dispose();

            Assert.False(controlLock.IsLocked);
        }
    }
}
