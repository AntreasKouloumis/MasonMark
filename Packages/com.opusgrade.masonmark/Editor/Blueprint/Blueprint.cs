using System;
using System.Collections.Generic;

namespace OpusGrade.MasonMark.Editor.Blueprints {

    /// <summary>
    /// A studio's house style, loaded from masonmark.json.
    /// The package reads every section; the skills also read <see cref="Architecture"/>.
    /// </summary>
    [Serializable]
    public sealed class Blueprint {

        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion = CurrentSchemaVersion;
        public BlueprintMeta Meta = new();
        public List<FolderRule> Folders = new();
        public List<AssemblyRule> Assemblies = new();
        public NamespaceRule Namespaces = new();
        public List<NamingRule> Naming = new();
        public CodeRules Code = new();
        public List<PackageRule> Packages = new();
        public List<string> Architecture = new();
        public List<string> Exceptions = new();

    }

    public enum Severity { Info = 0, Warning = 1, Error = 2 }

    [Serializable]
    public sealed class BlueprintMeta {

        public string Name;
        public string Author;
        public string Version = "1.0.0";
        public string MinUnityVersion = "6000.0";
        public string RenderPipeline;

    }

    [Serializable]
    public sealed class FolderRule {

        public string Id;
        public string Path;
        public string Role;
        public bool Required = true;
        public Severity Severity = Severity.Warning;

    }

    [Serializable]
    public sealed class AssemblyRule {

        public string Id;
        public string Name;
        public string Path;
        public string RootNamespace;
        public bool EditorOnly;
        public List<string> AllowedReferences = new();
        public Severity Severity = Severity.Error;

    }

    [Serializable]
    public sealed class NamespaceRule {

        public string Root;
        public bool MirrorFolders = true;
        public List<string> SkipFolders = new();
        public Severity Severity = Severity.Warning;

    }

    [Serializable]
    public sealed class NamingRule {

        public string Id;
        public string AssetType;
        public string Folder;
        public string Pattern;
        public Severity Severity = Severity.Warning;

    }

    [Serializable]
    public sealed class CodeRules {

        public List<BannedPattern> Banned = new();
        public string FileHeader;
        public string EditorConfig = ".editorconfig";

    }

    [Serializable]
    public sealed class BannedPattern {

        public string Id;
        public string Pattern;
        public string Message;
        public Severity Severity = Severity.Warning;

    }

    [Serializable]
    public sealed class PackageRule {

        public string Id;
        public string Name;
        public string Version;
        public bool Banned;
        public Severity Severity = Severity.Warning;

    }

}
