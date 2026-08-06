using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class BattleLifecyclePlayModeTests
    {
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (SceneManager.GetActiveScene().name != GameSceneIds.Main.Value)
            {
                yield return LoadScene(GameSceneIds.Main.Value, 1);
            }
        }

        [UnityTest]
        public IEnumerator ReloadAndReturnToMainDoNotLeakBattleScopeOrApplicationSession()
        {
            yield return LoadScene(GameSceneIds.Battle.Value, 2);
            Type applicationType = Type.GetType("ApplicationBootstrap, Assembly-CSharp");
            Type battleType = Type.GetType("BattleSceneBootstrap, Assembly-CSharp");
            Assert.That(applicationType, Is.Not.Null);
            Assert.That(battleType, Is.Not.Null);
            UnityEngine.Object application = Single(applicationType);
            int applicationId = application.GetInstanceID();
            AssertBattleScope(battleType, applicationType);

            yield return LoadScene(GameSceneIds.Battle.Value, 2);
            AssertBattleScope(battleType, applicationType);
            Assert.That(Single(applicationType).GetInstanceID(), Is.EqualTo(applicationId));

            yield return LoadScene(GameSceneIds.Main.Value, 1);
            Assert.That(UnityEngine.Object.FindObjectsOfType(battleType), Is.Empty);
            Assert.That(Single(applicationType).GetInstanceID(), Is.EqualTo(applicationId));
            Assert.That(CountNamedCanvases("PauseCanvas"), Is.Zero);
            Assert.That(CountNamedCanvases("BattleResultCanvas"), Is.Zero);
        }

        private static void AssertBattleScope(Type battleType, Type applicationType)
        {
            Assert.That(UnityEngine.Object.FindObjectsOfType(battleType), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsOfType(applicationType), Has.Length.EqualTo(1));
            Assert.That(CountNamedCanvases("PauseCanvas"), Is.EqualTo(1));
            Assert.That(CountNamedCanvases("BattleResultCanvas"), Is.EqualTo(1));
            AssertInactiveSceneObject("PausePanel");
            AssertInactiveSceneObject("ResultPanel");

            UnityEngine.Object application = Single(applicationType);
            PropertyInfo gateProperty = applicationType.GetProperty("RuntimeGate");
            object gate = gateProperty.GetValue(application);
            PropertyInfo isOpenProperty = gate.GetType().GetProperty("IsOpen");
            Assert.That((bool)isOpenProperty.GetValue(gate), Is.True);
        }

        private static void AssertInactiveSceneObject(string objectName)
        {
            GameObject found = null;
            int count = 0;
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.scene.IsValid() && candidate.name == objectName)
                {
                    found = candidate;
                    count++;
                }
            }

            Assert.That(count, Is.EqualTo(1), objectName + " must exist exactly once.");
            Assert.That(found.activeSelf, Is.False, objectName + " must stay hidden on first frame.");
        }

        private static UnityEngine.Object Single(Type type)
        {
            UnityEngine.Object[] objects = UnityEngine.Object.FindObjectsOfType(type);
            Assert.That(objects, Has.Length.EqualTo(1));
            return objects[0];
        }

        private static int CountNamedCanvases(string name)
        {
            int count = 0;
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsOfType<Canvas>())
            {
                if (canvas.name == name)
                {
                    count++;
                }
            }

            return count;
        }

        private static IEnumerator LoadScene(string sceneName, int settleFrames)
        {
            Time.timeScale = 1f;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone)
            {
                yield return null;
            }

            for (int frame = 0; frame < settleFrames; frame++)
            {
                yield return null;
            }
        }
    }
}
