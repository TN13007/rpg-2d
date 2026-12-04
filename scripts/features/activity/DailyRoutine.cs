using System;
using RPG2D.Core;
using RPG2D.Features.Character;
using RPG2D.Features.PlayerData;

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
    /// Implements the three concrete daily activities required by the first date journey.
    /// This is deliberately not a generic activity registry or effect executor.
    /// </summary>
    public sealed class DailyRoutine
    {
        public const int WorkDurationMinutes = 8 * 60;
        public const int WorkEnergyCost = 30;
        public const int WorkCurrencyReward = 120;
        public const int WorkSkillReward = 5;
        public const int PreparationDurationMinutes = 30;
        public const int PreparationEnergyCost = 5;
        public const int RestWakeMinute = 7 * 60;
        public const int RestFatigueRecovery = 40;

        private readonly WorldClock _worldClock;
        private readonly PlayerData _playerData;
        private readonly CharacterRuntimeState _playerState;
        private int _lastWorkDay;
        private int _preparedDay;

        public DailyRoutine(
            WorldClock worldClock,
            PlayerData playerData,
            CharacterRuntimeState playerState
        )
        {
            _worldClock = worldClock ?? throw new ArgumentNullException(nameof(worldClock));
            _playerData = playerData ?? throw new ArgumentNullException(nameof(playerData));
            _playerState = playerState ?? throw new ArgumentNullException(nameof(playerState));
        }

        public bool IsPreparedForDate => _preparedDay == _worldClock.DayIndex;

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

            if (_playerState.Energy < WorkEnergyCost)
            {
                return Result(ActivityOutcome.InsufficientResources, "Không đủ Energy để bắt đầu ca làm.");
            }

            if (_playerData.Currency > int.MaxValue - WorkCurrencyReward ||
                _playerState.WorkSkill > CharacterRuntimeState.MaximumCondition - WorkSkillReward)
            {
                return Result(ActivityOutcome.InvalidState, "Phần thưởng vượt giới hạn trạng thái hiện tại.");
            }

            _worldClock.Advance(WorkDurationMinutes);
            _playerState.TryChangeEnergy(-WorkEnergyCost);
            _playerData.TryAddCurrency(WorkCurrencyReward);
            _playerState.TryChangeWorkSkill(WorkSkillReward);
            _lastWorkDay = _worldClock.DayIndex;

            return Result(ActivityOutcome.Success, "Hoàn thành ca làm: nhận 120 tiền và tăng Work Skill 5 điểm.");
        }

        public ActivityResult TryPrepare(bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Chuẩn bị đã được hủy.");
            }

            if (IsPreparedForDate)
            {
                return Result(ActivityOutcome.Unavailable, "Bạn đã chuẩn bị xong cho hôm nay.");
            }

            if (_playerState.Energy < PreparationEnergyCost)
            {
                return Result(ActivityOutcome.InsufficientResources, "Không đủ Energy để chuẩn bị.");
            }

            _worldClock.Advance(PreparationDurationMinutes);
            _playerState.TryChangeEnergy(-PreparationEnergyCost);
            _preparedDay = _worldClock.DayIndex;

            return Result(ActivityOutcome.Success, "Đã tắm rửa và chuẩn bị xong cho buổi hẹn hôm nay.");
        }

        public ActivityResult TryRest(bool confirmed = true)
        {
            if (!confirmed)
            {
                return Result(ActivityOutcome.Cancelled, "Nghỉ ngơi đã được hủy.");
            }

            int minutesUntilTomorrow = WorldClock.MinutesPerDay - _worldClock.MinuteOfDay;
            int minutesUntilWake = minutesUntilTomorrow + RestWakeMinute;

            // Advance first: overflow is rejected before any character state is mutated.
            _worldClock.Advance(minutesUntilWake);

            int energyRecovery = CharacterRuntimeState.MaximumCondition - _playerState.Energy;
            int fatigueRecovery = Math.Min(RestFatigueRecovery, _playerState.Fatigue);
            _playerState.TryChangeEnergy(energyRecovery);
            _playerState.TryChangeFatigue(-fatigueRecovery);
            _preparedDay = 0;

            return Result(ActivityOutcome.Success, "Bạn đã nghỉ ngơi. Ngày mới bắt đầu lúc 07:00.");
        }

        private static ActivityResult Result(ActivityOutcome outcome, string message)
        {
            return new ActivityResult(outcome, message);
        }
    }
}
