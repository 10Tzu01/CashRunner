
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LoadingScreenManager : MonoBehaviour
{
    [Header("Loading UI")]
    public Image loadingBarFill;
    public TextMeshProUGUI loadingText;

    void Start()
    {
        StartCoroutine(LoadTargetScene());
    }

    IEnumerator LoadTargetScene()
    {
        string sceneName = SceneLoader.targetScene;

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            float progress = Mathf.Clamp01(
                operation.progress / 0.9f
            );

            if (loadingBarFill != null)
                loadingBarFill.fillAmount = progress;

            if (loadingText != null)
                loadingText.text =
                    "Loading... ";
                    //Mathf.RoundToInt(progress * 100) + "%";

            yield return null;
        }

        if (loadingBarFill != null)
            loadingBarFill.fillAmount = 1f;

        //if (loadingText != null)
        //    loadingText.text = "Loading... 100%";

        yield return new WaitForSecondsRealtime(0.5f);

        operation.allowSceneActivation = true;
    }
}
