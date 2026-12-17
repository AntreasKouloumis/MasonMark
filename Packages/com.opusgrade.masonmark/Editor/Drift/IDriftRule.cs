using System.Collections.Generic;
using OpusGrade.MasonMark.Editor.Blueprints;

namespace OpusGrade.MasonMark.Editor.Drift {

    /// <summary>
    /// A deterministic check of the project against one blueprint section.
    /// Rules never call an AI: the same project and blueprint always give the same findings.
    /// </summary>
    public interface IDriftRule {

        string Section { get; }

        IEnumerable<DriftFinding> Check(Blueprint blueprint, ProjectFiles project);

    }

}
