using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Drift;
using OpusGrade.MasonMark.Editor.Drift.Rules;

namespace OpusGrade.MasonMark.Editor.Tests {

    public sealed class DriftTests {

        private string _root;

        [SetUp]
        public void CreateProject() {
            _root = Path.Combine(Path.GetTempPath(), "MasonMarkDrift_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "Assets", "_Game", "Scripts", "Core"));
            Directory.CreateDirectory(Path.Combine(_root, "Packages"));
            Write("Packages/manifest.json", "{ \"dependencies\": { \"com.cysharp.unitask\": \"https://github.com/Cysharp/UniTask.git#2.5.11\", \"com.bad.package\": \"1.0.0\" } }");
            Write("Assets/_Game/Scripts/Core/Player.cs", "namespace Game.Core {\n    public class Player {\n        void Start() { var speed = 1; }\n    }\n}\n");
            Write("Assets/_Game/Scripts/Core/Enemy.cs", "namespace Game.Wrong {\n    public class Enemy { }\n}\n");
            Write("Assets/_Game/Scripts/Core/Game.Core.asmdef", "{ \"name\": \"Game.Core\", \"rootNamespace\": \"Game.Core\", \"references\": [\"Unity.TextMeshPro\", \"Some.Plugin\"] }");
            Write("Assets/Plugins/Thing.cs", "public class Thing { void A() { var x = 1; } }\n");
        }

        [TearDown]
        public void DeleteProject() => Directory.Delete(_root, true);

        private void Write(string path, string text) {
            string full = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, text);
        }

        private static Blueprint MakeBlueprint() => new() {
            Folders = { new FolderRule { Id = "prefabs", Path = "Assets/_Game/Prefabs", Required = true } },
            Assemblies = { new AssemblyRule { Id = "core", Name = "Game.Core", Path = "Assets/_Game/Scripts/Core", RootNamespace = "Game.Core" } },
            Namespaces = new NamespaceRule { Root = "Game", MirrorFolders = true, SkipFolders = { "Scripts" } },
            Code = new Blueprints.CodeRules { Banned = { new BannedPattern { Id = "no-var", Pattern = @"\bvar\s", Message = "Use explicit types." } } },
            Packages = {
                new PackageRule { Id = "unitask", Name = "com.cysharp.unitask", Version = ">=2.5.0" },
                new PackageRule { Id = "bad", Name = "com.bad.package", Banned = true }
            },
            Exceptions = { "Assets/Plugins/**" }
        };

        private List<DriftFinding> Run() => DriftChecker.Run(MakeBlueprint(), _root, out long _);

        [Test]
        public void MissingRequiredFolderIsReported() =>
            Assert.IsTrue(Run().Any(f => f.RuleId == "prefabs" && f.AssetPath == "Assets/_Game/Prefabs"));

        [Test]
        public void NamespaceMustMirrorFolders() {
            List<DriftFinding> findings = Run().Where(f => f.RuleId == "namespaces").ToList();

            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Game.Wrong", findings[0].Message);
            Assert.AreEqual("Assets/_Game/Scripts/Core/Enemy.cs", findings[0].AssetPath);
        }

        [Test]
        public void BannedPatternReportsLineAndSkipsExceptions() {
            List<DriftFinding> findings = Run().Where(f => f.RuleId == "no-var").ToList();

            Assert.AreEqual(1, findings.Count);
            Assert.AreEqual(3, findings[0].Line);
            Assert.AreEqual("Assets/_Game/Scripts/Core/Player.cs", findings[0].AssetPath);
        }

        [Test]
        public void AssemblyReferenceOutsideAllowListIsReported() {
            List<DriftFinding> findings = Run().Where(f => f.RuleId == "core").ToList();

            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Some.Plugin", findings[0].Message);
        }

        [Test]
        public void BannedPackageIsReportedAndGitVersionIsRead() {
            List<DriftFinding> findings = Run();

            Assert.IsTrue(findings.Any(f => f.RuleId == "bad"));
            Assert.IsFalse(findings.Any(f => f.RuleId == "unitask"));
            Assert.IsFalse(PackageCheck.Satisfies("https://github.com/Cysharp/UniTask.git#2.4.0", ">=2.5.0", out string _));
        }

        [Test]
        public void GlobsMatchAcrossFolders() {
            Assert.IsTrue(ProjectFiles.GlobToRegex("Assets/Plugins/**").IsMatch("Assets/Plugins/A/B/C.cs"));
            Assert.IsFalse(ProjectFiles.GlobToRegex("Assets/*.cs").IsMatch("Assets/A/B.cs"));
        }

    }

}
