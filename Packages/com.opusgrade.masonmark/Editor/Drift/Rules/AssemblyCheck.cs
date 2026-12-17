using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>
    /// Assembly definitions exist with the blueprint's name, folder, root namespace and platforms,
    /// and only reference what the blueprint allows. References to Unity's own assemblies are always allowed.
    /// </summary>
    public sealed class AssemblyCheck : IDriftRule {

        private static readonly Regex GuidLine = new(@"^guid:\s*([0-9a-f]{32})", RegexOptions.Multiline);

        public string Section => "assemblies";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            if (blueprint.Assemblies.Count == 0) yield break;

            List<AsmDef> asmdefs = project.FilesWithExtension(".asmdef").Select(path => AsmDef.Read(project, path)).Where(a => a != null).ToList();
            Dictionary<string, string> namesByGuid = asmdefs.Where(a => a.Guid != null).GroupBy(a => a.Guid).ToDictionary(g => g.Key, g => g.First().Name);

            foreach (AssemblyRule rule in blueprint.Assemblies) {
                AsmDef asmdef = asmdefs.FirstOrDefault(a => a.Name == rule.Name);
                string location = string.IsNullOrEmpty(rule.Path) ? rule.Name : rule.Path;

                if (asmdef == null) {
                    yield return new DriftFinding(rule.Id, rule.Severity, location, $"Assembly definition {rule.Name} is missing.");
                    continue;
                }

                if (!string.IsNullOrEmpty(rule.Path) && asmdef.Folder != rule.Path.TrimEnd('/'))
                    yield return new DriftFinding(rule.Id, rule.Severity, asmdef.Path, $"{rule.Name} is in {asmdef.Folder}, expected {rule.Path}.");

                if (!string.IsNullOrEmpty(rule.RootNamespace) && asmdef.RootNamespace != rule.RootNamespace)
                    yield return new DriftFinding(rule.Id, rule.Severity, asmdef.Path, $"Root namespace is '{asmdef.RootNamespace}', expected '{rule.RootNamespace}'.");

                if (rule.EditorOnly != asmdef.EditorOnly)
                    yield return new DriftFinding(rule.Id, rule.Severity, asmdef.Path, rule.EditorOnly ? "Should be Editor only." : "Should not be Editor only.");

                foreach (string reference in asmdef.References) {
                    string name = reference.StartsWith("GUID:") && namesByGuid.TryGetValue(reference.Substring(5), out string resolved) ? resolved : reference;

                    if (name.StartsWith("Unity") || rule.AllowedReferences.Contains(name)) continue;

                    yield return new DriftFinding(rule.Id, rule.Severity, asmdef.Path, $"References {name}, which the blueprint does not allow for {rule.Name}.");
                }
            }
        }

        private sealed class AsmDef {

            public string Path;
            public string Folder;
            public string Name;
            public string RootNamespace;
            public string Guid;
            public bool EditorOnly;
            public List<string> References;

            public static AsmDef Read(ProjectFiles project, string path) {
                try {
                    JObject json = JObject.Parse(File.ReadAllText(project.FullPath(path)));
                    string meta = project.FullPath(path) + ".meta";
                    Match guid = File.Exists(meta) ? GuidLine.Match(File.ReadAllText(meta)) : Match.Empty;
                    List<string> platforms = json["includePlatforms"]?.ToObject<List<string>>() ?? new List<string>();

                    return new AsmDef {
                        Path = path,
                        Folder = path.Substring(0, path.LastIndexOf('/')),
                        Name = (string)json["name"],
                        RootNamespace = (string)json["rootNamespace"] ?? "",
                        Guid = guid.Success ? guid.Groups[1].Value : null,
                        EditorOnly = platforms.Count == 1 && platforms[0] == "Editor",
                        References = json["references"]?.ToObject<List<string>>() ?? new List<string>()
                    };
                } catch {
                    return null;
                }
            }

        }

    }

}
