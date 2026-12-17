using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>
    /// Every script under Assets has a namespace, and with mirrorFolders on it matches the folders.
    /// Inside a blueprint assembly the namespace starts at that assembly's rootNamespace; elsewhere at namespaces.root.
    /// Folders in skipFolders and folders starting with "_" (such as "_Game") add no namespace segment.
    /// </summary>
    public sealed class NamespaceCheck : IDriftRule {

        private static readonly Regex NamespaceDeclaration = new(@"^\s*namespace\s+([A-Za-z_][\w.]*)", RegexOptions.Multiline);
        private static readonly Regex InvalidCharacters = new(@"[^A-Za-z0-9_]");

        public string Section => "namespaces";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            NamespaceRule rule = blueprint.Namespaces;

            if (rule == null || (string.IsNullOrEmpty(rule.Root) && blueprint.Assemblies.All(a => string.IsNullOrEmpty(a.RootNamespace)))) yield break;

            HashSet<string> skip = new(rule.SkipFolders ?? new List<string>(), System.StringComparer.OrdinalIgnoreCase);

            foreach (string path in project.FilesWithExtension(".cs")) {
                string text = File.ReadAllText(project.FullPath(path));
                Match declared = NamespaceDeclaration.Match(text);
                string expected = Expected(path, blueprint, rule, skip, out bool known);

                if (!known) continue;

                if (!declared.Success) {
                    yield return new DriftFinding("namespaces", rule.Severity, path, $"No namespace, expected {expected}.");
                    continue;
                }

                string actual = declared.Groups[1].Value;
                bool matches = rule.MirrorFolders ? actual == expected : actual == expected || actual.StartsWith(expected + ".");

                if (!matches)
                    yield return new DriftFinding("namespaces", rule.Severity, path, $"Namespace is {actual}, expected {expected}.", LineOf(text, declared.Index));
            }
        }

        /// <summary>The namespace the blueprint expects for a script, or known = false when no rule covers it.</summary>
        public static string Expected(string path, Blueprint blueprint, NamespaceRule rule, ISet<string> skip, out bool known) {
            string folder = path.Substring(0, path.LastIndexOf('/'));
            AssemblyRule assembly = blueprint.Assemblies
                .Where(a => !string.IsNullOrEmpty(a.Path) && !string.IsNullOrEmpty(a.RootNamespace) && (folder == a.Path.TrimEnd('/') || ProjectFiles.IsUnder(folder, a.Path)))
                .OrderByDescending(a => a.Path.Length)
                .FirstOrDefault();

            string root;
            string below;

            if (assembly != null) {
                root = assembly.RootNamespace;
                below = folder.Length > assembly.Path.TrimEnd('/').Length ? folder.Substring(assembly.Path.TrimEnd('/').Length + 1) : "";
            } else {
                root = rule.Root;
                below = folder.Length > "Assets".Length ? folder.Substring("Assets/".Length) : "";
            }

            known = !string.IsNullOrEmpty(root);

            if (!known || !rule.MirrorFolders) return root;

            IEnumerable<string> segments = below.Split('/')
                .Where(segment => segment.Length > 0 && !segment.StartsWith("_") && !skip.Contains(segment))
                .Select(segment => InvalidCharacters.Replace(segment, ""));

            return string.Join(".", new[] { root }.Concat(segments));
        }

        private static int LineOf(string text, int index) => text.Take(index).Count(c => c == '\n') + 1;

    }

}
