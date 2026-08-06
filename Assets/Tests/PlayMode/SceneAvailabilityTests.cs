using NUnit.Framework;
using Rpg.Contracts;
using UnityEngine.SceneManagement;

namespace Rpg.Tests.PlayMode
{
    public sealed class SceneAvailabilityTests
    {
        [Test]
        public void PlayerBuild_ContainsMainThenBattle()
        {
            Assert.That(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Main.unity"), Is.EqualTo(0));
            Assert.That(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/BattleScene.unity"), Is.EqualTo(1));
            Assert.That(GameSceneIds.Main.Value, Is.EqualTo("Main"));
            Assert.That(GameSceneIds.Battle.Value, Is.EqualTo("BattleScene"));
        }
    }
}
