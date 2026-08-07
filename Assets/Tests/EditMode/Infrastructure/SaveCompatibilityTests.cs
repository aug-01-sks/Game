using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Rpg.Infrastructure.Persistence;
using Rpg.Models;
using Rpg.Services;
using UnityEngine;

namespace Rpg.Tests.EditMode.Infrastructure
{
    public sealed class SaveCompatibilityTests
    {
        private string testDirectory;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            testDirectory = Path.Combine(Path.GetTempPath(), "rpg-save-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testDirectory);
            savePath = Path.Combine(testDirectory, "battle-save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(testDirectory))
            {
                Directory.Delete(testDirectory, true);
            }
        }

        [Test]
        public void HandwrittenV1Fixture_MapsToSnapshot_AndBackToNestedV1Shape()
        {
            string fixturePath = Path.Combine(Application.dataPath, "Tests", "Fixtures", "v1-battle-save.json");
            string json = File.ReadAllText(fixturePath);
            UnitySaveJsonSerializer serializer = new UnitySaveJsonSerializer();

            Assert.That(serializer.TryDeserialize(json, out V1BattleSaveRecord record), Is.True);
            Assert.That(
                V1BattleSaveMapper.TryToSnapshot(record, ActorHealthLimits.Conservative, out BattleSnapshot snapshot),
                Is.True);
            Assert.That(snapshot.Player.Health, Is.EqualTo(80));
            Assert.That(snapshot.Enemy.Pose.Position.Z, Is.EqualTo(6.75f));

            Assert.That(V1BattleSaveMapper.TryToRecord(snapshot, out V1BattleSaveRecord mapped), Is.True);
            AssertFixtureValues(mapped);
            string mappedJson = serializer.Serialize(mapped, true);
            Assert.That(V1BattleSaveJsonShapeValidator.IsComplete(mappedJson), Is.True);
            Assert.That(serializer.TryDeserialize(mappedJson, out V1BattleSaveRecord roundTripped), Is.True);
            AssertFixtureValues(roundTripped);
        }

        [TestCaseSource(nameof(InvalidJsonCases))]
        public void TryLoad_RejectsInvalidV1Document(string invalidJson)
        {
            File.WriteAllText(savePath, invalidJson);
            GameSaveService service = CreateService(new SystemSaveFileSystem());

            Assert.That(service.TryLoad(out _), Is.False);
            Assert.That(service.HasSave(), Is.False);
        }

        [Test]
        public void Save_FirstSaveThenOverwrite_LoadsNewestCompleteSnapshot()
        {
            GameSaveService service = CreateService(new SystemSaveFileSystem());

            Assert.That(service.Save(CreateSnapshot(80, 40)), Is.True);
            Assert.That(service.Save(CreateSnapshot(70, 30)), Is.True);
            Assert.That(service.TryLoad(out BattleSnapshot loaded), Is.True);
            Assert.That(loaded.Player.Health, Is.EqualTo(70));
            Assert.That(loaded.Enemy.Health, Is.EqualTo(30));
            Assert.That(File.Exists(savePath + ".tmp"), Is.False);
        }

        [Test]
        public void Save_WhenTempWriteFails_PreservesOldSaveAndCleansTemp()
        {
            GameSaveService initial = CreateService(new SystemSaveFileSystem());
            Assert.That(initial.Save(CreateSnapshot(80, 40)), Is.True);

            GameSaveService failing = CreateService(new FaultingFileSystem(failWrite: true, failReplace: false));
            Assert.That(failing.Save(CreateSnapshot(70, 30)), Is.False);
            AssertOldSaveRemains(initial);
        }

        [Test]
        public void Save_WhenReplaceFails_PreservesOldSaveAndCleansTemp()
        {
            GameSaveService initial = CreateService(new SystemSaveFileSystem());
            Assert.That(initial.Save(CreateSnapshot(80, 40)), Is.True);

            GameSaveService failing = CreateService(new FaultingFileSystem(failWrite: false, failReplace: true));
            Assert.That(failing.Save(CreateSnapshot(70, 30)), Is.False);
            AssertOldSaveRemains(initial);
        }

        private static IEnumerable<string> InvalidJsonCases()
        {
            yield return "{\"version\":1";
            yield return ValidJson().Replace("\"version\":1", "\"version\":2");
            yield return ValidJson().Replace("BattleScene", "WrongScene");
            yield return ValidJson().Replace("\"player\":{\"position\":{\"x\":1,\"y\":2,\"z\":3},\"rotation\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"health\":80},", string.Empty);
            yield return ValidJson().Replace("\"x\":1,", string.Empty);
            yield return ValidJson().Replace("\"x\":1", "\"x\":NaN");
            yield return ValidJson().Replace("\"x\":1", "\"x\":Infinity");
            yield return ValidJson().Replace("\"w\":1", "\"w\":0");
            yield return ValidJson().Replace("\"health\":80", "\"health\":0");
        }

        private static string ValidJson()
        {
            return "{\"version\":1,\"sceneName\":\"BattleScene\",\"player\":{\"position\":{\"x\":1,\"y\":2,\"z\":3},\"rotation\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"health\":80},\"enemy\":{\"position\":{\"x\":4,\"y\":5,\"z\":6},\"rotation\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"health\":40}}";
        }

        private GameSaveService CreateService(ISaveFileSystem fileSystem)
        {
            return new GameSaveService(savePath, fileSystem, new UnitySaveJsonSerializer(), new SilentSaveLog());
        }

        private void AssertOldSaveRemains(GameSaveService service)
        {
            Assert.That(service.TryLoad(out BattleSnapshot loaded), Is.True);
            Assert.That(loaded.Player.Health, Is.EqualTo(80));
            Assert.That(loaded.Enemy.Health, Is.EqualTo(40));
            Assert.That(File.Exists(savePath + ".tmp"), Is.False);
        }

        private static BattleSnapshot CreateSnapshot(int playerHealth, int enemyHealth)
        {
            return new BattleSnapshot(
                "BattleScene",
                new ActorSnapshot(
                    new PoseSnapshot(new VectorValue(1f, 2f, 3f), RotationValue.Identity),
                    playerHealth),
                new ActorSnapshot(
                    new PoseSnapshot(new VectorValue(4f, 5f, 6f), RotationValue.Identity),
                    enemyHealth));
        }

        private static void AssertFixtureValues(V1BattleSaveRecord record)
        {
            Assert.That(record.version, Is.EqualTo(1));
            Assert.That(record.sceneName, Is.EqualTo("BattleScene"));
            AssertActor(record.player, 1.25f, 2.5f, -3.75f, 0f, 0.7071068f, 0f, 0.7071068f, 80);
            AssertActor(record.enemy, -4.5f, 0.25f, 6.75f, 0f, 0f, 0f, 1f, 45);
        }

        private static void AssertActor(
            V1ActorRecord actor,
            float positionX,
            float positionY,
            float positionZ,
            float rotationX,
            float rotationY,
            float rotationZ,
            float rotationW,
            int health)
        {
            Assert.That(actor, Is.Not.Null);
            Assert.That(actor.position, Is.Not.Null);
            Assert.That(actor.rotation, Is.Not.Null);
            Assert.That(actor.position.x, Is.EqualTo(positionX).Within(0.00001f));
            Assert.That(actor.position.y, Is.EqualTo(positionY).Within(0.00001f));
            Assert.That(actor.position.z, Is.EqualTo(positionZ).Within(0.00001f));
            Assert.That(actor.rotation.x, Is.EqualTo(rotationX).Within(0.00001f));
            Assert.That(actor.rotation.y, Is.EqualTo(rotationY).Within(0.00001f));
            Assert.That(actor.rotation.z, Is.EqualTo(rotationZ).Within(0.00001f));
            Assert.That(actor.rotation.w, Is.EqualTo(rotationW).Within(0.00001f));
            Assert.That(actor.health, Is.EqualTo(health));
        }

        private sealed class SilentSaveLog : ISaveLog
        {
            public void Error(string message) { }
        }

        private sealed class FaultingFileSystem : ISaveFileSystem
        {
            private readonly SystemSaveFileSystem inner = new SystemSaveFileSystem();
            private readonly bool failWrite;
            private readonly bool failReplace;

            public FaultingFileSystem(bool failWrite, bool failReplace)
            {
                this.failWrite = failWrite;
                this.failReplace = failReplace;
            }

            public bool Exists(string path) => inner.Exists(path);
            public string ReadAllText(string path) => inner.ReadAllText(path);
            public void Delete(string path) => inner.Delete(path);
            public void Move(string source, string destination) => inner.Move(source, destination);

            public void WriteAllText(string path, string contents)
            {
                if (failWrite)
                {
                    File.WriteAllText(path, "partial");
                    throw new IOException("Injected temp write failure.");
                }

                inner.WriteAllText(path, contents);
            }

            public void Replace(string source, string destination)
            {
                if (failReplace)
                {
                    throw new IOException("Injected replace failure.");
                }

                inner.Replace(source, destination);
            }
        }
    }
}
