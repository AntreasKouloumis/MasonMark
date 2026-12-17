namespace OpusGrade.MasonMark.Editor.Scaffold {

    public enum ScaffoldKind {
        Folder,
        Assembly,
        Package,
        ManualPackage
    }

    /// <summary>One thing the scaffolder will create. Steps for things that already exist are never planned.</summary>
    public readonly struct ScaffoldStep {

        public readonly ScaffoldKind Kind;
        public readonly string Path;
        public readonly string Value;

        public ScaffoldStep(ScaffoldKind kind, string path, string value = null) {
            Kind = kind;
            Path = path;
            Value = value;
        }

        public override string ToString() => Kind switch {
            ScaffoldKind.Folder => $"Create folder {Path}",
            ScaffoldKind.Assembly => $"Create assembly {Path}",
            ScaffoldKind.Package => $"Add package {Path} {Value}",
            _ => $"Add {Path} yourself: {Value}"
        };

    }

}
