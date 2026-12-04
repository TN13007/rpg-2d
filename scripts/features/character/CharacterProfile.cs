using System;
using System.Collections.Generic;

namespace RPG2D.Features.Character
{
    public enum CharacterRole
    {
        Player,
        Npc
    }

    /// <summary>
    /// Immutable authored identity and declared traits for an adult character.
    /// </summary>
    public sealed class CharacterProfile
    {
        internal CharacterProfile(
            string id,
            string displayName,
            int age,
            CharacterRole role,
            IReadOnlyList<string> personalityTags,
            IReadOnlyList<string> preferenceTags,
            IReadOnlyList<string> boundaryTags
        )
        {
            Id = id;
            DisplayName = displayName;
            Age = age;
            Role = role;
            PersonalityTags = Array.AsReadOnly(Copy(personalityTags));
            PreferenceTags = Array.AsReadOnly(Copy(preferenceTags));
            BoundaryTags = Array.AsReadOnly(Copy(boundaryTags));
        }

        public string Id { get; }
        public string DisplayName { get; }
        public int Age { get; }
        public CharacterRole Role { get; }
        public IReadOnlyList<string> PersonalityTags { get; }
        public IReadOnlyList<string> PreferenceTags { get; }
        public IReadOnlyList<string> BoundaryTags { get; }

        private static string[] Copy(IReadOnlyList<string> values)
        {
            string[] copy = new string[values.Count];
            for (int index = 0; index < values.Count; index++)
            {
                copy[index] = values[index];
            }

            return copy;
        }
    }
}
