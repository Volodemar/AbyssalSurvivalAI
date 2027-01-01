using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

public static class DivePointer
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int AbyssScreen(int command);
    [DllImport("__Internal")] private static extern void AbyssMode(int mode);
    [DllImport("__Internal")] private static extern float AbyssInput(int axis);

    public static bool Locked => AbyssInput(0) > 0;
    public static bool PauseRequested => AbyssInput(1) > 0 || AbyssInput(20) == 0;

    public static bool Free => AbyssInput(15) > 0;
    public static bool TakeEdgeReset() => AbyssInput(14) > 0;
    public static bool Pressed => AbyssInput(16) > 0;
    public static bool Held => AbyssInput(17) > 0;
    public static bool Outside => AbyssInput(4) > 0;
    public static bool TakeEntry() => AbyssInput(5) > 0;
    public static bool TakeRecenter() => AbyssInput(6) > 0;
    public static Vector2 AfterPress => new(AbyssInput(10), AbyssInput(11));
    public static Vector2 AfterRelease => new(AbyssInput(18), AbyssInput(19));
    public static Vector2 ViewSize => new(Mathf.Max(1f, AbyssInput(7)), Mathf.Max(1f, AbyssInput(8)));

    public static Vector2 SwimTurn(float sensitivity)
    {
        var free = new Vector2(AbyssInput(12), AbyssInput(13));
        Vector2 turn = (Turn(1f) - free) * sensitivity;
        if (free == Vector2.zero)
            return turn;
        Vector2 size = ViewSize;
        return turn + new Vector2(free.x * 450f / size.x, free.y * 180f / size.y);
    }

#if ABYSS_INPUT_TRACE
    [DllImport("__Internal")] private static extern void AbyssTraceFrame(int frame, float dt, float dx, float dy,
        float stepX, float stepY, float fromYaw, float fromPitch, float yaw, float pitch, float aimX, float aimY,
        int hovered, int held, int activated, int flags);

    private static Vector2 filtered;

    public static void Record(Vector2 command, Vector2 before, Vector2 after, Vector2 aim, int hovered = 0,
                              int held = 0, int activated = 0, int flags = 0)
    {
        AbyssTraceFrame(Time.frameCount, Time.deltaTime, filtered.x, filtered.y, command.x, command.y, before.x,
                        before.y, after.x, after.y, aim.x, aim.y, hovered, held, activated, flags);
    }
#endif

    public static Vector2 Turn(float sensitivity)
    {
        var delta = new Vector2(AbyssInput(2), AbyssInput(3));
#if ABYSS_INPUT_TRACE
        filtered = delta;
#endif
        return delta * sensitivity;
    }

    public static void SetMode(bool swimming, bool modal)
    {
        AbyssMode(modal || AbyssInput(20) == 0 ? 0 : swimming ? 2 : 1);
    }
#else
    public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
    public static bool PauseRequested => false;
    public static Vector2 SwimTurn(float sensitivity) => Turn(sensitivity);
    public static Vector2 Turn(float sensitivity) => Mouse.current.delta.ReadValue() * sensitivity;
    public static bool Free => !Locked;
    public static bool TakeEdgeReset() => false;
    public static bool Pressed => Mouse.current.leftButton.wasPressedThisFrame;
    public static bool Held => Mouse.current.leftButton.isPressed;
    public static bool Outside => false;
    public static bool TakeEntry() => false;
    public static bool TakeRecenter() => Locked && Mouse.current.rightButton.wasPressedThisFrame;
    public static Vector2 AfterPress => Vector2.zero;
    public static Vector2 AfterRelease => Vector2.zero;
    public static Vector2 ViewSize => new(Screen.width, Screen.height);

    public static void SetMode(bool swimming, bool modal)
    {
        Cursor.lockState = modal ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = !Locked;
    }
#endif

    public static System.Collections.IEnumerator EnterGame(System.Action start, bool capture = true)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (AbyssScreen(capture ? 1 : 2) < 0)
            yield break;
        int result;
        while ((result = AbyssScreen(0)) == 0)
            yield return null;
        if (result < 0)
            yield break;
#endif
        start();
        yield break;
    }

    public static void Windowed()
    {
        SetMode(false, true);
#if UNITY_WEBGL && !UNITY_EDITOR
        AbyssScreen(-1);
#endif
    }
}
