using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Rpg.Contracts;
using UnityEngine;

namespace Rpg.Tests.EditMode.Architecture
{
    public sealed class AssemblyBoundaryTests
    {
        private static readonly IReadOnlyDictionary<string, ISet<string>> AllowedDependencies =
            new Dictionary<string, ISet<string>>(StringComparer.Ordinal)
            {
                ["Rpg.Contracts"] = new HashSet<string>(StringComparer.Ordinal),
                ["Rpg.Models"] = Set("Rpg.Contracts"),
                ["Rpg.Controllers"] = Set("Rpg.Contracts", "Rpg.Models"),
                ["Rpg.Views"] = Set("Rpg.Contracts"),
                ["Rpg.Adapters"] = Set("Rpg.Contracts"),
                ["Rpg.Infrastructure"] = Set("Rpg.Contracts", "Rpg.Models"),
                ["Rpg.Services"] = Set("Rpg.Contracts", "Rpg.Models", "Rpg.Infrastructure"),
                ["Rpg.Bootstrap"] = Set(
                    "Rpg.Contracts",
                    "Rpg.Models",
                    "Rpg.Controllers",
                    "Rpg.Views",
                    "Rpg.Adapters",
                    "Rpg.Infrastructure",
                    "Rpg.Services")
            };

        private string projectRoot;
        private IReadOnlyDictionary<string, AssemblyDefinition> runtimeDefinitions;

        [OneTimeSetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            runtimeDefinitions = LoadRuntimeAssemblyDefinitions();
        }

        [Test]
        public void RuntimeAssemblyGraph_IsAcyclicAndUsesOnlyAllowedLayerDependencies()
        {
            Assert.That(
                runtimeDefinitions.Keys,
                Is.EquivalentTo(AllowedDependencies.Keys),
                "Every first-party runtime layer must have exactly one target asmdef.");

            IReadOnlyList<string> errors = ValidateGraph(runtimeDefinitions);

            Assert.That(errors, Is.Empty, string.Join(Environment.NewLine, errors));
        }

