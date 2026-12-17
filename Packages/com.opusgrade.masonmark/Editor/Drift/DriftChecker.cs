using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Drift.Rules;

namespace OpusGrade.MasonMark.Editor.Drift {

    /// <summary>Runs every drift check against a project and returns the findings, errors first.</summary>
    public static class DriftChecker {

        public static readonly IReadOnlyList<IDriftRule> Checks = new IDriftRule[] {
            new FolderCheck(),
            new AssemblyCheck(),
            new NamespaceCheck(),
            new NamingCheck(),
            new CodeCheck(),
            new PackageCheck()
        };

        public static List<DriftFinding> Run(Blueprint blueprint, string projectRoot, out long milliseconds) {
            Stopwatch timer = Stopwatch.StartNew();
            ProjectFiles project = new(projectRoot, blueprint.Exceptions);
            List<DriftFinding> findings = new();

            foreach (IDriftRule check in Checks)
                findings.AddRange(check.Check(blueprint, project));

            milliseconds = timer.ElapsedMilliseconds;

            return findings
                .OrderByDescending(finding => finding.Severity)
                .ThenBy(finding => finding.AssetPath, System.StringComparer.Ordinal)
                .ThenBy(finding => finding.Line)
                .ToList();
        }

    }

}
