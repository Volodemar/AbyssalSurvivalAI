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
    public static Vector2 Turn(float sensitivity)
    {
        float x = AbyssInput(2);
        float y = AbyssInput(3);
        if (Locked)
            return new Vector2(x, y) * sensitivity;
        return new Vector2(Steer(x) * 145f, Steer(y) * 96f) * Time.deltaTime;
    }

    private static float Steer(float value)
    {
        float t = Mathf.InverseLerp(.25f, .9f, Mathf.Abs(value));
        return Mathf.Sign(value) * t * t;
    }

    public static void SetMode(bool swimming, bool modal)
    {
        AbyssMode(modal ? 0 : swimming ? 2 : 1);
    }
#else
    public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
    public static bool PauseRequested => false;
    public static Vector2 Turn(float sensitivity) => Mouse.current.delta.ReadValue() * sensitivity;

    public static void SetMode(bool swimming, bool modal)
    {
        Cursor.lockState = swimming && !modal ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !Locked;
    }
#endif
}
