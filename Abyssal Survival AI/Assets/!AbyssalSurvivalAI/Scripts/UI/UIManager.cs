using UnityEngine;

public sealed class UIManager : MonoBehaviour
{
    [SerializeField] private UIWindow[] windows;
    [SerializeField] private UIWindow initialWindow;

    private void Start()
    {
        foreach (UIWindow window in windows)
            window.Close();

        if (initialWindow != null)
            initialWindow.Open();
    }

    public void Open(UIWindow target)
    {
        foreach (UIWindow window in windows)
            if (window != target)
                window.Close();

        target.Open();
    }
}