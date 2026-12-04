using RPG2D.Core;
using RPG2D.Features.Activity;
using RPG2D.Features.Character;
using RPG2D.Features.PlayerData;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class DailyRoutineTests
    {
        private static (DailyRoutine Routine, WorldClock Clock, PlayerData Player, CharacterRuntimeState Character)
            CreateRoutine(int day = 1, int minute = 7 * 60, int currency = 0)
        {
            CharacterDatabase database = CharacterDatabase.FromJson("""
                {
                  "schemaVersion": 1,
                  "tagIds": [],
                  "characters": [{
                    "id": "player_test",
                    "displayName": "Player",
                    "age": 20,
                    "role": "Player",
                    "personalityTags": [],
                    "preferenceTags": [],
                    "boundaryTags": []
                  }]
                }
                """);
            CharacterRuntimeState character = new CharacterData(database).PlayerState;
            WorldClock clock = new(day, minute);
            PlayerData player = new(currency);
            return (new DailyRoutine(clock, player, character), clock, player, character);
        }

        [Theory]
        [InlineData(2.8, 5, 0.6)]
        [InlineData(2.8, 30, 3.6)]
        [InlineData(1.3, 60, 1.2)]
        [InlineData(1.0, 30, 0)]
        [InlineData(0.5, 30, 0)]
        [InlineData(5.0, 30, 8)]
        public void FatigueCalculator_UsesMetAndActualDuration(
            double met,
            int minutes,
            double expected)
        {
            Assert.Equal(expected, new ActivityFatigueCalculator().Calculate(met, minutes), 6);
        }

        [Fact]
        public void FatigueCalculator_RejectsInvalidInputs()
        {
            ActivityFatigueCalculator calculator = new();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => calculator.Calculate(-1, 10));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => calculator.Calculate(double.NaN, 10));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => calculator.Calculate(2, -1));
        }

        [Fact]
        public void TryWork_AdvancesOneHourAddsFatigueAndGrantsRewardOnce()
        {
            var context = CreateRoutine();
            ActivityResult result = context.Routine.TryWork();

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.Equal(1.2, context.Character.Fatigue, 6);
            Assert.Equal(100, context.Player.Currency);
            Assert.Equal(5, context.Character.WorkSkill);

            Assert.Equal(ActivityOutcome.Unavailable, context.Routine.TryWork().Outcome);
            Assert.Equal(100, context.Player.Currency);
            Assert.Equal(1.2, context.Character.Fatigue, 6);
        }

        [Fact]
        public void TryWork_OutsideGraceWindowIsUnavailable()
        {
            var context = CreateRoutine(minute: 7 * 60 + 11);

            Assert.Equal(ActivityOutcome.Unavailable, context.Routine.TryWork().Outcome);
            Assert.Equal(7 * 60 + 11, context.Clock.MinuteOfDay);
            Assert.Equal(0, context.Player.Currency);
        }

        [Fact]
        public void TryWork_WhenCancelledDoesNotChangeState()
        {
            var context = CreateRoutine();
            Assert.Equal(ActivityOutcome.Cancelled, context.Routine.TryWork(false).Outcome);
            Assert.Equal(7 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(0.0, context.Character.Fatigue);
            Assert.Equal(0, context.Player.Currency);
        }

        [Fact]
        public void TryBathe_ChangesCleanlinessAndAdvancesTime()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeCleanliness(-50));
            ActivityResult result = context.Routine.TryBathe();

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(7 * 60 + 15, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Cleanliness);
            Assert.Equal(0.5, context.Character.Fatigue, 6);
        }

        [Fact]
        public void TryBathe_CanBeRepeatedOnlyWhenThereIsSomethingToChange()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeCleanliness(-50));
            Assert.True(context.Routine.TryBathe().Succeeded);
            Assert.Equal(ActivityOutcome.Unavailable, context.Routine.TryBathe().Outcome);
            Assert.Equal(7 * 60 + 15, context.Clock.MinuteOfDay);
        }

        [Fact]
        public void TryWait_AdvancesByChosenDurationWithoutChangingCondition()
        {
            var context = CreateRoutine();
            ActivityResult result = context.Routine.TryWait(37);

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(7 * 60 + 37, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.Equal(0.0, context.Character.Fatigue);
        }

        [Fact]
        public void TryRest_AdvancesByChosenDurationAndRestoresFixedEnergy()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeEnergy(-40));

            ActivityResult result = context.Routine.TryRest(120);

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(9 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(85, context.Character.Energy);
        }

        [Fact]
        public void TryRest_DoesNotExceedMaximumEnergy()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeEnergy(-10));

            Assert.True(context.Routine.TryRest(60).Succeeded);
            Assert.Equal(100, context.Character.Energy);
        }

        [Fact]
        public void WaitAndRest_RejectInvalidDurationWithoutMutation()
        {
            var context = CreateRoutine();

            Assert.Equal(ActivityOutcome.InvalidState, context.Routine.TryWait(0).Outcome);
            Assert.Equal(ActivityOutcome.InvalidState, context.Routine.TryRest(-1).Outcome);
            Assert.Equal(7 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
        }
    }
}
