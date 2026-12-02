using System;

namespace RPG2D.Core
{
    /// <summary>
    /// Stores deterministic game time as a one-based day index and minute within that day.
    /// Time changes only when Advance is called.
    /// </summary>
    public sealed class WorldClock
    {
        public const int MinutesPerDay = 24 * 60;

        public WorldClock(int dayIndex = 1, int minuteOfDay = 0)
        {
            if (dayIndex < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dayIndex),
                    "Day index must start at 1 or later."
                );
            }

            if (minuteOfDay < 0 || minuteOfDay >= MinutesPerDay)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minuteOfDay),
                    $"Minute of day must be between 0 and {MinutesPerDay - 1}."
                );
            }

            DayIndex = dayIndex;
            MinuteOfDay = minuteOfDay;
        }

        public int DayIndex { get; private set; }
        public int MinuteOfDay { get; private set; }

        /// <summary>
        /// Advances game time by an explicit, non-negative number of minutes.
        /// Zero is a no-op. Negative values and day-index overflow are rejected.
        /// </summary>
        public void Advance(int minutes)
        {
            if (minutes < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(minutes),
                    "World time cannot advance by a negative number of minutes."
                );
            }

            if (minutes == 0)
            {
                return;
            }

            long advancedMinuteOfDay = MinuteOfDay + (long)minutes;
            long elapsedDays = advancedMinuteOfDay / MinutesPerDay;
            int nextDayIndex = checked(DayIndex + checked((int)elapsedDays));
            int nextMinuteOfDay = (int)(advancedMinuteOfDay % MinutesPerDay);

            DayIndex = nextDayIndex;
            MinuteOfDay = nextMinuteOfDay;
        }
    }
}
