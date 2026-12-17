using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace OpusGrade.MasonMark.Editor.Scaffold {

    internal static class ScaffoldMenu {

        private const string Title = "MasonMark";

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        [MenuItem("Tools/MasonMark/Scaffold From Blueprint...", false, 20)]
        private static void ScaffoldFromBlueprint() {
            string blueprintPath = Path.Combine(ProjectRoot, BlueprintLoader.FileName);

            if (!File.Exists(blueprintPath)) {
                string source = EditorUtility.OpenFilePanel("Pick the masonmark.json to build this project from", "", "json");
                if (string.IsNullOrEmpty(source)) return;

                File.Copy(source, blueprintPath);
            }

            if (!BlueprintLoader.TryLoad(blueprintPath, out Blueprint blueprint, out string error)) {
                EditorUtility.DisplayDialog(Title, error, "OK");

                return;
            }

            List<string> problems = BlueprintValidator.Validate(blueprint);

            if (problems.Count > 0) {
                EditorUtility.DisplayDialog(Title, $"Fix the blueprint first:\n\n{string.Join("\n", problems)}", "OK");

                return;
            }

            List<ScaffoldStep> steps = Scaffolder.Plan(blueprint, ProjectRoot);

            if (steps.Count == 0) {
                EditorUtility.DisplayDialog(Title, "This project already has everything the blueprint sets up.", "OK");

                return;
            }

            const int shown = 15;
            string list = string.Join("\n", steps.Take(shown).Select(step => step.ToString()));
            if (steps.Count > shown) list += $"\n...and {steps.Count - shown} more";

            if (!EditorUtility.DisplayDialog(Title, $"Set up '{blueprint.Meta.Name}' in this project?\nNothing that exists is changed.\n\n{list}", "Set Up", "Cancel"))
                return;

            int applied = Scaffolder.Apply(steps, ProjectRoot);
            AssetDatabase.Refresh();

            if (steps.Any(step => step.Kind == ScaffoldKind.Package)) Client.Resolve();

            List<ScaffoldStep> manual = steps.Where(step => step.Kind == ScaffoldKind.ManualPackage).ToList();
            string summary = $"MasonMark: set up {applied} item(s) from '{blueprint.Meta.Name}'.";
            if (manual.Count > 0) summary += "\nAdd these packages yourself:\n" + string.Join("\n", manual.Select(step => step.ToString()));

            Debug.Log(summary);
        }

    }

}
