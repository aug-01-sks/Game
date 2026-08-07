using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Rpg.Contracts;
using Rpg.Models;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class BattleLifecyclePlayModeTests
    {
        [Test]
        public void SubsystemRegistrationResetClearsApplicationOwnedSession()
        {
            ApplicationBootstrap application = ApplicationBootstrap.Ensure();
            GameSessionModel session = application.Session;
            session.RequestContinue();

            MethodInfo reset = typeof(ApplicationBootstrap).GetMethod(
                "ResetOwner",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(reset, Is.Not.Null);
            reset.Invoke(null, null);

            ApplicationBootstrap ensured = ApplicationBootstrap.Ensure();
            Assert.That(ensured, Is.SameAs(application));
            Assert.That(ensured.Session, Is.SameAs(session));
            Assert.That(ensured.Session.PendingLoadMode, Is.EqualTo(BattleLoadMode.NewGame));
        }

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
            ApplicationBootstrap application = Single<ApplicationBootstrap>();
            int applicationId = application.GetInstanceID();
            AssertBattleScope();

            yield return LoadScene(GameSceneIds.Battle.Value, 2);
            AssertBattleScope();
            Assert.That(Single<ApplicationBootstrap>().GetInstanceID(), Is.EqualTo(applicationId));

            yield return LoadScene(GameSceneIds.Main.Value, 1);
            Assert.That(UnityEngine.Object.FindObjectsOfType<BattleSceneBootstrap>(), Is.Empty);
            Assert.That(Single<ApplicationBootstrap>().GetInstanceID(), Is.EqualTo(applicationId));
            Assert.That(CountNamedCanvases("PauseCanvas"), Is.Zero);
            Assert.That(CountNamedCanvases("BattleResultCanvas"), Is.Zero);
        }

        private static void AssertBattleScope()
        {
            Assert.That(UnityEngine.Object.FindObjectsOfType<BattleSceneBootstrap>(), Has.Length.EqualTo(1));
            ApplicationBootstrap application = Single<ApplicationBootstrap>();
            Assert.That(CountNamedCanvases("PauseCanvas"), Is.EqualTo(1));
            Assert.That(CountNamedCanvases("BattleResultCanvas"), Is.EqualTo(1));
            AssertInactiveSceneObject("PausePanel");
            AssertInactiveSceneObject("ResultPanel");
            Assert.That(application.RuntimeGate.IsOpen, Is.True);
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

        private static T Single<T>() where T : UnityEngine.Object
        {
            T[] objects = UnityEngine.Object.FindObjectsOfType<T>();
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
