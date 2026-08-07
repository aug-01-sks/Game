using Rpg.Contracts;
using UnityEngine.SceneManagement;

namespace Rpg.Services
{
    public sealed class SceneService : ISceneService
    {
        public void LoadMainMenu()
        {
            SceneManager.LoadScene(GameSceneIds.Main.Value);
        }

        public void LoadBattle()
        {
            SceneManager.LoadScene(GameSceneIds.Battle.Value);
        }
    }
}
