using System.Collections.Generic;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>Required folders exist.</summary>
    public sealed class FolderCheck : IDriftRule {

        public string Section => "folders";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            foreach (FolderRule rule in blueprint.Folders) {
                if (!rule.Required || string.IsNullOrEmpty(rule.Path) || project.DirectoryExists(rule.Path)) continue;

                string role = string.IsNullOrEmpty(rule.Role) ? "" : $" ({rule.Role})";
                yield return new DriftFinding(rule.Id, rule.Severity, rule.Path, $"Required folder is missing{role}.");
            }
        }

    }

}
