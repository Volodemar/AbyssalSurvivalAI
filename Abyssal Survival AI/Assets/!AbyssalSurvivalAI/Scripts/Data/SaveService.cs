using UnityEngine;

public sealed class SaveService
{
    private const string SaveKey = "AbyssalSurvivalAI.Save";
    private readonly GameData gameData;

    public SaveService(GameData gameData)
    {
        this.gameData = gameData;
    }

    public bool HasSave => PlayerPrefs.HasKey(SaveKey);

    public void NewGame(int seed)
    {
        gameData.NewGame(seed);
        Save();
    }

    public bool TryLoad()
    {
        return HasSave && gameData.TryLoad(PlayerPrefs.GetString(SaveKey));
    }

    public void EndExpedition()
    {
        gameData.Current.ended = true;
        Save();
    }

    public void Save()
    {
        PlayerPrefs.SetString(SaveKey, gameData.ToJson());
        PlayerPrefs.Save();
    }
}
