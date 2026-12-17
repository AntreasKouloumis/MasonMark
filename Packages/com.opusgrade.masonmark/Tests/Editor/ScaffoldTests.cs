using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.Scaffold;

namespace OpusGrade.MasonMark.Editor.Tests {

    public sealed class ScaffoldTests {

        private const string CorePath = "Assets/_Game/Scripts/Core";

        private string _root;

        [SetUp]
        public void CreateProject() {
            _root = Path.Combine(Path.GetTempPath(), "MasonMarkScaffold_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "Assets"));
            Write("Packages/manifest.json", "{ \"dependencies\": { \"com.unity.ugui\": \"2.0.0\" } }");
        }

        [TearDown]
        public void DeleteProject() => Directory.Delete(_root, true);

        private void Write(string path, string text) {
            string full = Path.Combine(_root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, text);
        }

        private string Read(string path) => File.ReadAllText(Path.Combine(_root, path));

        private static Blueprint MakeBlueprint() => new() {
            Meta = new BlueprintMeta { Name = "Scaffold test" },
            Folders = { new FolderRule { Id = "prefabs", Path = "Assets/_Game/Prefabs" } },
            Assemblies = {
                new AssemblyRule { Id = "core", Name = "Game.Core", Path = CorePath, RootNamespace = "Game.Core", AllowedReferences = { "Game.Shared", "Unity.TextMeshPro" } },
                new AssemblyRule { Id = "shared", Name = "Game.Shared", Path = "Assets/_Game/Scripts/Shared", RootNamespace = "Game.Shared" },
                new AssemblyRule { Id = "tools", Name = "Game.Tools", Path = "Assets/_Game/Editor", RootNamespace = "Game.Tools", EditorOnly = true }
            },
            Packages = {
                new PackageRule { Id = "ugui", Name = "com.unity.ugui", Version = ">=2.0.0" },
                new PackageRule { Id = "input", Name = "com.unity.inputsystem", Version = ">=1.11.0" },
                new PackageRule { Id = "unitask", Name = "com.cysharp.unitask", Version = "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.11" },
                new PackageRule { Id = "thirdparty", Name = "com.example.thing", Version = ">=1.0.0" },
                new PackageRule { Id = "banned", Name = "com.example.banned", Banned = true }
            }
        };

        private List<ScaffoldStep> Plan() => Scaffolder.Plan(MakeBlueprint(), _root);

        [Test]
        public void PlansEachMissingFolderAndAssemblyOnce() {
            List<ScaffoldStep> steps = Plan();

            CollectionAssert.AreEquivalent(
                new[] { "Assets/_Game/Prefabs", CorePath, "Assets/_Game/Scripts/Shared", "Assets/_Game/Editor" },
                steps.Where(s => s.Kind == ScaffoldKind.Folder).Select(s => s.Path).ToArray());
            Assert.AreEqual(3, steps.Count(s => s.Kind == ScaffoldKind.Assembly));
        }

        [Test]
        public void AssemblyGetsBlueprintReferencesAndEditorPlatform() {
            Scaffolder.Apply(Plan(), _root);

            JObject core = JObject.Parse(Read($"{CorePath}/Game.Core.asmdef"));
            JObject tools = JObject.Parse(Read("Assets/_Game/Editor/Game.Tools.asmdef"));

            Assert.AreEqual("Game.Core", (string)core["name"]);
            Assert.AreEqual("Game.Core", (string)core["rootNamespace"]);
            CollectionAssert.AreEqual(new[] { "Game.Shared" }, core["references"]!.Values<string>().ToArray());
            CollectionAssert.IsEmpty(core["includePlatforms"]!);
            CollectionAssert.AreEqual(new[] { "Editor" }, tools["includePlatforms"]!.Values<string>().ToArray());
        }

        [Test]
        public void ExistingAssemblyIsLeftAlone() {
            Write($"{CorePath}/Mine.asmdef", "{ \"name\": \"Mine\" }");

            List<ScaffoldStep> steps = Plan();
            Scaffolder.Apply(steps, _root);

            Assert.IsFalse(steps.Any(s => s.Path.StartsWith(CorePath + "/")));
            Assert.AreEqual("{ \"name\": \"Mine\" }", Read($"{CorePath}/Mine.asmdef"));
            Assert.IsFalse(File.Exists(Path.Combine(_root, CorePath, "Game.Core.asmdef")));
        }

        [Test]
        public void PackagesAddOnlyWhenTheSourceIsKnown() {
            List<ScaffoldStep> steps = Plan();
            Scaffolder.Apply(steps, _root);

            JObject dependencies = (JObject)JObject.Parse(Read("Packages/manifest.json"))["dependencies"];

            Assert.AreEqual("2.0.0", (string)dependencies!["com.unity.ugui"]);
            Assert.AreEqual("1.11.0", (string)dependencies["com.unity.inputsystem"]);
            StringAssert.StartsWith("https://github.com/Cysharp/UniTask.git", (string)dependencies["com.cysharp.unitask"]);
            Assert.IsNull(dependencies["com.example.thing"]);
            Assert.IsNull(dependencies["com.example.banned"]);
            Assert.AreEqual("com.example.thing", steps.Single(s => s.Kind == ScaffoldKind.ManualPackage).Path);
        }

        [Test]
        public void SecondRunPlansNothingNew() {
            Scaffolder.Apply(Plan(), _root);

            Assert.IsTrue(Plan().All(s => s.Kind == ScaffoldKind.ManualPackage));
        }

    }

}
