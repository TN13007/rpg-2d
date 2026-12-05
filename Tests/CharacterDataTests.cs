using RPG2D.Features.Character;
using Xunit;

namespace RPG2D.Tests
{
    public sealed class CharacterDataTests
    {
        private static CharacterData CreateCharacterData()
        {
            CharacterDatabase database = CharacterDatabase.FromJson("""
                {
                  "schemaVersion": 1,
                  "tagIds": [],
                  "characters": [
                    {
                      "id": "player_test",
                      "displayName": "Player",
                      "age": 20,
                      "role": "Player",
                      "personalityTags": [],
                      "preferenceTags": [],
                      "boundaryTags": []
                    },
                    {
                      "id": "npc_test",
                      "displayName": "NPC",
                      "age": 21,
                      "role": "Npc",
                      "personalityTags": [],
                      "preferenceTags": [],
                      "boundaryTags": []
                    }
                  ]
                }
                """);

            return new CharacterData(database);
        }

        [Fact]
        public void Constructor_CreatesIndependentDefaultRuntimeStatesForAllProfiles()
        {
            CharacterData characterData = CreateCharacterData();

            Assert.Equal(100, characterData.PlayerState.Energy);
            Assert.Equal(0.0, characterData.PlayerState.Fatigue);
            Assert.Equal(CharacterMood.Calm, characterData.PlayerState.Mood);
            Assert.True(characterData.TryGetState("npc_test", out CharacterRuntimeState npcState));
            Assert.NotSame(characterData.PlayerState, npcState);
            Assert.Equal(100, npcState.Energy);
        }

        [Fact]
        public void TryChangeEnergy_WhenValueRemainsInRange_UpdatesEnergy()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.True(playerState.TryChangeEnergy(-25));
            Assert.Equal(75, playerState.Energy);
            Assert.True(playerState.TryChangeEnergy(10));
            Assert.Equal(85, playerState.Energy);
        }

        [Theory]
        [InlineData(-101)]
        [InlineData(1)]
        public void TryChangeEnergy_WhenValueWouldLeaveRange_RejectsMutation(int amount)
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            bool changed = playerState.TryChangeEnergy(amount);

            Assert.False(changed);
            Assert.Equal(100, playerState.Energy);
        }

        [Fact]
        public void TryChangeFatigue_WhenValueRemainsInRange_UpdatesFatigue()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.True(playerState.TryChangeFatigue(40));
            Assert.Equal(40.0, playerState.Fatigue);
            Assert.True(playerState.TryChangeFatigue(-15));
            Assert.Equal(25.0, playerState.Fatigue);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(101)]
        public void TryChangeFatigue_WhenValueWouldLeaveRange_RejectsMutation(int amount)
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            bool changed = playerState.TryChangeFatigue(amount);

            Assert.False(changed);
            Assert.Equal(0.0, playerState.Fatigue);
        }

        [Fact]
        public void TryChangeWorkSkill_WhenValueRemainsInRange_UpdatesSkillAndSnapshot()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.True(playerState.TryChangeWorkSkill(5));
            Assert.Equal(5, playerState.WorkSkill);

            CharacterStatusSnapshot snapshot = playerState.GetSnapshot();
            Assert.Equal(5, snapshot.WorkSkill);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(101)]
        public void TryChangeWorkSkill_WhenValueWouldLeaveRange_RejectsMutation(int amount)
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.False(playerState.TryChangeWorkSkill(amount));
            Assert.Equal(0, playerState.WorkSkill);
        }

        [Fact]
        public void TrySetMood_WhenValueIsDeclared_UpdatesMood()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.True(playerState.TrySetMood(CharacterMood.Happy));
            Assert.Equal(CharacterMood.Happy, playerState.Mood);
        }

        [Fact]
        public void TrySetMood_WhenValueIsUndefined_RejectsMutation()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.False(playerState.TrySetMood((CharacterMood)999));
            Assert.Equal(CharacterMood.Calm, playerState.Mood);
        }

        [Fact]
        public void TrySetCurrentOutfitId_WhenReferenceIsValidOrCleared_UpdatesReference()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.True(playerState.TrySetCurrentOutfitId("outfit_casual"));
            Assert.Equal("outfit_casual", playerState.CurrentOutfitId);
            Assert.True(playerState.TrySetCurrentOutfitId(null));
            Assert.Null(playerState.CurrentOutfitId);
        }

        [Fact]
        public void TrySetCurrentOutfitId_WhenReferenceIsBlank_RejectsMutation()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.False(playerState.TrySetCurrentOutfitId(" "));
            Assert.Null(playerState.CurrentOutfitId);
        }

        [Fact]
        public void TrySetCurrentOutfitId_WhenReferenceHasOuterWhitespace_RejectsMutation()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;

            Assert.False(playerState.TrySetCurrentOutfitId(" outfit_casual"));
            Assert.False(playerState.TrySetCurrentOutfitId("outfit_casual "));
            Assert.Null(playerState.CurrentOutfitId);
        }

        [Fact]
        public void GetSnapshot_ReturnsReadOnlyCopyOfCurrentStatus()
        {
            CharacterRuntimeState playerState = CreateCharacterData().PlayerState;
            Assert.True(playerState.TryChangeEnergy(-20));
            Assert.True(playerState.TryChangeFatigue(30));
            Assert.True(playerState.TrySetMood(CharacterMood.Happy));

            CharacterStatusSnapshot snapshot = playerState.GetSnapshot();
            Assert.Equal("player_test", snapshot.CharacterId);
            Assert.Equal(80, snapshot.Energy);
            Assert.Equal(30.0, snapshot.Fatigue);
            Assert.Equal(CharacterMood.Happy, snapshot.Mood);

            Assert.True(playerState.TryChangeEnergy(-10));
            Assert.Equal(80, snapshot.Energy);
            Assert.Equal(70, playerState.Energy);
        }

        [Fact]
        public void TryGetSnapshot_WhenCharacterDoesNotExist_ReturnsFalse()
        {
            CharacterData characterData = CreateCharacterData();

            Assert.False(characterData.TryGetSnapshot("missing_character", out _));
        }
    }
}
