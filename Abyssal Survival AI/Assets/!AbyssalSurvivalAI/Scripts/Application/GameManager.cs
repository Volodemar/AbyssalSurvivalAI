using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private SceneLoader sceneLoader;

    [SerializeField] private WorldDefinition worldDefinition;

    public static GameManager Instance { get; private set; }
    public GameData GameData { get; private set; }
    public SaveService SaveService { get; private set; }
    public SceneLoader SceneLoader => sceneLoader;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        GameData = new GameData();
        SaveService = new SaveService(GameData);
    }

    private void Start()
    {
        if (Instance != this)
            return;

        if (sceneLoader == null)
        {
            Debug.LogError("Error: В Preload не назначен SceneLoader");
            enabled = false;
            return;
        }

        if (SceneManager.GetActiveScene().name == SceneNames.Preload)
            sceneLoader.LoadScene(SceneNames.MainMenu);
    }

    public bool CanContinue()
    {
        return SaveService.TryLoad();
    }

    public void ReturnToMenu()
    {
        if (!sceneLoader.IsLoading)
            sceneLoader.LoadScene(SceneNames.MainMenu);
    }

    public void StartNewGame()
    {
        if (SceneLoader.IsLoading)
            return;

        SaveService.NewGame(worldDefinition.ChooseSeed());
        SceneLoader.LoadScene(SceneNames.Game, true);
    }

    public void ContinueGame()
    {
        if (SceneLoader.IsLoading || !SaveService.TryLoad())
            return;

        SceneLoader.LoadScene(SceneNames.Game, true);
    }
}
