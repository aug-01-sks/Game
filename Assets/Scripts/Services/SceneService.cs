using Rpg.Contracts;
using UnityEngine.SceneManagement;

public sealed class SceneService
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
