using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace OpusGrade.MasonMark.Editor.Blueprints {

    /// <summary>
    /// Reads and writes masonmark.json. Field names are camelCase in JSON, enums are strings.
    /// </summary>
    public static class BlueprintLoader {

        public const string FileName = "masonmark.json";

        private static readonly JsonSerializerSettings Settings = new() {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter(new CamelCaseNamingStrategy()) },
            MissingMemberHandling = MissingMemberHandling.Error,
            Formatting = Formatting.Indented
        };

        /// <summary>Parses a blueprint. On failure returns false with a message that names the line and position.</summary>
        public static bool TryParse(string json, out Blueprint blueprint, out string error) {
            blueprint = null;
            error = null;

            try {
                blueprint = JsonConvert.DeserializeObject<Blueprint>(json, Settings);
            }
            catch (JsonException exception) {
                error = exception.Message;

                return false;
            }

            if (blueprint != null) return true;

            error = "The blueprint file is empty.";

            return false;
        }

        public static bool TryLoad(string path, out Blueprint blueprint, out string error) {
            if (File.Exists(path)) return TryParse(File.ReadAllText(path), out blueprint, out error);

            blueprint = null;
            error = $"No blueprint at {path}.";

            return false;
        }

        public static string ToJson(Blueprint blueprint) => JsonConvert.SerializeObject(blueprint, Settings);

        public static void Save(Blueprint blueprint, string path) => File.WriteAllText(path, ToJson(blueprint));

    }

}
