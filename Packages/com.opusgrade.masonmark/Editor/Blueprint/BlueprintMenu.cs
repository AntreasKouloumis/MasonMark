using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OpusGrade.MasonMark.Editor.Blueprints {

    internal static class BlueprintMenu {

        private const string MenuRoot = "Tools/MasonMark/";

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        private static string BlueprintPath => Path.Combine(ProjectRoot, BlueprintLoader.FileName);

        [MenuItem(MenuRoot + "Validate Blueprint")]
        private static void ValidateBlueprint() {
            if (!BlueprintLoader.TryLoad(BlueprintPath, out Blueprint blueprint, out string error)) {
                EditorUtility.DisplayDialog("MasonMark", error, "OK");

                return;
            }

            List<string> problems = BlueprintValidator.Validate(blueprint);

            if (problems.Count == 0) {
                Debug.Log($"MasonMark: blueprint '{blueprint.Meta.Name}' is valid.");
                EditorUtility.DisplayDialog("MasonMark", $"Blueprint '{blueprint.Meta.Name}' is valid.", "OK");

                return;
            }

            foreach (string problem in problems)
                Debug.LogWarning($"MasonMark: {problem}");

            EditorUtility.DisplayDialog("MasonMark", $"{problems.Count} problem(s) in the blueprint. See the Console.", "OK");
        }

        [MenuItem(MenuRoot + "Create Empty Blueprint")]
        private static void CreateEmptyBlueprint() {
            if (File.Exists(BlueprintPath) &&
                !EditorUtility.DisplayDialog("MasonMark", $"{BlueprintLoader.FileName} already exists. Overwrite it?", "Overwrite", "Cancel"))
                return;

            Blueprint blueprint = new() { Meta = { Name = PlayerSettings.productName, Author = PlayerSettings.companyName } };
            BlueprintLoader.Save(blueprint, BlueprintPath);
            Debug.Log($"MasonMark: created {BlueprintPath}.");
        }

    }

}
