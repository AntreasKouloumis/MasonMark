using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using OpusGrade.MasonMark.Editor.Blueprints;
using OpusGrade.MasonMark.Editor.CI;

namespace OpusGrade.MasonMark.Editor.Tests {

    public sealed class CITests {

        private const string Report = "Reports/drift.xml";

        private string _root;

        [SetUp]
        public void CreateProject() {
            _root = Path.Combine(Path.GetTempPath(), "MasonMarkCI_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(_root, "Assets"));
        }

        [TearDown]
        public void DeleteProject() => Directory.Delete(_root, true);

        private void SaveBlueprint(bool withMissingFolder) {
            Blueprint blueprint = new() { Meta = new BlueprintMeta { Name = "CI test" } };
            if (withMissingFolder) blueprint.Folders.Add(new FolderRule { Id = "prefabs", Path = "Assets/Prefabs", Severity = Severity.Warning });
            BlueprintLoader.Save(blueprint, Path.Combine(_root, BlueprintLoader.FileName));
        }

        private int Execute(params string[] extra) => Run(extra).ExitCode;

        private MasonMarkCI.Result Run(params string[] extra) =>
            MasonMarkCI.Execute(new[] { "Unity", "-batchmode", "-masonmarkReport", Report }.Concat(extra).ToArray(), _root);

        private XDocument ReadReport() => XDocument.Load(Path.Combine(_root, Report));

        [Test]
        public void CleanProjectPassesWithOnePassingCase() {
            SaveBlueprint(withMissingFolder: false);

            Assert.AreEqual(DriftReport.ExitPass, Execute());
            Assert.AreEqual(1, ReadReport().Descendants("testcase").Count());
            Assert.IsEmpty(ReadReport().Descendants("failure"));
        }

        [Test]
        public void WarningPassesByDefaultButIsInTheReport() {
            SaveBlueprint(withMissingFolder: true);

            Assert.AreEqual(DriftReport.ExitPass, Execute());
            XElement testCase = ReadReport().Descendants("testcase").Single();
            Assert.AreEqual("Assets/Prefabs", testCase.Attribute("name")!.Value);
            Assert.IsNotNull(testCase.Element("system-out"));
        }

        [Test]
        public void WarningFailsWhenFailOnWarning() {
            SaveBlueprint(withMissingFolder: true);

            Assert.AreEqual(DriftReport.ExitDrift, Execute("-masonmarkFailOn", "warning"));
            Assert.AreEqual("1", ReadReport().Root!.Attribute("failures")!.Value);
            Assert.AreEqual("warning", ReadReport().Descendants("failure").Single().Attribute("type")!.Value);
        }

        [Test]
        public void MissingBlueprintIsASetupError() {
            MasonMarkCI.Result result = Run();

            Assert.AreEqual(DriftReport.ExitSetup, result.ExitCode);
            StringAssert.Contains("cannot load masonmark.json", result.Message);
        }

        [Test]
        public void UnknownFailLevelIsASetupError() {
            SaveBlueprint(withMissingFolder: false);
            MasonMarkCI.Result result = Run("-masonmarkFailOn", "sometimes");

            Assert.AreEqual(DriftReport.ExitSetup, result.ExitCode);
            StringAssert.Contains("masonmarkFailOn", result.Message);
        }

    }

}
