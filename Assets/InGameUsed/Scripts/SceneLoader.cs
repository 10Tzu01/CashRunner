
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneLoader
{
    public static string targetScene;

    public static void LoadScene(string sceneName)
    {
        targetScene = sceneName;

        Time.timeScale = 1f;

        SceneManager.LoadScene("LoadingScreen");
    }
}
