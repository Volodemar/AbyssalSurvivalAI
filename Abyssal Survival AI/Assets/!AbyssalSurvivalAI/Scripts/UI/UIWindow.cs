using UnityEngine;

public class UIWindow : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;

    public bool IsOpen { get; private set; }

    public virtual void Open()
    {
        gameObject.SetActive(true);
        IsOpen = true;
        if (canvasGroup != null)
        {
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
    }

    public virtual void Close()
    {
        IsOpen = false;
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        gameObject.SetActive(false);
    }
}