using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace OpusGrade.MasonMark.Editor.Blueprints {

    /// <summary>
    /// Checks that a blueprint is internally consistent before any drift check trusts it.
    /// </summary>
    public static class BlueprintValidator {

        public static List<string> Validate(Blueprint blueprint) {
            List<string> problems = new();

            if (blueprint.SchemaVersion > Blueprint.CurrentSchemaVersion)
                problems.Add($"schemaVersion {blueprint.SchemaVersion} is newer than this MasonMark supports ({Blueprint.CurrentSchemaVersion}). Update the package.");

            if (string.IsNullOrWhiteSpace(blueprint.Meta?.Name)) problems.Add("meta.name is missing.");

            HashSet<string> ids = new();

            foreach (FolderRule rule in blueprint.Folders) CheckId(rule.Id, "folders", ids, problems);
            foreach (AssemblyRule rule in blueprint.Assemblies) CheckId(rule.Id, "assemblies", ids, problems);
            foreach (NamingRule rule in blueprint.Naming) CheckId(rule.Id, "naming", ids, problems);
            foreach (BannedPattern rule in blueprint.Code.Banned) CheckId(rule.Id, "code.banned", ids, problems);
            foreach (PackageRule rule in blueprint.Packages) CheckId(rule.Id, "packages", ids, problems);

            HashSet<string> assemblyNames = new();

            foreach (AssemblyRule rule in blueprint.Assemblies)
                assemblyNames.Add(rule.Name);

            foreach (AssemblyRule rule in blueprint.Assemblies) {
                foreach (string reference in rule.AllowedReferences) {
                    if (!assemblyNames.Contains(reference) && !reference.StartsWith("Unity"))
                        problems.Add($"assemblies.{rule.Id}: allowed reference '{reference}' is not an assembly in this blueprint.");
                }
            }

            foreach (NamingRule rule in blueprint.Naming) CheckRegex(rule.Pattern, $"naming.{rule.Id}", problems);
            foreach (BannedPattern rule in blueprint.Code.Banned) CheckRegex(rule.Pattern, $"code.banned.{rule.Id}", problems);

            return problems;
        }

        private static void CheckId(string id, string section, HashSet<string> ids, List<string> problems) {
            if (string.IsNullOrWhiteSpace(id)) {
                problems.Add($"{section}: a rule has no id.");

                return;
            }

            if (!ids.Add(id)) problems.Add($"{section}: id '{id}' is used more than once.");
        }

        private static void CheckRegex(string pattern, string where, List<string> problems) {
            if (string.IsNullOrEmpty(pattern)) {
                problems.Add($"{where}: pattern is missing.");

                return;
            }

            try {
                _ = new Regex(pattern);
            }
            catch (System.ArgumentException exception) {
                problems.Add($"{where}: pattern is not a valid regex ({exception.Message}).");
            }
        }

    }

}
