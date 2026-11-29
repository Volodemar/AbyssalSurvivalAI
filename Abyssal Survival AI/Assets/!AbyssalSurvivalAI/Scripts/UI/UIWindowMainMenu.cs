using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowMainMenu : UIWindow
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button continueButton;

    private void OnEnable()
    {
        playButton.onClick.AddListener(OnPlay);
        continueButton.onClick.AddListener(OnContinue);
    }

    private void OnDisable()
    {
        playButton.onClick.RemoveListener(OnPlay);
        continueButton.onClick.RemoveListener(OnContinue);
    }

    public override void Open()
    {
        continueButton.interactable = GameManager.Instance != null && GameManager.Instance.CanContinue();
        base.Open();
    }

    private void OnPlay()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartNewGame();
    }

    private void OnContinue()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.ContinueGame();
    }
}