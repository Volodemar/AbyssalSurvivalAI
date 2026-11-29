using System.Collections;
using UnityEngine;

public sealed class LevelController : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_Text seedText;
    [SerializeField] private WorldController world;
    [SerializeField] private WorldContentGenerator worldContent;
    [SerializeField] private BathyscapheController bathyscaphe;
    [SerializeField] private PlayerController player;
    [SerializeField] private ModuleController modules;

    private IEnumerator Start()
    {
        if (world == null)
            Debug.LogError("Error: В Game не назначен WorldController");
        else
            world.Initialize();

        if (worldContent == null)
            Debug.LogError("Error: В Game не назначен WorldContentGenerator");
        else
            worldContent.Initialize();

        if (bathyscaphe == null)
            Debug.LogError("Error: В Game не назначен BathyscapheController");
        else
            bathyscaphe.Initialize();

        if (player == null)
            Debug.LogError("Error: В Game не назначен PlayerController");
        else
            player.Initialize();

        if (modules == null)
            Debug.LogError("Error: В Game не назначен ModuleController");
        else
            modules.Initialize();

        if (seedText != null && GameManager.Instance != null)
            seedText.text = "ABYSSAL SURVIVAL AI\nGAME\nSEED " + GameManager.Instance.GameData.Seed;

        yield return null;
        if (GameManager.Instance != null)
            GameManager.Instance.SceneLoader.CompleteLevel();
    }
}
