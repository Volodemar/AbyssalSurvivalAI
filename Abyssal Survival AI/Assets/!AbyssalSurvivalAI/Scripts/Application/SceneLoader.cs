using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SceneLoader : MonoBehaviour
{
    [SerializeField] private UIWindowLoading loadingWindow;

    private AsyncOperation operation;
    private bool isLoading;
    private bool waitForLevel;

    public bool IsLoading => isLoading;

    public void LoadScene(string sceneName, bool waitForLevelReady = false)
    {
        if (isLoading)
            return;

        isLoading = true;
        waitForLevel = waitForLevelReady;
        loadingWindow.Open();
        StartCoroutine(LoadRoutine(sceneName));
    }

    public void CompleteLevel()
    {
        waitForLevel = false;
        loadingWindow.Close();
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        operation = SceneManager.LoadSceneAsync(sceneName);
        if (operation == null)
        {
            Debug.LogError("Error: Ошибка запуска загрузки сцены " + sceneName);
            isLoading = false;
            loadingWindow.Close();
            yield break;
        }

        operation.allowSceneActivation = true;
        while (!operation.isDone)
            yield return null;

        operation = null;
        isLoading = false;
        if (!waitForLevel)
            loadingWindow.Close();
    }
}