        [Test]
        public void EveryRuntimeSource_IsOwnedByItsLayerAssembly()
        {
            string scriptsPath = Path.Combine(projectRoot, "Assets", "Scripts");
            var definitionsByDirectory = runtimeDefinitions.Values.ToDictionary(
                definition => Path.GetDirectoryName(definition.Path),
                definition => definition,
                StringComparer.OrdinalIgnoreCase);

            foreach (AssemblyDefinition definition in runtimeDefinitions.Values)
            {
                string layerName = definition.Name.Substring("Rpg.".Length);
                string expectedPath = Path.Combine(scriptsPath, layerName, definition.Name + ".asmdef");
                Assert.That(
                    Path.GetFullPath(definition.Path),
                    Is.EqualTo(Path.GetFullPath(expectedPath)).IgnoreCase,
                    definition.Name + " must stay at its layer root.");
            }

            foreach (string sourcePath in Directory.GetFiles(scriptsPath, "*.cs", SearchOption.AllDirectories))
            {
                AssemblyDefinition owner = FindNearestAssembly(
                    Path.GetDirectoryName(sourcePath),
                    scriptsPath,
                    definitionsByDirectory);
                Assert.That(owner, Is.Not.Null, sourcePath + " would compile into Assembly-CSharp.");

                string relativePath = sourcePath.Substring(scriptsPath.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string layerName = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
                Assert.That(
                    owner.Name,
                    Is.EqualTo("Rpg." + layerName),
                    sourcePath + " is owned by the wrong layer assembly.");
            }
        }

        [TestCase("Rpg.Contracts", "Contracts")]
        [TestCase("Rpg.Models", "Models")]
        [TestCase("Rpg.Controllers", "Controllers")]
        public void PureAssembly_HasNoEngineReferencesAndContainsNoUnityApiTokens(
            string assemblyName,
            string directoryName)
        {
            Assert.That(runtimeDefinitions.ContainsKey(assemblyName), Is.True, assemblyName + ".asmdef was not found.");
            Assert.That(runtimeDefinitions[assemblyName].NoEngineReferences, Is.True);

            string purePath = Path.Combine(projectRoot, "Assets", "Scripts", directoryName);
            string[] forbiddenTokens = { "UnityEngine", "UnityEditor", "MonoBehaviour" };
            foreach (string sourcePath in Directory.GetFiles(purePath, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(sourcePath);
                foreach (string token in forbiddenTokens)
                {
                    Assert.That(source, Does.Not.Contain(token), $"{sourcePath} contains forbidden token {token}.");
                }
            }
        }

        [Test]
        public void SceneIds_AreEngineNeutralValuesFromContracts()
        {
            Assert.That(GameSceneIds.Main.Value, Is.EqualTo("Main"));
            Assert.That(GameSceneIds.Battle.Value, Is.EqualTo("BattleScene"));
            Assert.That(GameSceneIds.Main, Is.Not.EqualTo(GameSceneIds.Battle));
        }

        [Test]
        public void MigrationCompatibilityScaffold_HasBeenRemoved()
        {
            Assert.That(
                Directory.Exists(Path.Combine(projectRoot, "Assets", "Scripts", "Adapters", "Compatibility")),
                Is.False);

            foreach (string sourcePath in Directory.GetFiles(
                         Path.Combine(projectRoot, "Assets", "Scripts"),
                         "*.cs",
                         SearchOption.AllDirectories))
            {
                Assert.That(
                    File.ReadAllText(sourcePath),
                    Does.Not.Contain("LegacyGameSession"),
                    sourcePath + " still references the removed static session bridge.");
            }
        }

        [Test]
        public void RuntimeUiCopy_PreservesEstablishedMenuAndBattleLabels()
        {
            AssertUiCopy("MainMenuView.cs", "\"继续\"");
            AssertUiCopy("PauseMenuView.cs", "\"已暂停\"", "\"继续\"");
            AssertUiCopy("BattleResultView.cs", "\"重试\"", "\"主菜单\"");
        }

        [Test]
        public void BoundaryValidator_RejectsReverseDependency()
        {
            var definitions = new Dictionary<string, AssemblyDefinition>(StringComparer.Ordinal)
            {
                ["Rpg.Contracts"] = Definition("Rpg.Contracts", "Rpg.Controllers"),
                ["Rpg.Controllers"] = Definition("Rpg.Controllers", "Rpg.Contracts")
            };

            IReadOnlyList<string> errors = ValidateGraph(definitions);

            Assert.That(errors.Any(error => error.Contains("Rpg.Contracts -> Rpg.Controllers")), Is.True);
        }

        [Test]
        public void BoundaryValidator_RejectsCycle()
        {
            var definitions = new Dictionary<string, AssemblyDefinition>(StringComparer.Ordinal)
            {
                ["Rpg.Contracts"] = Definition("Rpg.Contracts", "Rpg.Controllers"),
                ["Rpg.Controllers"] = Definition("Rpg.Controllers", "Rpg.Contracts")
            };

            IReadOnlyList<string> errors = ValidateGraph(definitions);

            Assert.That(errors.Any(error => error.StartsWith("Assembly cycle:", StringComparison.Ordinal)), Is.True);
        }

        private IReadOnlyDictionary<string, AssemblyDefinition> LoadRuntimeAssemblyDefinitions()
        {
            string assetsPath = Path.Combine(projectRoot, "Assets");
            var guidToAssembly = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var definitionsByPath = new Dictionary<string, AssemblyDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (string asmdefPath in Directory.GetFiles(assetsPath, "*.asmdef", SearchOption.AllDirectories))
            {
                if (asmdefPath.IndexOf($"{Path.DirectorySeparatorChar}Tests{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                string json = File.ReadAllText(asmdefPath);
                string name = MatchRequired(json, "\\\"name\\\"\\s*:\\s*\\\"(?<value>[^\\\"]+)\\\"", asmdefPath);
                if (!AllowedDependencies.ContainsKey(name))
                {
                    Assert.That(
                        name.StartsWith("Rpg.", StringComparison.Ordinal),
                        Is.False,
                        $"Unexpected first-party runtime assembly: {name} ({asmdefPath})");
                    continue;
                }

                definitionsByPath[asmdefPath] = new AssemblyDefinition(
                    name,
                    asmdefPath,
                    ParseReferences(json),
                    Regex.IsMatch(json, "\\\"noEngineReferences\\\"\\s*:\\s*true", RegexOptions.IgnoreCase));

                string meta = File.ReadAllText(asmdefPath + ".meta");
                string guid = MatchRequired(meta, "^guid:\\s*(?<value>[0-9a-f]{32})$", asmdefPath + ".meta", RegexOptions.Multiline);
                guidToAssembly[guid] = name;
            }

            return definitionsByPath.Values.ToDictionary(
                definition => definition.Name,
                definition => definition.ResolveReferences(guidToAssembly),
                StringComparer.Ordinal);
        }

        private static AssemblyDefinition FindNearestAssembly(
            string directory,
            string scriptsPath,
            IReadOnlyDictionary<string, AssemblyDefinition> definitionsByDirectory)
        {
            string boundary = Path.GetFullPath(scriptsPath);
            string current = Path.GetFullPath(directory);
            while (current.StartsWith(boundary, StringComparison.OrdinalIgnoreCase))
            {
                if (definitionsByDirectory.TryGetValue(current, out AssemblyDefinition definition))
                {
                    return definition;
                }

                DirectoryInfo parent = Directory.GetParent(current);
                if (parent == null)
                {
                    break;
                }

                current = parent.FullName;
            }

            return null;
        }

        private static IReadOnlyList<string> ValidateGraph(IReadOnlyDictionary<string, AssemblyDefinition> definitions)
        {
            var errors = new List<string>();
            foreach (AssemblyDefinition definition in definitions.Values)
            {
                ISet<string> allowed = AllowedDependencies[definition.Name];
                foreach (string dependency in definition.References.Where(AllowedDependencies.ContainsKey))
                {
                    if (!allowed.Contains(dependency))
                    {
                        errors.Add($"Forbidden layer dependency: {definition.Name} -> {dependency}");
                    }
                }

                if (definition.References.Any(reference =>
                        string.Equals(reference, "Assembly-CSharp", StringComparison.OrdinalIgnoreCase)))
                {
                    errors.Add($"Custom assembly must not reference Assembly-CSharp: {definition.Name}");
                }

                foreach (string unresolved in definition.References.Where(reference => reference.StartsWith("GUID:", StringComparison.Ordinal)))
                {
                    errors.Add($"Unresolved assembly GUID reference in {definition.Name}: {unresolved}");
                }
            }

            var state = new Dictionary<string, int>(StringComparer.Ordinal);
            var path = new List<string>();
            foreach (string name in definitions.Keys)
            {
                Visit(name, definitions, state, path, errors);
            }

            return errors;
        }

        private static void Visit(
            string name,
            IReadOnlyDictionary<string, AssemblyDefinition> definitions,
            IDictionary<string, int> state,
            IList<string> path,
            ICollection<string> errors)
        {
            int currentState;
            if (state.TryGetValue(name, out currentState))
            {
                if (currentState == 1)
                {
                    int cycleStart = path.IndexOf(name);
                    errors.Add("Assembly cycle: " + string.Join(" -> ", path.Skip(cycleStart).Concat(new[] { name })));
                }

                return;
            }

            state[name] = 1;
            path.Add(name);
            foreach (string dependency in definitions[name].References.Where(definitions.ContainsKey))
            {
                Visit(dependency, definitions, state, path, errors);
            }

            path.RemoveAt(path.Count - 1);
            state[name] = 2;
        }

        private static AssemblyDefinition Definition(string name, params string[] references)
        {
            return new AssemblyDefinition(name, "synthetic", references, true);
        }

        private void AssertUiCopy(string fileName, params string[] expectedLiterals)
        {
            string path = Path.Combine(projectRoot, "Assets", "Scripts", "Views", "UI", fileName);
            string source = File.ReadAllText(path);
            foreach (string expectedLiteral in expectedLiterals)
            {
                Assert.That(source, Does.Contain(expectedLiteral), $"{fileName} lost UI copy {expectedLiteral}.");
            }
        }

        private static HashSet<string> Set(params string[] values)
        {
            return new HashSet<string>(values, StringComparer.Ordinal);
        }

        private static IReadOnlyList<string> ParseReferences(string json)
        {
            Match references = Regex.Match(
                json,
                "\\\"references\\\"\\s*:\\s*\\[(?<value>.*?)\\]",
                RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (!references.Success)
            {
                return Array.Empty<string>();
            }

            return Regex.Matches(references.Groups["value"].Value, "\\\"(?<value>[^\\\"]+)\\\"")
                .Cast<Match>()
                .Select(match => match.Groups["value"].Value)
                .ToArray();
        }

        private static string MatchRequired(
            string text,
            string pattern,
            string source,
            RegexOptions options = RegexOptions.None)
        {
            Match match = Regex.Match(text, pattern, options);
            Assert.That(match.Success, Is.True, $"Could not parse {source} with {pattern}.");
            return match.Groups["value"].Value;
        }

        private sealed class AssemblyDefinition
        {
            public AssemblyDefinition(string name, string path, IEnumerable<string> references, bool noEngineReferences)
            {
                Name = name;
                Path = path;
                References = references.ToArray();
                NoEngineReferences = noEngineReferences;
            }

            public string Name { get; }
            public string Path { get; }
            public IReadOnlyList<string> References { get; }
            public bool NoEngineReferences { get; }

            public AssemblyDefinition ResolveReferences(IReadOnlyDictionary<string, string> guidToAssembly)
            {
                return new AssemblyDefinition(
                    Name,
                    Path,
                    References.Select(reference => ResolveReference(reference, guidToAssembly)),
                    NoEngineReferences);
            }

            private static string ResolveReference(string reference, IReadOnlyDictionary<string, string> guidToAssembly)
            {
                const string prefix = "GUID:";
                if (!reference.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return reference;
                }

                string guid = reference.Substring(prefix.Length);
                string assemblyName;
                return guidToAssembly.TryGetValue(guid, out assemblyName) ? assemblyName : reference;
            }
        }
    }
}
