using System.Text.Json;
using RPG2D.Features.Character;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class CharacterDatabaseTests
    {
        private const string ValidManifest = """
            {
              "schemaVersion": 1,
              "tagIds": ["reserved", "curious", "quiet"],
              "characters": [
                {
                  "id": "player_ari",
                  "displayName": "Ari",
                  "age": 22,
                  "role": "Player",
                  "personalityTags": ["curious"],
                  "preferenceTags": ["quiet"],
                  "boundaryTags": ["reserved"]
                },
                {
                  "id": "npc_mina",
                  "displayName": "Mina",
                  "age": 24,
                  "role": "Npc",
                  "personalityTags": ["reserved"],
                  "preferenceTags": ["quiet"],
                  "boundaryTags": []
                },
                {
                  "id": "npc_jules",
                  "displayName": "Jules",
                  "age": 25,
                  "role": "Npc",
                  "personalityTags": ["curious"],
                  "preferenceTags": [],
                  "boundaryTags": ["reserved"]
                }
              ]
            }
            """;

        [Fact]
        public void FromJson_WhenManifestIsValid_LoadsOnePlayerAndTwoDistinctAdultNpcs()
        {
            CharacterDatabase database = CharacterDatabase.FromJson(ValidManifest);

            Assert.Equal(3, database.Profiles.Count);
            Assert.Equal("player_ari", database.PlayerProfile.Id);
            Assert.Equal(22, database.PlayerProfile.Age);
            Assert.Equal(CharacterRole.Player, database.PlayerProfile.Role);
            Assert.True(database.TryGetProfile("npc_mina", out CharacterProfile mina));
            Assert.True(database.TryGetProfile("npc_jules", out CharacterProfile jules));
            Assert.Equal(24, mina.Age);
            Assert.Equal(25, jules.Age);
            Assert.NotEqual(mina.PersonalityTags, jules.PersonalityTags);
            Assert.NotEqual(mina.PreferenceTags, jules.PreferenceTags);
        }

        [Fact]
        public void FromJson_WhenAgeIsMissing_ThrowsActionableJsonException()
        {
            string json = ValidManifest.Replace("\"age\": 22,", string.Empty);

            JsonException exception = Assert.Throws<JsonException>(() =>
                CharacterDatabase.FromJson(json));

            Assert.Contains("age of at least 18", exception.Message);
        }

        [Theory]
        [InlineData(17)]
        [InlineData(0)]
        [InlineData(-1)]
        public void FromJson_WhenAgeIsBelowAdultMinimum_ThrowsJsonException(int age)
        {
            string json = ValidManifest.Replace("\"age\": 22", "\"age\": " + age);

            Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json));
        }

        [Fact]
        public void FromJson_WhenProfileIdsAreDuplicated_ThrowsJsonException()
        {
            string json = ValidManifest.Replace("npc_mina", "player_ari");

            JsonException exception = Assert.Throws<JsonException>(() =>
                CharacterDatabase.FromJson(json));

            Assert.Contains("Duplicate character profile ID", exception.Message);
        }

        [Fact]
        public void FromJson_WhenProfileIdHasOuterWhitespace_ThrowsJsonException()
        {
            string json = ValidManifest.Replace(
                "\\"id\\": \\"player_ari\\"",
                "\\"id\\": \\" player_ari \\""
            );

            Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json));
        }

        [Fact]
        public void FromJson_WhenTagIdHasOuterWhitespace_ThrowsJsonException()
        {
            string json = ValidManifest.Replace(
                "\\"reserved\\", \\"curious\\", \\"quiet\\"",
                "\\"reserved \\", \\"curious\\", \\"quiet\\""
            );

            Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json));
        }

        [Fact]
        public void FromJson_WhenTagReferenceIsUnknown_ThrowsJsonException()
        {
            string json = ValidManifest.Replace(
                "\"personalityTags\": [\"curious\"]",
                "\"personalityTags\": [\"unknown_tag\"]"
            );

            JsonException exception = Assert.Throws<JsonException>(() =>
                CharacterDatabase.FromJson(json));

            Assert.Contains("unknown", exception.Message);
            Assert.Contains("personalityTags", exception.Message);
        }

        [Fact]
        public void FromJson_WhenTagIdIsDuplicated_ThrowsJsonException()
        {
            string json = ValidManifest.Replace(
                "\"reserved\", \"curious\", \"quiet\"",
                "\"reserved\", \"curious\", \"quiet\", \"RESERVED\""
            );

            Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json));
        }

        [Fact]
        public void FromJson_WhenPlayerProfileIsMissing_ThrowsJsonException()
        {
            string json = ValidManifest.Replace("\"role\": \"Player\"", "\"role\": \"Npc\"");

            Assert.Contains(
                "exactly one Player profile",
                Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json)).Message
            );
        }

        [Fact]
        public void FromJson_WhenMultiplePlayerProfilesExist_ThrowsJsonException()
        {
            string json = ValidManifest.Replace(
                "\"role\": \"Npc\"",
                "\"role\": \"Player\"",
                System.StringComparison.Ordinal
            );

            Assert.Throws<JsonException>(() => CharacterDatabase.FromJson(json));
        }
    }
}
