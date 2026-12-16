using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift {

    /// <summary>One place where the project does not match the blueprint.</summary>
    public readonly struct DriftFinding {

        public readonly string RuleId;
        public readonly Severity Severity;
        public readonly string AssetPath;
        public readonly string Message;

        public DriftFinding(string ruleId, Severity severity, string assetPath, string message) {
            RuleId = ruleId;
            Severity = severity;
            AssetPath = assetPath;
            Message = message;
        }

        public override string ToString() => $"[{Severity}] {RuleId}: {AssetPath}: {Message}";

    }

}
