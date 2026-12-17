using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>
    /// Packages/manifest.json has the required packages, none of the banned ones, and versions that meet the rule.
    /// Versions are read from registry versions and from git URLs ending in #1.2.3 or #v1.2.3; other git references are not compared.
    /// </summary>
    public sealed class PackageCheck : IDriftRule {

        private const string ManifestPath = "Packages/manifest.json";
        private static readonly Regex VersionNumber = new(@"v?(\d+(?:\.\d+){0,3})");

        public string Section => "packages";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            if (blueprint.Packages.Count == 0) yield break;

            JObject dependencies = ReadDependencies(project);

            if (dependencies == null) {
                yield return new DriftFinding("packages", Severity.Error, ManifestPath, "Packages/manifest.json is missing or unreadable.");
                yield break;
            }

            foreach (PackageRule rule in blueprint.Packages) {
                if (string.IsNullOrEmpty(rule.Name)) continue;

                string installed = (string)dependencies[rule.Name];

                if (rule.Banned) {
                    if (installed != null) yield return new DriftFinding(rule.Id, rule.Severity, ManifestPath, $"{rule.Name} is banned by the blueprint.");
                    continue;
                }

                if (installed == null) {
                    yield return new DriftFinding(rule.Id, rule.Severity, ManifestPath, $"{rule.Name} is missing.");
                    continue;
                }

                if (!string.IsNullOrEmpty(rule.Version) && !Satisfies(installed, rule.Version, out string found))
                    yield return new DriftFinding(rule.Id, rule.Severity, ManifestPath, $"{rule.Name} is {found}, expected {rule.Version}.");
            }
        }

        /// <summary>True when the installed version meets ">=1.2", "1.2.3" or similar, or when it cannot be read.</summary>
        public static bool Satisfies(string installed, string constraint, out string found) {
            string reference = installed.Contains("#") ? installed.Substring(installed.LastIndexOf('#') + 1) : installed;
            Match have = VersionNumber.Match(reference);
            Match want = VersionNumber.Match(constraint);
            found = have.Success ? have.Groups[1].Value : installed;

            if (!have.Success || !want.Success) return true;
            if (installed.Contains("://") && !installed.Contains("#")) return true;

            Version haveVersion = Parse(have.Groups[1].Value);
            Version wantVersion = Parse(want.Groups[1].Value);
            string op = constraint.TrimStart().StartsWith(">=") ? ">=" : constraint.TrimStart().StartsWith(">") ? ">" : "=";

            return op switch {
                ">=" => haveVersion >= wantVersion,
                ">" => haveVersion > wantVersion,
                _ => haveVersion == wantVersion
            };
        }

        private static Version Parse(string text) {
            string[] parts = text.Split('.');

            return new Version(int.Parse(parts[0]), parts.Length > 1 ? int.Parse(parts[1]) : 0, parts.Length > 2 ? int.Parse(parts[2]) : 0);
        }

        private static JObject ReadDependencies(ProjectFiles project) {
            string path = project.FullPath(ManifestPath);

            try {
                return File.Exists(path) ? JObject.Parse(File.ReadAllText(path))["dependencies"] as JObject : null;
            } catch {
                return null;
            }
        }

    }

}
