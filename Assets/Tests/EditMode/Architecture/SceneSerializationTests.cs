using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Rpg.Tests.EditMode.Architecture
{
    public sealed class SceneSerializationTests
    {
        private static readonly IReadOnlyDictionary<long, ScriptBinding> BattleBindings =
            new Dictionary<long, ScriptBinding>
            {
                [132547102] = Binding(
                    "Assets/Scripts/Bootstrap/Enemy/Enemy.cs",
                    "f63d3aa3b120d4345bfd249218751e05",
                    "maxHealth: 200",
                    "healthBar: {fileID: 1104153763}",
                    "disableColliderOnDeath: 1"),
                [132547105] = Binding(
                    "Assets/Scripts/Bootstrap/Enemy/EnemyStateMachine.cs",
                    "72a7504cf8b25c74094e4eebbaece3af",
                    "patrolRadius: 8",
                    "detectionRange: 10",
                    "attackRange: 2",
                    "loseTargetRange: 15",
                    "maxChaseDistance: 20",
                    "attackInterval: 1.2",
                    "damageDelay: 0.3"),
                [132547106] = Binding(
                    "Assets/Scripts/Views/Animation/EnemyAnimationController.cs",
                    "d218f17026d966f409c18104f05fedf9",
                    "attackDuration: 0.8",
                    "hitDuration: 0.6",
                    "crossFadeTime: 0.1"),
                [955421570] = Binding(
                    "Assets/Scripts/Views/World/EnemyBarItem.cs",
                    "7f1b27e0d9b69474ab07a8d8459e1d1a",
                    "offset: {x: 0, y: 2.2, z: 0}"),
                [1104153763] = Binding(
                    "Assets/Scripts/Views/UI/HealthBar.cs",
                    "e3a2a2e5ca857644abd4a506af14dc27",
                    "healthSlider: {fileID: 955421569}",
                    "lookAtCamera: 1",
                    "hideWhenDead: 1"),
                [1243029188] = Binding(
                    "Assets/Scripts/Adapters/Player/WeaponHitBoxDamage.cs",
                    "5252de6f55321bf4aab1a4beaf100267",
                    "damage: 20",
                    "m_Bits: 8"),
                [1571742561] = Binding(
                    "Assets/Scripts/Bootstrap/Player/PlayerController.cs",
                    "77b6cd0b8791e214db115ee84cbba30e",
                    "_moveSpeed: 10",
                    "_jumpSpeed: 10",
                    "_turnSpeed: 720",
                    "_acceleeration: 25",
                    "_deceleration: 30"),
                [1571742569] = Binding(
                    "Assets/Scripts/Bootstrap/Player/PlayerAttackDamage.cs",
                    "e74b54173c1050a4eaacc8d213baaf54",
                    "attackDuration: 0.8",
                    "damageTime: 0.1",
                    "damageActiveTime: 0.3"),
                [1571742573] = Binding(
                    "Assets/Scripts/Bootstrap/Player/PlayerHealth.cs",
                    "4f29717e1aceb8a4b97d8ea65c92a9b2",
                    "maxHealth: 300",
                    "healthBar: {fileID: 1794384075}"),
                [1571742574] = Binding(
                    "Assets/Scripts/Views/Animation/CharacterAnimationController.cs",
                    "4eaf16e1e884a934d9371c39a497bfcb",
                    "jumpState: JumpFull_Normal_RM_SwordAndShield",
                    "jumpDuration: 0.8",
                    "attackDuration: 0.8",
                    "hitDuration: 0.6",
                    "crossFadeTime: 0.1"),
                [1794384075] = Binding(
                    "Assets/Scripts/Views/UI/HealthBar.cs",
                    "e3a2a2e5ca857644abd4a506af14dc27",
                    "healthSlider: {fileID: 289963938}",
                    "lookAtCamera: 1",
                    "hideWhenDead: 1")
            };

        private string projectRoot;
        private string battleScene;

        [SetUp]
        public void SetUp()
        {
            projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            battleScene = ReadProjectFile("Assets/Scenes/BattleScene.unity");
        }

        [Test]
        public void BuildSettings_KeepMainBeforeBattle()
        {
            string buildSettings = ReadProjectFile("ProjectSettings/EditorBuildSettings.asset");
            MatchCollection scenes = Regex.Matches(
                buildSettings,
                "- enabled: 1\\s+path: (?<path>Assets/Scenes/[^\\r\\n]+)\\s+guid: (?<guid>[0-9a-f]{32})");

            Assert.That(scenes.Cast<Match>().Select(match => match.Groups["path"].Value), Is.EqualTo(new[]
            {
                "Assets/Scenes/Main.unity",
                "Assets/Scenes/BattleScene.unity"
            }));
            Assert.That(scenes[0].Groups["guid"].Value, Is.EqualTo("45f1b96d3a7c4edaa173346c5bd6a101"));
            Assert.That(scenes[1].Groups["guid"].Value, Is.EqualTo("17d7363a736834942b54e89aeaad144a"));
        }

        [Test]
        public void BattleScene_KeepsFirstPartyScriptGuidsAndInspectorValues()
        {
            foreach (KeyValuePair<long, ScriptBinding> entry in BattleBindings)
            {
                string block = GetYamlObjectBlock(battleScene, 114, entry.Key);
                ScriptBinding binding = entry.Value;
                Assert.That(
                    block,
                    Does.Contain($"m_Script: {{fileID: 11500000, guid: {binding.Guid}, type: 3}}"),
                    $"MonoBehaviour {entry.Key} changed its script binding.");

                string meta = ReadProjectFile(binding.ScriptPath + ".meta");
                Assert.That(meta, Does.Match($"(?m)^guid: {binding.Guid}$"), $"{binding.ScriptPath}.meta changed GUID.");
                foreach (string expectedLine in binding.ExpectedLines)
                {
                    Assert.That(block, Does.Contain(expectedLine), $"MonoBehaviour {entry.Key} lost '{expectedLine}'.");
                }
            }
        }

        [Test]
        public void BattleScene_EnemyHealthCanvasHasRenderableScale()
        {
            string canvasTransform = GetYamlObjectBlock(battleScene, 224, 1104153762);

            Assert.That(
                canvasTransform,
                Does.Contain("m_LocalScale: {x: 0.1, y: 0.1, z: 0.1}"),
                "The Enemy health Canvas must not have zero scale.");
        }

        [Test]
        public void BattleScene_KeepsThirdPartyPrefabOverrides()
        {
            string playerPrefab = GetYamlObjectBlock(battleScene, 1001, 409998176);
            Assert.That(playerPrefab, Does.Contain("m_SourcePrefab: {fileID: 100100000, guid: 2dfbb63c9cdf7504faf4ff26b0581598, type: 3}"));
            Assert.That(playerPrefab, Does.Contain("propertyPath: m_Name\n      value: MaleCharacterPBR"));
            Assert.That(playerPrefab, Does.Contain("guid: a6084d28e9abe97438d9ba931d011d52, type: 2}"));
            Assert.That(playerPrefab, Does.Contain("m_RemovedComponents: []"));
            foreach (long componentId in new long[] { 1571742561, 1571742562, 1571742563, 1571742569, 1571742573, 1571742574, 1243029184, 1243029188 })
            {
                Assert.That(playerPrefab, Does.Contain($"addedObject: {{fileID: {componentId}}}"));
            }

            string enemyPrefab = GetYamlObjectBlock(battleScene, 1001, 700867388);
            Assert.That(enemyPrefab, Does.Contain("m_SourcePrefab: {fileID: 100100000, guid: 257c304c754d3b247a51ef5bea7a90d0, type: 3}"));
            Assert.That(enemyPrefab, Does.Contain("propertyPath: m_TagString\n      value: Enemy"));
            Assert.That(enemyPrefab, Does.Contain("guid: 0931737313528ca44be6216c31518739, type: 2}"));
            Assert.That(enemyPrefab, Does.Contain("m_RemovedComponents: []"));
            Assert.That(Regex.Matches(enemyPrefab, "propertyPath: m_Layer\\s+value: 3").Count, Is.EqualTo(60));
            foreach (long componentId in new long[] { 132547094, 132547095, 132547102, 132547104, 132547105, 132547106 })
            {
                Assert.That(enemyPrefab, Does.Contain($"addedObject: {{fileID: {componentId}}}"));
            }
        }

        [Test]
        public void RemovedRunAndJumpComponents_DoNotReturn()
        {
            Assert.That(File.Exists(ProjectPath("Assets/Scripts/RunAnimationController.cs")), Is.False);
            Assert.That(File.Exists(ProjectPath("Assets/Scripts/JumpAnimationController.cs")), Is.False);
            Assert.That(battleScene, Does.Not.Contain("RunAnimationController"));
            Assert.That(battleScene, Does.Not.Contain("JumpAnimationController"));
            Assert.That(battleScene, Does.Not.Contain("26ba09f176d2b224398a8153272cc335"));
            Assert.That(battleScene, Does.Not.Contain("c5688e3549504f04e99846d0223ab8b7"));
        }

        [Test]
        public void Scenes_ContainNoNullMonoScriptReference()
        {
            foreach (string scenePath in new[] { "Assets/Scenes/Main.unity", "Assets/Scenes/BattleScene.unity" })
            {
                string scene = ReadProjectFile(scenePath);
                Assert.That(scene, Does.Not.Match("(?m)^  m_Script: \\{fileID: 0(?:,|\\})"), $"{scenePath} contains a null MonoScript reference.");
            }
        }

        private static ScriptBinding Binding(string scriptPath, string guid, params string[] expectedLines)
        {
            return new ScriptBinding(scriptPath, guid, expectedLines);
        }

        private string ReadProjectFile(string relativePath)
        {
            return File.ReadAllText(ProjectPath(relativePath)).Replace("\r\n", "\n");
        }

        private string ProjectPath(string relativePath)
        {
            return Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static string GetYamlObjectBlock(string yaml, int classId, long fileId)
        {
            Match match = Regex.Match(
                yaml,
                $"(?ms)^--- !u!{classId} &{fileId}(?: stripped)?\\n.*?(?=^--- !u!|\\z)");
            Assert.That(match.Success, Is.True, $"YAML object !u!{classId} &{fileId} was not found.");
            return match.Value;
        }

        private sealed class ScriptBinding
        {
            public ScriptBinding(string scriptPath, string guid, IReadOnlyList<string> expectedLines)
            {
                ScriptPath = scriptPath;
                Guid = guid;
                ExpectedLines = expectedLines;
            }

            public string ScriptPath { get; }
            public string Guid { get; }
            public IReadOnlyList<string> ExpectedLines { get; }
        }
    }
}
