using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Drift;
using UnityEditor;
using UnityEngine;

namespace OpusGrade.MasonMark.Editor.CI {

    /// <summary>
    /// Batch mode entry point for build servers:
    /// Unity -batchmode -projectPath . -executeMethod OpusGrade.MasonMark.Editor.CI.MasonMarkCI.Run
    ///   [-masonmarkReport MasonMarkReports/drift-junit.xml] [-masonmarkFailOn error|warning|info|never]
    /// Exit code 0 = no drift at the fail level, 1 = drift, 2 = no or invalid blueprint.
    /// </summary>
    public static class MasonMarkCI {

        public const string DefaultReport = "MasonMarkReports/drift-junit.xml";

        /// <summary>Outcome of one CI run: the exit code and the line to log. Tests read it instead of the console.</summary>
        public readonly struct Result {

            public readonly int ExitCode;
            public readonly string Message;

            public Result(int exitCode, string message) {
                ExitCode = exitCode;
                Message = message;
            }

            public bool IsSetupError => ExitCode == DriftReport.ExitSetup;

        }

        public static void Run() {
            Result result;

            try {
                result = Execute(Environment.GetCommandLineArgs(), Path.GetDirectoryName(Application.dataPath));
            }
            catch (Exception exception) {
                result = new Result(DriftReport.ExitSetup, $"MasonMark: drift check crashed.\n{exception}");
            }

            if (result.IsSetupError) Debug.LogError(result.Message);
            else Debug.Log(result.Message);

            if (Application.isBatchMode) EditorApplication.Exit(result.ExitCode);
        }

        /// <summary>Runs the checks and writes the report. Logs nothing, so tests stay silent.</summary>
        public static Result Execute(string[] args, string projectRoot) {
            string reportPath = Path.Combine(projectRoot, ReadArg(args, "-masonmarkReport") ?? DefaultReport);
            string failText = ReadArg(args, "-masonmarkFailOn") ?? "error";

            if (!DriftReport.TryParseFailOn(failText, out Severity? failOn))
                return new Result(DriftReport.ExitSetup, $"MasonMark: -masonmarkFailOn must be error, warning, info or never, not \"{failText}\".");

            string blueprintPath = Path.Combine(projectRoot, BlueprintLoader.FileName);

            if (!BlueprintLoader.TryLoad(blueprintPath, out Blueprint blueprint, out string loadError))
                return new Result(DriftReport.ExitSetup, $"MasonMark: cannot load {BlueprintLoader.FileName}. {loadError}");

            List<string> problems = BlueprintValidator.Validate(blueprint);

            if (problems.Count > 0)
                return new Result(DriftReport.ExitSetup, $"MasonMark: {BlueprintLoader.FileName} is invalid.\n" + string.Join("\n", problems));

            List<DriftFinding> findings = DriftChecker.Run(blueprint, projectRoot, out long milliseconds);

            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            DriftReport.ToJUnit(findings, milliseconds, failOn).Save(reportPath);

            string counts = string.Join(", ", findings.GroupBy(f => f.Severity).OrderByDescending(g => g.Key).Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}"));
            string summary = findings.Count == 0 ? "no drift" : counts;

            return new Result(DriftReport.ExitCode(findings, failOn), $"MasonMark: {summary} in {milliseconds} ms. Report: {reportPath}\n" + string.Join("\n", findings));
        }

        private static string ReadArg(string[] args, string name) {
            int index = Array.IndexOf(args, name);

            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

    }

}
