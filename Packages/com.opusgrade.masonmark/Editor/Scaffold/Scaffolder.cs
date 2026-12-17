using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Scaffold {

    /// <summary>
    /// Sets up a project from a blueprint: folders, assembly definitions and packages.
    /// Plans first, then applies. Never overwrites or removes anything that already exists.
    /// </summary>
    public static class Scaffolder {

        private const string ManifestPath = "Packages/manifest.json";
        private static readonly Regex VersionNumber = new(@"\d+(?:\.\d+){1,3}(?:-[0-9A-Za-z.]+)?");

        public static List<ScaffoldStep> Plan(Blueprint blueprint, string projectRoot) {
            List<ScaffoldStep> steps = new();
            HashSet<string> folders = new();

            foreach (FolderRule rule in blueprint.Folders)
                AddFolder(rule.Path);

            foreach (AssemblyRule rule in blueprint.Assemblies) {
                if (string.IsNullOrEmpty(rule.Path) || string.IsNullOrEmpty(rule.Name)) continue;

                AddFolder(rule.Path);

                string folder = Path.Combine(projectRoot, rule.Path);
                bool hasAssembly = Directory.Exists(folder) && Directory.GetFiles(folder, "*.asmdef").Length > 0;

                if (!hasAssembly) steps.Add(new ScaffoldStep(ScaffoldKind.Assembly, $"{rule.Path.TrimEnd('/')}/{rule.Name}.asmdef", AssemblyJson(rule, blueprint)));
            }

            JObject dependencies = ReadDependencies(projectRoot);

            foreach (PackageRule rule in blueprint.Packages) {
                if (rule.Banned || string.IsNullOrEmpty(rule.Name) || dependencies?[rule.Name] != null) continue;

                string source = PackageSource(rule);

                steps.Add(source != null
                    ? new ScaffoldStep(ScaffoldKind.Package, rule.Name, source)
                    : new ScaffoldStep(ScaffoldKind.ManualPackage, rule.Name, "the blueprint gives no registry version or git URL to install from."));
            }

            return steps;

            void AddFolder(string path) {
                if (string.IsNullOrEmpty(path)) return;

                string clean = path.Replace('\\', '/').TrimEnd('/');

                if (folders.Add(clean) && !Directory.Exists(Path.Combine(projectRoot, clean)))
                    steps.Add(new ScaffoldStep(ScaffoldKind.Folder, clean));
            }
        }

        /// <summary>Creates the planned folders, assemblies and manifest entries. Returns how many steps it applied.</summary>
        public static int Apply(IReadOnlyList<ScaffoldStep> steps, string projectRoot) {
            int applied = 0;

            foreach (ScaffoldStep step in steps.Where(s => s.Kind == ScaffoldKind.Folder)) {
                Directory.CreateDirectory(Path.Combine(projectRoot, step.Path));
                applied++;
            }

            foreach (ScaffoldStep step in steps.Where(s => s.Kind == ScaffoldKind.Assembly)) {
                string path = Path.Combine(projectRoot, step.Path);
                if (File.Exists(path)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, step.Value);
                applied++;
            }

            List<ScaffoldStep> packages = steps.Where(s => s.Kind == ScaffoldKind.Package).ToList();

            if (packages.Count > 0) {
                string manifestPath = Path.Combine(projectRoot, ManifestPath);
                JObject manifest = File.Exists(manifestPath) ? JObject.Parse(File.ReadAllText(manifestPath)) : new JObject();

                if (manifest["dependencies"] is not JObject dependencies) {
                    dependencies = new JObject();
                    manifest["dependencies"] = dependencies;
                }

                foreach (ScaffoldStep step in packages.Where(step => dependencies[step.Path] == null)) {
                    dependencies[step.Path] = step.Value;
                    applied++;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(manifestPath)!);
                File.WriteAllText(manifestPath, manifest.ToString(Formatting.Indented) + "\n");
            }

            return applied;
        }

        /// <summary>A git or file URL is used as is. A version number works for Unity's own registry packages only.</summary>
        public static string PackageSource(PackageRule rule) {
            string version = rule.Version?.Trim();
            if (string.IsNullOrEmpty(version)) return null;

            if (version.Contains("://") || version.StartsWith("file:") || version.StartsWith("git@")) return version;
            if (!rule.Name.StartsWith("com.unity.")) return null;

            Match number = VersionNumber.Match(version);

            return number.Success ? number.Value : null;
        }

        private static string AssemblyJson(AssemblyRule rule, Blueprint blueprint) {
            HashSet<string> blueprintAssemblies = new(blueprint.Assemblies.Select(a => a.Name));

            JObject asmdef = new() {
                ["name"] = rule.Name,
                ["rootNamespace"] = rule.RootNamespace ?? "",
                ["references"] = new JArray(rule.AllowedReferences.Where(blueprintAssemblies.Contains).ToArray<object>()),
                ["includePlatforms"] = rule.EditorOnly ? new JArray("Editor") : new JArray(),
                ["excludePlatforms"] = new JArray(),
                ["allowUnsafeCode"] = false,
                ["overrideReferences"] = false,
                ["precompiledReferences"] = new JArray(),
                ["autoReferenced"] = true,
                ["defineConstraints"] = new JArray(),
                ["versionDefines"] = new JArray(),
                ["noEngineReferences"] = false
            };

            return asmdef.ToString(Formatting.Indented) + "\n";
        }

        private static JObject ReadDependencies(string projectRoot) {
            string path = Path.Combine(projectRoot, ManifestPath);

            try {
                return File.Exists(path) ? JObject.Parse(File.ReadAllText(path))["dependencies"] as JObject : null;
            } catch {
                return null;
            }
        }

    }

}
