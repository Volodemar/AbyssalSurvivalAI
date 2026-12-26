using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

public static class DivePointer
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void AbyssMode(int mode);
    [DllImport("__Internal")] private static extern float AbyssInput(int axis);

    public static bool Locked => AbyssInput(0) > 0;
    public static bool PauseRequested => AbyssInput(1) > 0;
    public static Vector2 Turn(float sensitivity) => new Vector2(AbyssInput(2), AbyssInput(3)) * sensitivity;

    public static bool OutsideCockpit(ref Vector2 cursor)
    {
        if (AbyssInput(4) == 0)
            return false;
        cursor = new Vector2((1f + AbyssInput(2)) * .5f * Screen.width,
                             (1f + AbyssInput(3)) * .5f * Screen.height);
        return true;
    }

    public static void SetMode(bool swimming, bool modal)
    {
        AbyssMode(modal ? 0 : swimming ? 2 : 1);
    }
#else
    public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
    public static bool PauseRequested => false;
    public static bool OutsideCockpit(ref Vector2 cursor) =>
        cursor.x < 0 || cursor.y < 0 || cursor.x > Screen.width || cursor.y > Screen.height;
    public static Vector2 Turn(float sensitivity) => Mouse.current.delta.ReadValue() * sensitivity;

    public static void SetMode(bool swimming, bool modal)
    {
        Cursor.lockState = swimming && !modal ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !Locked;
    }
#endif
}
