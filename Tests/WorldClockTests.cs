using System;
using RPG2D.Core;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class WorldClockTests
    {
        [Fact]
        public void Constructor_WhenCalledWithoutArguments_StartsAtDayOneMidnight()
        {
            WorldClock clock = new();

            Assert.Equal(1, clock.DayIndex);
            Assert.Equal(0, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenMinutesArePositive_IncreasesMinuteOfDay()
        {
            WorldClock clock = new(dayIndex: 2, minuteOfDay: 480);

            clock.Advance(35);

            Assert.Equal(2, clock.DayIndex);
            Assert.Equal(515, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenMinutesReachMidnight_IncrementsDayAndResetsMinuteOfDay()
        {
            WorldClock clock = new(dayIndex: 4, minuteOfDay: 1430);

            clock.Advance(10);

            Assert.Equal(5, clock.DayIndex);
            Assert.Equal(0, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenMinutesSpanMultipleDays_RetainsTheRemainder()
        {
            WorldClock clock = new(dayIndex: 1, minuteOfDay: 30);

            clock.Advance((2 * WorldClock.MinutesPerDay) + 90);

            Assert.Equal(3, clock.DayIndex);
            Assert.Equal(120, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenMinutesAreZero_DoesNotChangeTime()
        {
            WorldClock clock = new(dayIndex: 3, minuteOfDay: 725);

            clock.Advance(0);

            Assert.Equal(3, clock.DayIndex);
            Assert.Equal(725, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenMinutesAreNegative_ThrowsAndPreservesTime()
        {
            WorldClock clock = new(dayIndex: 2, minuteOfDay: 90);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));

            Assert.Equal(2, clock.DayIndex);
            Assert.Equal(90, clock.MinuteOfDay);
        }

        [Fact]
        public void Advance_WhenDayIndexWouldOverflow_ThrowsAndPreservesTime()
        {
            WorldClock clock = new(dayIndex: int.MaxValue, minuteOfDay: 0);

            Assert.Throws<OverflowException>(() => clock.Advance(WorldClock.MinutesPerDay));

            Assert.Equal(int.MaxValue, clock.DayIndex);
            Assert.Equal(0, clock.MinuteOfDay);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_WhenDayIndexIsLessThanOne_ThrowsArgumentOutOfRangeException(
            int dayIndex
        )
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldClock(dayIndex));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1440)]
        public void Constructor_WhenMinuteOfDayIsOutsideTheDay_ThrowsArgumentOutOfRangeException(
            int minuteOfDay
        )
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new WorldClock(minuteOfDay: minuteOfDay)
            );
        }
    }
}
