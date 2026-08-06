using UnityEngine.SceneManagement;

public sealed class SceneService
{
    public void LoadMainMenu()
    {
        SceneManager.LoadScene(GameSceneNames.Main);
    }

    public void LoadBattle()
    {
        SceneManager.LoadScene(GameSceneNames.Battle);
    }
}
