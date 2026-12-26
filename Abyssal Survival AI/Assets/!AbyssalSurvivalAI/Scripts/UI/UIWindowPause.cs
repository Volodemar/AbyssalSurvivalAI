using UnityEngine;
using UnityEngine.UI;

public sealed class UIWindowPause : UIWindow
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Button resume;
    [SerializeField] private Button menu;

    private void OnEnable()
    {
        resume.onClick.AddListener(player.Resume);
        menu.onClick.AddListener(player.ReturnToMenu);
    }

    private void OnDisable()
    {
        resume.onClick.RemoveListener(player.Resume);
        menu.onClick.RemoveListener(player.ReturnToMenu);
    }
}
