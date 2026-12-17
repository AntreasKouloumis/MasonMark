using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift.Rules {

    /// <summary>Asset names of a type, inside a folder, match the rule's pattern.</summary>
    public sealed class NamingCheck : IDriftRule {

        private static readonly Dictionary<string, string[]> Extensions = new(System.StringComparer.OrdinalIgnoreCase) {
            { "Prefab", new[] { ".prefab" } },
            { "Scene", new[] { ".unity" } },
            { "Material", new[] { ".mat" } },
            { "ScriptableObject", new[] { ".asset" } },
            { "Asset", new[] { ".asset" } },
            { "Script", new[] { ".cs" } },
            { "Texture", new[] { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr" } },
            { "Sprite", new[] { ".png", ".psd" } },
            { "Model", new[] { ".fbx", ".obj", ".blend" } },
            { "AnimationClip", new[] { ".anim" } },
            { "AnimatorController", new[] { ".controller" } },
            { "Shader", new[] { ".shader", ".shadergraph" } },
            { "Audio", new[] { ".wav", ".mp3", ".ogg" } },
            { "Font", new[] { ".ttf", ".otf" } }
        };

        public string Section => "naming";

        public IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project) {
            foreach (NamingRule rule in blueprint.Naming) {
                if (string.IsNullOrEmpty(rule.Pattern) || !Extensions.TryGetValue(rule.AssetType ?? "", out string[] extensions)) continue;

                Regex pattern = new(rule.Pattern);
                string where = string.IsNullOrEmpty(rule.Folder) ? "" : $" in {rule.Folder}";

                foreach (string path in project.FilesWithExtension(extensions).Where(path => ProjectFiles.IsUnder(path, rule.Folder))) {
                    string name = Path.GetFileNameWithoutExtension(path);

                    if (!pattern.IsMatch(name))
                        yield return new DriftFinding(rule.Id, rule.Severity, path, $"{rule.AssetType} name '{name}' does not match {rule.Pattern}{where}.");
                }
            }
        }

    }

}
