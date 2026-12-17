using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift {

    /// <summary>One place where the project does not match the blueprint.</summary>
    public readonly struct DriftFinding {

        public readonly string RuleId;
        public readonly Severity Severity;
        public readonly string AssetPath;
        public readonly int Line;
        public readonly string Message;

        public DriftFinding(string ruleId, Severity severity, string assetPath, string message, int line = 0) {
            RuleId = ruleId;
            Severity = severity;
            AssetPath = assetPath;
            Line = line;
            Message = message;
        }

        public string Location => Line > 0 ? $"{AssetPath}:{Line}" : AssetPath;

        public override string ToString() => $"[{Severity}] {RuleId}: {Location}: {Message}";

    }

}
