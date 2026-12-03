using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using RPG2D.Features.Interaction.Data;

namespace RPG2D.Features.Study
{
    /// <summary>
    /// Loads and validates the small authored class/content catalogue used by the study prototype.
    /// </summary>
    public sealed class StudyClassDatabase
    {
        private const string ClassesPath = "res://data/study/classes.json";
        private const string ContentsPath = "res://data/study/study_contents.json";

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly Dictionary<string, StudyClassDefinition> _classes =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StudyContentDefinition> _contents =
            new(StringComparer.OrdinalIgnoreCase);

        public bool TryGetClass(string id, out StudyClassDefinition definition)
        {
            return _classes.TryGetValue(id, out definition!);
        }

        public bool TryGetContent(string id, out StudyContentDefinition definition)
        {
            return _contents.TryGetValue(id, out definition!);
        }

        public static StudyClassDatabase Load(
            DialogueDatabase dialogueDatabase,
            Node sceneRoot
        )
        {
            ArgumentNullException.ThrowIfNull(dialogueDatabase);
            ArgumentNullException.ThrowIfNull(sceneRoot);

            HashSet<string> seatIds = new(StringComparer.OrdinalIgnoreCase);
            CollectSeatIds(sceneRoot, seatIds);
            if (seatIds.Count == 0)
            {
                return new StudyClassDatabase();
            }

            string classesJson = ReadJson(ClassesPath);
            string contentsJson = ReadJson(ContentsPath);
            HashSet<string> dialogueIds = new(dialogueDatabase.GetDialogueIds(), StringComparer.OrdinalIgnoreCase);

            StudyClassDatabase database = FromJson(
                classesJson,
                contentsJson,
                dialogueIds,
                seatIds,
                out IReadOnlyList<string> diagnostics
            );

            foreach (string diagnostic in diagnostics)
            {
                GD.PushError(diagnostic);
            }

            foreach (StudyClassDefinition definition in database._classes.Values.ToArray())
            {
                if (!dialogueDatabase.TryGetDialogue(definition.DialogueId, out DialogueDefinition dialogue))
                {
                    database._classes.Remove(definition.Id);
                    continue;
                }

                bool hasStudyChoice = dialogue.Choices.Any(choice =>
                    string.Equals(choice.Action, "startStudy", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(choice.ClassId, definition.Id, StringComparison.OrdinalIgnoreCase)
                );

                if (!hasStudyChoice)
                {
                    GD.PushError(
                        $"Study class '{definition.Id}' references dialogue '{definition.DialogueId}' " +
                        "without a matching startStudy choice."
                    );
                    database._classes.Remove(definition.Id);
                }
            }

            return database;
        }

        public static StudyClassDatabase FromJson(
            string classesJson,
            string contentsJson,
            IReadOnlySet<string> dialogueIds,
            IReadOnlySet<string> seatIds,
            out IReadOnlyList<string> diagnostics
        )
        {
            ArgumentNullException.ThrowIfNull(dialogueIds);
            ArgumentNullException.ThrowIfNull(seatIds);

            List<string> messages = new();
            StudyClassDatabase database = new();

            StudyContentManifest? contentManifest = Deserialize<StudyContentManifest>(
                contentsJson,
                "study content",
                messages
            );
            if (contentManifest?.SchemaVersion == 1 && contentManifest.Contents != null)
            {
                foreach (StudyContentEntry? entry in contentManifest.Contents)
                {
                    if (entry == null ||
                        string.IsNullOrWhiteSpace(entry.Id) ||
                        string.IsNullOrWhiteSpace(entry.Title) ||
                        string.IsNullOrWhiteSpace(entry.Description) ||
                        database._contents.ContainsKey(entry.Id))
                    {
                        messages.Add("Study content entries need unique IDs, titles and descriptions.");
                        continue;
                    }

                    database._contents.Add(
                        entry.Id,
                        new StudyContentDefinition(entry.Id, entry.Title, entry.Description)
                    );
                }
            }
            else
            {
                messages.Add("Study content manifest must use schemaVersion 1 and contain a contents array.");
            }

            StudyClassManifest? classManifest = Deserialize<StudyClassManifest>(
                classesJson,
                "study classes",
                messages
            );
            if (classManifest?.SchemaVersion == 1 && classManifest.Classes != null)
            {
                foreach (StudyClassEntry? entry in classManifest.Classes)
                {
                    if (entry == null ||
                        string.IsNullOrWhiteSpace(entry.Id) ||
                        database._classes.ContainsKey(entry.Id))
                    {
                        messages.Add("Study class entries need unique, non-empty IDs.");
                        continue;
                    }

                    if (entry.StartMinute < 0 ||
                        entry.StartMinute >= 1440 ||
                        entry.EndMinute <= entry.StartMinute ||
                        entry.EndMinute > 1440)
                    {
                        messages.Add($"Study class '{entry.Id}' has an invalid time window.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(entry.AssignedSeatId) ||
                        !seatIds.Contains(entry.AssignedSeatId))
                    {
                        messages.Add(
                            $"Study class '{entry.Id}' references missing assigned seat '{entry.AssignedSeatId}'."
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(entry.DialogueId) ||
                        !dialogueIds.Contains(entry.DialogueId))
                    {
                        messages.Add(
                            $"Study class '{entry.Id}' references missing dialogue '{entry.DialogueId}'."
                        );
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(entry.ContentId) ||
                        !database._contents.ContainsKey(entry.ContentId))
                    {
                        messages.Add(
                            $"Study class '{entry.Id}' references missing study content '{entry.ContentId}'."
                        );
                        continue;
                    }

                    database._classes.Add(
                        entry.Id,
                        new StudyClassDefinition(
                            entry.Id,
                            entry.StartMinute,
                            entry.EndMinute,
                            entry.AssignedSeatId,
                            entry.DialogueId,
                            entry.ContentId
                        )
                    );
                }
            }
            else
            {
                messages.Add("Study class manifest must use schemaVersion 1 and contain a classes array.");
            }

            diagnostics = messages.AsReadOnly();
            return database;
        }

        private static T? Deserialize<T>(string json, string description, List<string> diagnostics)
            where T : class
        {
            try
            {
                return JsonSerializer.Deserialize<T>(json, _jsonOptions);
            }
            catch (JsonException exception)
            {
                diagnostics.Add($"Invalid {description} JSON: {exception.Message}");
                return null;
            }
        }

        private static string ReadJson(string path)
        {
            Godot.FileAccess? file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            if (file == null)
            {
                GD.PushError($"Could not read study data '{path}': {Godot.FileAccess.GetOpenError()}");
                return string.Empty;
            }

            string json = file.GetAsText();
            file.Close();
            return json;
        }

        private static void CollectSeatIds(Node node, HashSet<string> seatIds)
        {
            if (node is StudySeatController seat &&
                !string.IsNullOrWhiteSpace(seat.InteractableId))
            {
                if (!seatIds.Add(seat.InteractableId))
                {
                    GD.PushError(
                        $"Duplicate StudySeatController InteractableId '{seat.InteractableId}'."
                    );
                }
            }

            foreach (Node child in node.GetChildren())
            {
                CollectSeatIds(child, seatIds);
            }
        }

        private sealed class StudyContentManifest
        {
            [JsonPropertyName("schemaVersion")]
            public int SchemaVersion { get; set; }

            [JsonPropertyName("contents")]
            public List<StudyContentEntry?>? Contents { get; set; }
        }

        private sealed class StudyContentEntry
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("title")]
            public string Title { get; set; } = string.Empty;

            [JsonPropertyName("description")]
            public string Description { get; set; } = string.Empty;
        }

        private sealed class StudyClassManifest
        {
            [JsonPropertyName("schemaVersion")]
            public int SchemaVersion { get; set; }

            [JsonPropertyName("classes")]
            public List<StudyClassEntry?>? Classes { get; set; }
        }

        private sealed class StudyClassEntry
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = string.Empty;

            [JsonPropertyName("startMinute")]
            public int StartMinute { get; set; }

            [JsonPropertyName("endMinute")]
            public int EndMinute { get; set; }

            [JsonPropertyName("assignedSeatId")]
            public string AssignedSeatId { get; set; } = string.Empty;

            [JsonPropertyName("dialogueId")]
            public string DialogueId { get; set; } = string.Empty;

            [JsonPropertyName("contentId")]
            public string ContentId { get; set; } = string.Empty;
        }
    }
}
