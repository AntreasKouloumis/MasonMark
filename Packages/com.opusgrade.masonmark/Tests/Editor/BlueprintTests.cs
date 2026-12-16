using System.Collections.Generic;
using OpusGrade.MasonMark.Editor.Blueprints;
using NUnit.Framework;

namespace OpusGrade.MasonMark.Editor.Tests {

    public sealed class BlueprintTests {

        private const string ValidJson = @"{
  ""schemaVersion"": 1,
  ""meta"": { ""name"": ""Test house style"" },
  ""assemblies"": [
    { ""id"": ""core"", ""name"": ""Game.Core"", ""allowedReferences"": [] },
    { ""id"": ""ui"", ""name"": ""Game.UI"", ""allowedReferences"": [""Game.Core""] }
  ],
  ""naming"": [ { ""id"": ""prefabs"", ""assetType"": ""Prefab"", ""pattern"": ""^PF_[A-Z][A-Za-z0-9]*$"" } ],
  ""code"": { ""banned"": [ { ""id"": ""no-var"", ""pattern"": ""\\bvar\\s"", ""message"": ""Use explicit types."", ""severity"": ""warning"" } ] }
}";

        [Test]
        public void ValidBlueprintParsesWithoutProblems() {
            bool parsed = BlueprintLoader.TryParse(ValidJson, out Blueprint blueprint, out string error);

            Assert.IsTrue(parsed, error);
            Assert.AreEqual("Test house style", blueprint.Meta.Name);
            Assert.IsEmpty(BlueprintValidator.Validate(blueprint));
        }

        [Test]
        public void UnknownFieldFailsWithPosition() {
            bool parsed = BlueprintLoader.TryParse(@"{ ""meta"": { ""name"": ""x"" }, ""folderz"": [] }", out _, out string error);

            Assert.IsFalse(parsed);
            StringAssert.Contains("line 1", error);
        }

        [Test]
        public void UnknownAssemblyReferenceIsReported() {
            BlueprintLoader.TryParse(ValidJson, out Blueprint blueprint, out _);
            blueprint.Assemblies[0].AllowedReferences.Add("Game.Missing");

            List<string> problems = BlueprintValidator.Validate(blueprint);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("Game.Missing", problems[0]);
        }

        [Test]
        public void RoundTripKeepsTheBlueprint() {
            BlueprintLoader.TryParse(ValidJson, out Blueprint blueprint, out _);

            bool reparsed = BlueprintLoader.TryParse(BlueprintLoader.ToJson(blueprint), out Blueprint copy, out string error);

            Assert.IsTrue(reparsed, error);
            Assert.AreEqual(blueprint.Naming[0].Pattern, copy.Naming[0].Pattern);
            Assert.AreEqual(Severity.Warning, copy.Code.Banned[0].Severity);
        }

    }

}
