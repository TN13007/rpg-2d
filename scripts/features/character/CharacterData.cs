using System;
using System.Collections.Generic;

namespace RPG2D.Features.Character
{
    public enum CharacterMood
    {
        Calm,
        Happy,
        Upset
    }

    /// <summary>
    /// Immutable status values exposed to UI and other read-only consumers.
    /// </summary>
    public sealed class CharacterStatusSnapshot
    {
        internal CharacterStatusSnapshot(
            string characterId,
            int energy,
            double fatigue,
            int cleanliness,
            int workSkill,
            CharacterMood mood,
            string? currentOutfitId
        )
        {
            CharacterId = characterId;
            Energy = energy;
            Fatigue = fatigue;
            Cleanliness = cleanliness;
            WorkSkill = workSkill;
            Mood = mood;
            CurrentOutfitId = currentOutfitId;
        }

        public string CharacterId { get; }
        public int Energy { get; }
        public double Fatigue { get; }
        public int Cleanliness { get; }
        public int WorkSkill { get; }
        public CharacterMood Mood { get; }
        public string? CurrentOutfitId { get; }
    }

    /// <summary>
    /// Mutable runtime condition for one character.
    /// </summary>
    public sealed class CharacterRuntimeState
    {
        public const int MinimumCondition = 0;
        public const int MaximumCondition = 100;

        internal CharacterRuntimeState(CharacterProfile profile)
        {
            Profile = profile;
            Energy = MaximumCondition;
            Fatigue = MinimumCondition;
            Cleanliness = MaximumCondition;
            WorkSkill = MinimumCondition;
            Mood = CharacterMood.Calm;
        }

        public CharacterProfile Profile { get; }
        public int Energy { get; private set; }
        public double Fatigue { get; private set; }
        public int Cleanliness { get; private set; }
        public int WorkSkill { get; private set; }
        public CharacterMood Mood { get; private set; }
        public string? CurrentOutfitId { get; private set; }

        public bool TryChangeEnergy(int amount)
        {
            long nextEnergy = (long)Energy + amount;
            if (nextEnergy < MinimumCondition || nextEnergy > MaximumCondition)
            {
                return false;
            }

            Energy = (int)nextEnergy;
            return true;
        }

        public bool TryChangeFatigue(double amount)
        {
            double nextFatigue = Fatigue + amount;
            if (double.IsNaN(amount) ||
                double.IsInfinity(amount) ||
                nextFatigue < MinimumCondition ||
                nextFatigue > MaximumCondition)
            {
                return false;
            }

            Fatigue = nextFatigue;
            return true;
        }

        public void AddFatigue(double amount)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0)
            {
                return;
            }

            Fatigue = Math.Clamp(Fatigue + amount, MinimumCondition, MaximumCondition);
        }

        public void RestoreFatigue(double amount)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0)
            {
                return;
            }

            Fatigue = Math.Clamp(Fatigue - amount, MinimumCondition, MaximumCondition);
        }

        public bool TryChangeCleanliness(int amount)
        {
            long nextCleanliness = (long)Cleanliness + amount;
            if (nextCleanliness < MinimumCondition || nextCleanliness > MaximumCondition)
            {
                return false;
            }

            Cleanliness = (int)nextCleanliness;
            return true;
        }

        public bool TryChangeWorkSkill(int amount)
        {
            long nextSkill = (long)WorkSkill + amount;
            if (nextSkill < MinimumCondition || nextSkill > MaximumCondition)
            {
                return false;
            }

            WorkSkill = (int)nextSkill;
            return true;
        }

        public bool TrySetMood(CharacterMood mood)
        {
            if (!Enum.IsDefined(mood))
            {
                return false;
            }

            Mood = mood;
            return true;
        }

        public bool TrySetCurrentOutfitId(string? outfitId)
        {
            if (outfitId != null &&
                (string.IsNullOrWhiteSpace(outfitId) ||
                 !string.Equals(outfitId, outfitId.Trim(), StringComparison.Ordinal)))
            {
                return false;
            }

            CurrentOutfitId = outfitId;
            return true;
        }

        public CharacterStatusSnapshot GetSnapshot()
        {
            return new CharacterStatusSnapshot(
                Profile.Id,
                Energy,
                Fatigue,
                Cleanliness,
                WorkSkill,
                Mood,
                CurrentOutfitId
            );
        }
    }

    /// <summary>
    /// Owns mutable runtime state for every profile in one GameSession.
    /// </summary>
    public sealed class CharacterData
    {
        private readonly Dictionary<string, CharacterRuntimeState> _states =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly CharacterRuntimeState _playerState;

        public CharacterData(CharacterDatabase characterDatabase)
        {
            ArgumentNullException.ThrowIfNull(characterDatabase);
            Database = characterDatabase;

            CharacterRuntimeState? playerState = null;
            foreach (CharacterProfile profile in characterDatabase.Profiles)
            {
                CharacterRuntimeState state = new(profile);
                _states.Add(profile.Id, state);
                if (profile.Role == CharacterRole.Player)
                {
                    playerState = state;
                }
            }

            if (playerState == null)
            {
                throw new ArgumentException(
                    "Character database must contain a Player profile.",
                    nameof(characterDatabase)
                );
            }

            _playerState = playerState;
        }

        public CharacterDatabase Database { get; }
        public CharacterRuntimeState PlayerState => _playerState;

        public bool TryGetState(string characterId, out CharacterRuntimeState state)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                state = null!;
                return false;
            }

            return _states.TryGetValue(characterId, out state!);
        }

        public bool TryGetSnapshot(string characterId, out CharacterStatusSnapshot snapshot)
        {
            if (!TryGetState(characterId, out CharacterRuntimeState state))
            {
                snapshot = null!;
                return false;
            }

            snapshot = state.GetSnapshot();
            return true;
        }
    }
}
