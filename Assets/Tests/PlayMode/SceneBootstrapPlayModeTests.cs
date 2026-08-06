using System.Collections;
using NUnit.Framework;
using Rpg.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Rpg.Tests.PlayMode
{
    public sealed class SceneBootstrapPlayModeTests
    {
        [UnityTest]
        public IEnumerator ReloadingMainKeepsOneBootstrapCanvasAndEventSystem()
        {
            yield return LoadScene(GameSceneIds.Main.Value);
            AssertMainScope();

            yield return LoadScene(GameSceneIds.Main.Value);
            AssertMainScope();
        }

        private static void AssertMainScope()
        {
            Assert.That(UnityEngine.Object.FindObjectsOfType<MainSceneBootstrap>(), Has.Length.EqualTo(1));
            Assert.That(CountNamedCanvases("MainMenuCanvas"), Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsOfType<EventSystem>(), Has.Length.EqualTo(1));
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

        private static IEnumerator LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (!operation.isDone)
            {
                yield return null;
            }

            yield return null;
        }
    }
}
