using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowPause : UIWindow
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Button resume;
    [SerializeField] private Button menu;

    [SerializeField] private TMPro.TMP_Text title;
    [SerializeField] private TMPro.TMP_Text note;
    [SerializeField] private TMPro.TMP_Text action;

    public void ShowLoss(string reason)
    {
        title.text = "Экспедиция окончена";
        title.fontSize = 47;
        title.color = new Color(1f, .5f, .36f);
        note.text = reason + "   /   Продолжение недоступно";
        action.text = "Новая игра";
    }

    private void OnAction()
    {
        if (player.GameOver)
            player.Restart();
        else
            player.Resume();
    }

    private void OnEnable()
    {
        resume.onClick.AddListener(OnAction);
        menu.onClick.AddListener(player.ReturnToMenu);
    }

    private void OnDisable()
    {
        resume.onClick.RemoveListener(OnAction);
        menu.onClick.RemoveListener(player.ReturnToMenu);
    }
}
