using System;
using RPG2D.Core;
using RPG2D.Features.Character;
using PlayerDataState = RPG2D.Features.PlayerData.PlayerData;

namespace RPG2D.Features.Activity
{
    public enum ActivityOutcome
    {
        Success,
        Cancelled,
        Unavailable,
        InsufficientResources,
        InvalidState
    }

    public sealed class ActivityResult
    {
        internal ActivityResult(ActivityOutcome outcome, string message)
        {
            Outcome = outcome;
            Message = message;
        }

        public ActivityOutcome Outcome { get; }
        public string Message { get; }
        public bool Succeeded => Outcome == ActivityOutcome.Success;
    }

    /// <summary>
    /// Concrete actions for the current playable slice. No generic activity framework.
    /// </summary>
    public sealed class DailyRoutine
    {
        public static readonly ActivityDefinition WorkActivity =
            new("work", "Work", 60, 1.3);
        public static readonly ActivityDefinition BathActivity =
            new("bathe", "Bathe", 15, 1.5);

        public const int WorkStartMinute = 7 * 60;
        public const int WorkStartGraceMinutes = 10;
        public const int WorkCurrencyReward = 100;
        public const int WorkSkillReward = 5;
        public const int RestEnergyRecovery = 25;

        private readonly WorldClock _worldClock;
        private readonly PlayerDataState _playerData;
        private readonly CharacterRuntimeState _playerState;
        private readonly ActivityFatigueCalculator _fatigueCalculator = new();
        private int _lastWorkDay;

        public DailyRoutine(
            WorldClock worldClock,
            PlayerDataState playerData,
            CharacterRuntimeState playerState
        )
        {
            _worldClock = worldClock ?? throw new ArgumentNullException(nameof(worldClock));
            _playerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            _playerState = playerState ?? throw new ArgumentNullException(nameof(playerState));
        }

        public ActivityResult TryWork(bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Ca làm đã được hủy.");
            }

            if (_lastWorkDay == _worldClock.DayIndex)
            {
                return Result(ActivityOutcome.Unavailable, "Bạn đã hoàn thành ca làm hôm nay.");
            }

            int earliestStart = WorkStartMinute - WorkStartGraceMinutes;
            int latestStart = WorkStartMinute + WorkStartGraceMinutes;
            if (_worldClock.MinuteOfDay < earliestStart || _worldClock.MinuteOfDay > latestStart)
            {
                return Result(ActivityOutcome.Unavailable, "Ca làm bắt đầu lúc 07:00, có dung sai 10 phút.");
            }

            if (_playerData.Currency > int.MaxValue - WorkCurrencyReward)
            {
                return Result(ActivityOutcome.InvalidState, "Không thể cộng thêm tiền thưởng.");
            }

            if (_playerState.WorkSkill > CharacterRuntimeState.MaximumCondition - WorkSkillReward)
            {
                return Result(ActivityOutcome.InvalidState, "Work Skill đã đạt giới hạn.");
            }

            double fatigue = _fatigueCalculator.Calculate(
                WorkActivity,
                WorkActivity.DurationMinutes);

            int workDay = _worldClock.DayIndex;
            _worldClock.Advance(WorkActivity.DurationMinutes);
            _playerState.AddFatigue(fatigue);
            _playerData.TryAddCurrency(WorkCurrencyReward);
            _playerState.TryChangeWorkSkill(WorkSkillReward);
            _lastWorkDay = workDay;

            return Result(
                ActivityOutcome.Success,
                $"Hoàn thành ca làm: +{WorkCurrencyReward} Currency, +{WorkSkillReward} Work Skill."
            );
        }

        public ActivityResult TryBathe(bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Đã hủy việc tắm rửa.");
            }

            if (_playerState.Cleanliness == CharacterRuntimeState.MaximumCondition)
            {
                return Result(ActivityOutcome.Unavailable, "Bạn đã sạch sẽ.");
            }

            double fatigue = _fatigueCalculator.Calculate(
                BathActivity,
                BathActivity.DurationMinutes);

            _worldClock.Advance(BathActivity.DurationMinutes);
            _playerState.AddFatigue(fatigue);
            _playerState.TryChangeCleanliness(
                CharacterRuntimeState.MaximumCondition - _playerState.Cleanliness);

            return Result(ActivityOutcome.Success, "Đã tắm rửa. Độ sạch sẽ được phục hồi.");
        }

        public ActivityResult TryWait(int durationMinutes, bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Đã hủy chờ đợi.");
            }

            if (durationMinutes <= 0)
            {
                return Result(ActivityOutcome.InvalidState, "Thời lượng chờ phải lớn hơn 0.");
            }

            _worldClock.Advance(durationMinutes);
            return Result(ActivityOutcome.Success, $"Đã chờ {durationMinutes} phút.");
        }

        public ActivityResult TryRest(int durationMinutes = 480, bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Đã hủy nghỉ ngơi.");
            }

            if (durationMinutes <= 0)
            {
                return Result(ActivityOutcome.InvalidState, "Thời lượng nghỉ phải lớn hơn 0.");
            }

            _worldClock.Advance(durationMinutes);

            int energyRecovery = Math.Min(
                RestEnergyRecovery,
                CharacterRuntimeState.MaximumCondition - _playerState.Energy);
            _playerState.TryChangeEnergy(energyRecovery);

            return Result(
                ActivityOutcome.Success,
                $"Đã nghỉ {durationMinutes} phút. Energy +{energyRecovery}."
            );
        }

        private static ActivityResult Result(ActivityOutcome outcome, string message)
        {
            return new ActivityResult(outcome, message);
        }
    }
}
