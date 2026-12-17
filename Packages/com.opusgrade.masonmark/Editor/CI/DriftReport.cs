using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Drift;

namespace OpusGrade.MasonMark.Editor.CI {

    /// <summary>Turns drift findings into a JUnit XML report and an exit code for build servers.</summary>
    public static class DriftReport {

        public const int ExitPass = 0;
        public const int ExitDrift = 1;
        public const int ExitSetup = 2;

        /// <summary>True when a finding at this severity should fail the build. A null fail level never fails.</summary>
        public static bool Fails(Severity severity, Severity? failOn) => failOn.HasValue && severity >= failOn.Value;

        public static int ExitCode(IEnumerable<DriftFinding> findings, Severity? failOn) =>
            findings.Any(finding => Fails(finding.Severity, failOn)) ? ExitDrift : ExitPass;

        /// <summary>One test case per finding, so CI shows each drift on its own line. A clean project gets one passing case.</summary>
        public static XDocument ToJUnit(IReadOnlyList<DriftFinding> findings, long milliseconds, Severity? failOn) {
            string seconds = (milliseconds / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
            int failures = findings.Count(finding => Fails(finding.Severity, failOn));

            XElement suite = new("testsuite",
                new XAttribute("name", "MasonMark drift"),
                new XAttribute("tests", findings.Count == 0 ? 1 : findings.Count),
                new XAttribute("failures", failures),
                new XAttribute("errors", 0),
                new XAttribute("time", seconds));

            if (findings.Count == 0)
                suite.Add(new XElement("testcase", new XAttribute("classname", "MasonMark"), new XAttribute("name", "No drift"), new XAttribute("time", seconds)));

            foreach (DriftFinding finding in findings) {
                XElement testCase = new("testcase",
                    new XAttribute("classname", $"MasonMark.{finding.RuleId}"),
                    new XAttribute("name", finding.Location),
                    new XAttribute("time", "0"));

                if (Fails(finding.Severity, failOn))
                    testCase.Add(new XElement("failure",
                        new XAttribute("type", finding.Severity.ToString().ToLowerInvariant()),
                        new XAttribute("message", finding.Message),
                        finding.ToString()));
                else
                    testCase.Add(new XElement("system-out", finding.ToString()));

                suite.Add(testCase);
            }

            return new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("testsuites",
                    new XAttribute("name", "MasonMark"),
                    new XAttribute("tests", suite.Attribute("tests")!.Value),
                    new XAttribute("failures", failures),
                    new XAttribute("time", seconds),
                    suite));
        }

        /// <summary>Reads "error", "warning", "info" or "never". Anything else gives false.</summary>
        public static bool TryParseFailOn(string text, out Severity? failOn) {
            failOn = null;

            switch (text?.Trim().ToLowerInvariant()) {
                case "error": failOn = Severity.Error; return true;
                case "warning": failOn = Severity.Warning; return true;
                case "info": failOn = Severity.Info; return true;
                case "never": return true;
                default: return false;
            }
        }

    }

}
