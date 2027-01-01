using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowMainMenu : UIWindow
{
    [SerializeField] private Button playButton;
    [SerializeField] private Button continueButton;

    [SerializeField] private TMPro.TMP_Text playLabel;
    private bool confirming;
    private float confirmUntil;

    private void Update()
    {
        if (confirming && Time.unscaledTime >= confirmUntil)
        {
            confirming = false;
            playLabel.text = "Новая игра";
        }
    }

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
        DivePointer.Windowed();
        continueButton.interactable = GameManager.Instance != null && GameManager.Instance.CanContinue();
        base.Open();
    }

    private void OnPlay()
    {
        if (continueButton.interactable && !confirming)
        {
            confirming = true;
            confirmUntil = Time.unscaledTime + 4f;
            playLabel.text = "Заменить сохранение?";
            return;
        }
        if (GameManager.Instance != null)
            StartCoroutine(DivePointer.EnterGame(GameManager.Instance.StartNewGame));
    }

    private void OnContinue()
    {
        if (GameManager.Instance != null)
            StartCoroutine(DivePointer.EnterGame(GameManager.Instance.ContinueGame));
    }
}
