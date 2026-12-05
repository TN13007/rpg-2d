using System;

namespace RPG2D.Features.Activity
{
    /// <summary>
    /// Minimal data needed to estimate fatigue for one concrete activity.
    /// </summary>
    public sealed class ActivityDefinition
    {
        public ActivityDefinition(string id, string label, int durationMinutes, double activityMet)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Activity ID is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("Activity label is required.", nameof(label));
            }

            if (durationMinutes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(durationMinutes));
            }

            if (double.IsNaN(activityMet) ||
                double.IsInfinity(activityMet) ||
                activityMet < 0 ||
                activityMet > 20)
            {
                throw new ArgumentOutOfRangeException(nameof(activityMet));
            }

            Id = id;
            Label = label;
            DurationMinutes = durationMinutes;
            ActivityMet = activityMet;
        }

        public string Id { get; }
        public string Label { get; }
        public int DurationMinutes { get; }
        public double ActivityMet { get; }
    }

    /// <summary>
    /// Converts activity intensity and actual duration into fatigue.
    /// </summary>
    public sealed class ActivityFatigueCalculator
    {
        private const double RestingMet = 1.0;
        private const double MinutesPerFatigueUnit = 15.0;

        public double Calculate(double activityMet, int actualDurationMinutes)
        {
            if (double.IsNaN(activityMet) ||
                double.IsInfinity(activityMet) ||
                activityMet < 0 ||
                activityMet > 20)
            {
                throw new ArgumentOutOfRangeException(nameof(activityMet));
            }

            if (actualDurationMinutes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(actualDurationMinutes));
            }

            return Math.Max(0, activityMet - RestingMet) *
                   actualDurationMinutes /
                   MinutesPerFatigueUnit;
        }

        public double Calculate(ActivityDefinition activity, int actualDurationMinutes)
        {
            ArgumentNullException.ThrowIfNull(activity);
            return Calculate(activity.ActivityMet, actualDurationMinutes);
        }
    }
}
