using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace RPG2D.Features.Character
{
    internal sealed class CharacterManifest
    {
        [JsonPropertyName("schemaVersion")]
        public int SchemaVersion { get; set; }

        [JsonPropertyName("tagIds")]
        public List<string?>? TagIds { get; set; }

        [JsonPropertyName("characters")]
        public List<CharacterProfileManifest?>? Characters { get; set; }
    }

    internal sealed class CharacterProfileManifest
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("displayName")]
        public string? DisplayName { get; set; }

        [JsonPropertyName("age")]
        public int? Age { get; set; }

        [JsonPropertyName("role")]
        public string? Role { get; set; }

        [JsonPropertyName("personalityTags")]
        public List<string?>? PersonalityTags { get; set; }

        [JsonPropertyName("preferenceTags")]
        public List<string?>? PreferenceTags { get; set; }

        [JsonPropertyName("boundaryTags")]
        public List<string?>? BoundaryTags { get; set; }
    }

    /// <summary>
    /// Immutable catalogue of authored character profiles and the tag IDs they may reference.
    /// </summary>
    public sealed class CharacterDatabase
    {
        private const string ManifestPath = "res://data/characters/characters.json";
        private readonly Dictionary<string, CharacterProfile> _profiles =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly IReadOnlyList<CharacterProfile> _profilesView;

        private CharacterDatabase()
        {
            _profilesView = Array.Empty<CharacterProfile>();
        }

        private CharacterDatabase(List<CharacterProfile> profiles)
        {
            foreach (CharacterProfile profile in profiles)
            {
                _profiles.Add(profile.Id, profile);
            }

            _profilesView = Array.AsReadOnly(profiles.ToArray());
        }

        public IReadOnlyList<CharacterProfile> Profiles => _profilesView;
        public CharacterProfile PlayerProfile { get; private init; } = null!;

        public static CharacterDatabase Load()
        {
            Godot.FileAccess? file = Godot.FileAccess.Open(
                ManifestPath,
                Godot.FileAccess.ModeFlags.Read
            );

            if (file == null)
            {
                throw new InvalidOperationException(
                    "Could not read character manifest '" + ManifestPath + "'."
                );
            }

            string json = file.GetAsText();
            file.Close();

            try
            {
                return FromJson(json);
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    "Invalid character manifest '" + ManifestPath + "': " + exception.Message,
                    exception
                );
            }
        }

        public static CharacterDatabase FromJson(string json)
        {
            CharacterManifest? manifest = JsonSerializer.Deserialize<CharacterManifest>(json);
            if (manifest == null ||
                manifest.SchemaVersion != 1 ||
                manifest.TagIds == null ||
                manifest.Characters == null)
            {
                throw new JsonException(
                    "Character manifest must use schemaVersion 1 and contain tagIds and characters arrays."
                );
            }

            HashSet<string> knownTagIds = new(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < manifest.TagIds.Count; index++)
            {
                string? tagId = manifest.TagIds[index];
                if (string.IsNullOrWhiteSpace(tagId) ||
                    !string.Equals(tagId, tagId.Trim(), StringComparison.Ordinal) ||
                    !knownTagIds.Add(tagId))
                {
                    throw new JsonException(
                        "Character tag ID at index " + index + " is empty or duplicated."
                    );
                }
            }

            List<CharacterProfile> profiles = new();
            HashSet<string> profileIds = new(StringComparer.OrdinalIgnoreCase);
            CharacterProfile? playerProfile = null;

            for (int index = 0; index < manifest.Characters.Count; index++)
            {
                CharacterProfileManifest? profileData = manifest.Characters[index];
                if (profileData == null ||
                    string.IsNullOrWhiteSpace(profileData.Id) ||
                    !string.Equals(profileData.Id, profileData.Id.Trim(), StringComparison.Ordinal) ||
                    string.IsNullOrWhiteSpace(profileData.DisplayName) ||
                    !profileData.Age.HasValue ||
                    profileData.Age.Value < 18 ||
                    !TryParseRole(profileData.Role, out CharacterRole role) ||
                    profileData.PersonalityTags == null ||
                    profileData.PreferenceTags == null ||
                    profileData.BoundaryTags == null)
                {
                    throw new JsonException(
                        "Character profile at index " + index +
                        " is invalid. It requires an ID, displayName, age of at least 18, " +
                        "a valid role and all three tag arrays."
                    );
                }

                if (!profileIds.Add(profileData.Id))
                {
                    throw new JsonException(
                        "Duplicate character profile ID '" + profileData.Id + "'."
                    );
                }

                ValidateTagReferences(profileData.Id, "personalityTags",
                    profileData.PersonalityTags, knownTagIds);
                ValidateTagReferences(profileData.Id, "preferenceTags",
                    profileData.PreferenceTags, knownTagIds);
                ValidateTagReferences(profileData.Id, "boundaryTags",
                    profileData.BoundaryTags, knownTagIds);

                CharacterProfile profile = new(
                    profileData.Id,
                    profileData.DisplayName,
                    profileData.Age.Value,
                    role,
                    ToRequiredTags(profileData.PersonalityTags),
                    ToRequiredTags(profileData.PreferenceTags),
                    ToRequiredTags(profileData.BoundaryTags)
                );

                profiles.Add(profile);
                if (role == CharacterRole.Player)
                {
                    if (playerProfile != null)
                    {
                        throw new JsonException("Character manifest must contain exactly one Player profile.");
                    }

                    playerProfile = profile;
                }
            }

            if (playerProfile == null)
            {
                throw new JsonException("Character manifest must contain exactly one Player profile.");
            }

            CharacterDatabase database = new(profiles)
            {
                PlayerProfile = playerProfile
            };
            return database;
        }

        public bool TryGetProfile(string characterId, out CharacterProfile profile)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                profile = null!;
                return false;
            }

            return _profiles.TryGetValue(characterId, out profile!);
        }

        private static void ValidateTagReferences(
            string characterId,
            string propertyName,
            List<string?> tagIds,
            HashSet<string> knownTagIds
        )
        {
            HashSet<string> seenTagIds = new(StringComparer.OrdinalIgnoreCase);
            foreach (string? tagId in tagIds)
            {
                if (string.IsNullOrWhiteSpace(tagId) ||
                    !knownTagIds.Contains(tagId) ||
                    !seenTagIds.Add(tagId))
                {
                    throw new JsonException(
                        "Character '" + characterId + "' has an empty, unknown or duplicate tag ID " +
                        "in '" + propertyName + "': '" + tagId + "'."
                    );
                }
            }
        }

        private static IReadOnlyList<string> ToRequiredTags(List<string?> tagIds)
        {
            List<string> result = new(tagIds.Count);
            foreach (string? tagId in tagIds)
            {
                result.Add(tagId!);
            }

            return result;
        }

        private static bool TryParseRole(string? value, out CharacterRole role)
        {
            role = value switch
            {
                "Player" => CharacterRole.Player,
                "Npc" => CharacterRole.Npc,
                _ => (CharacterRole)(-1)
            };

            return Enum.IsDefined(role);
        }
    }
}
