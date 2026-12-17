using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>Scripts contain no banned patterns and start with the blueprint's file header. Comment lines are skipped.</summary>
    public sealed class CodeCheck : IDriftRule {

        public string Section => "code";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            Blueprints.CodeRules code = blueprint.Code;

            if (code == null) yield break;

            List<(BannedPattern rule, Regex regex)> banned = code.Banned.Where(b => !string.IsNullOrEmpty(b.Pattern)).Select(b => (b, new Regex(b.Pattern))).ToList();
            string header = string.IsNullOrEmpty(code.FileHeader) ? null : Normalise(code.FileHeader);

            if (banned.Count == 0 && header == null) yield break;

            foreach (string path in project.FilesWithExtension(".cs")) {
                string text = Normalise(File.ReadAllText(project.FullPath(path)));

                if (header != null && !text.StartsWith(header))
                    yield return new DriftFinding("file-header", Severity.Warning, path, "Missing the blueprint's file header.", 1);

                string[] lines = text.Split('\n');

                for (int i = 0; i < lines.Length; i++) {
                    string trimmed = lines[i].TrimStart();

                    if (trimmed.StartsWith("//") || trimmed.StartsWith("*") || trimmed.StartsWith("/*")) continue;

                    foreach ((BannedPattern rule, Regex regex) in banned)
                        if (regex.IsMatch(lines[i])) yield return new DriftFinding(rule.Id, rule.Severity, path, rule.Message ?? $"Matches banned pattern {rule.Pattern}.", i + 1);
                }
            }
        }

        private static string Normalise(string text) => text.Replace("\r\n", "\n").TrimStart('﻿');

    }

}
