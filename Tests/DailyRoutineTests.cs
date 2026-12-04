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
            CreateRoutine(int day = 1, int minute = 8 * 60, int currency = 0)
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

        [Fact]
        public void TryWork_WhenConfirmed_AdvancesTimeConsumesEnergyAndGrantsRewardsExactlyOnce()
        {
            var context = CreateRoutine();
            ActivityResult result = context.Routine.TryWork();

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(1, context.Clock.DayIndex);
            Assert.Equal(16 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(70, context.Character.Energy);
            Assert.Equal(120, context.Player.Currency);
            Assert.Equal(5, context.Character.WorkSkill);

            ActivityResult repeated = context.Routine.TryWork();
            Assert.Equal(ActivityOutcome.Unavailable, repeated.Outcome);
            Assert.Equal(16 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(120, context.Player.Currency);
            Assert.Equal(5, context.Character.WorkSkill);
        }

        [Fact]
        public void TryWork_WhenCancelled_DoesNotMutateAnyState()
        {
            var context = CreateRoutine();
            ActivityResult result = context.Routine.TryWork(confirmed: false);

            Assert.Equal(ActivityOutcome.Cancelled, result.Outcome);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.Equal(0, context.Player.Currency);
            Assert.Equal(0, context.Character.WorkSkill);
        }

        [Fact]
        public void TryWork_WhenEnergyIsInsufficient_DoesNotPartiallyApplyRewards()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeEnergy(-71));

            ActivityResult result = context.Routine.TryWork();

            Assert.Equal(ActivityOutcome.InsufficientResources, result.Outcome);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(29, context.Character.Energy);
            Assert.Equal(0, context.Player.Currency);
            Assert.Equal(0, context.Character.WorkSkill);
        }

        [Fact]
        public void TryWork_WhenCurrencyWouldOverflow_DoesNotMutateState()
        {
            var context = CreateRoutine(currency: int.MaxValue);

            ActivityResult result = context.Routine.TryWork();

            Assert.Equal(ActivityOutcome.InvalidState, result.Outcome);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.Equal(int.MaxValue, context.Player.Currency);
            Assert.Equal(0, context.Character.WorkSkill);
        }

        [Fact]
        public void TryPrepare_WhenConfirmed_ConsumesTimeAndEnergyAndUnlocksPreparation()
        {
            var context = CreateRoutine();

            ActivityResult result = context.Routine.TryPrepare();

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(8 * 60 + DailyRoutine.PreparationDurationMinutes, context.Clock.MinuteOfDay);
            Assert.Equal(95, context.Character.Energy);
            Assert.True(context.Routine.IsPreparedForDate);

            ActivityResult repeated = context.Routine.TryPrepare();
            Assert.Equal(ActivityOutcome.Unavailable, repeated.Outcome);
            Assert.Equal(8 * 60 + DailyRoutine.PreparationDurationMinutes, context.Clock.MinuteOfDay);
        }

        [Fact]
        public void TryPrepare_WhenCancelled_DoesNotChangeTimeEnergyOrPreparation()
        {
            var context = CreateRoutine();

            ActivityResult result = context.Routine.TryPrepare(confirmed: false);

            Assert.Equal(ActivityOutcome.Cancelled, result.Outcome);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.False(context.Routine.IsPreparedForDate);
        }

        [Fact]
        public void TryPrepare_WhenEnergyIsInsufficient_DoesNotMutateState()
        {
            var context = CreateRoutine();
            Assert.True(context.Character.TryChangeEnergy(-96));

            ActivityResult result = context.Routine.TryPrepare();

            Assert.Equal(ActivityOutcome.InsufficientResources, result.Outcome);
            Assert.Equal(4, context.Character.Energy);
            Assert.Equal(8 * 60, context.Clock.MinuteOfDay);
            Assert.False(context.Routine.IsPreparedForDate);
        }

        [Fact]
        public void TryRest_WhenConfirmed_AdvancesToNextDayAtSevenAndRecoversCondition()
        {
            var context = CreateRoutine(day: 3, minute: 22 * 60);
            Assert.True(context.Character.TryChangeEnergy(-60));
            Assert.True(context.Character.TryChangeFatigue(65));
            Assert.True(context.Routine.TryPrepare().Succeeded);

            ActivityResult result = context.Routine.TryRest();

            Assert.Equal(ActivityOutcome.Success, result.Outcome);
            Assert.Equal(4, context.Clock.DayIndex);
            Assert.Equal(DailyRoutine.RestWakeMinute, context.Clock.MinuteOfDay);
            Assert.Equal(100, context.Character.Energy);
            Assert.Equal(25, context.Character.Fatigue);
            Assert.False(context.Routine.IsPreparedForDate);
        }

        [Fact]
        public void TryRest_WhenCancelled_DoesNotChangeClockOrCondition()
        {
            var context = CreateRoutine(day: 2, minute: 600);
            Assert.True(context.Character.TryChangeEnergy(-20));
            Assert.True(context.Character.TryChangeFatigue(30));

            ActivityResult result = context.Routine.TryRest(confirmed: false);

            Assert.Equal(ActivityOutcome.Cancelled, result.Outcome);
            Assert.Equal(2, context.Clock.DayIndex);
            Assert.Equal(600, context.Clock.MinuteOfDay);
            Assert.Equal(80, context.Character.Energy);
            Assert.Equal(30, context.Character.Fatigue);
        }

        [Fact]
        public void TryRest_WhenDayIndexWouldOverflow_RejectsWithoutMutatingCharacter()
        {
            var context = CreateRoutine(day: int.MaxValue, minute: 600);
            Assert.True(context.Character.TryChangeEnergy(-20));
            Assert.True(context.Character.TryChangeFatigue(30));

            Assert.Throws<System.OverflowException>(() => context.Routine.TryRest());

            Assert.Equal(int.MaxValue, context.Clock.DayIndex);
            Assert.Equal(600, context.Clock.MinuteOfDay);
            Assert.Equal(80, context.Character.Energy);
            Assert.Equal(30, context.Character.Fatigue);
        }
    }
}
