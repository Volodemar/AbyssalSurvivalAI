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

    public static Vector2 SwimTurn(float sensitivity)
    {
        bool locked = Locked;
        Vector2 motion = Turn(sensitivity);
        if (!locked)
            motion += new Vector2(Pan(AbyssInput(7)), Pan(AbyssInput(8))) * Time.deltaTime;
        return motion;
    }

    private static float Pan(float lean)
    {
        if (lean == 0f)
            return 0f;
        float rate = Mathf.Lerp(42f, 138f, Mathf.InverseLerp(.35f, .8f, Mathf.Abs(lean)));
        return Mathf.Sign(lean) * rate;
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

    public static bool OutsideCockpit(ref Vector2 cursor)
    {
        if (AbyssInput(4) == 0)
            return false;
        cursor = new Vector2((1f + AbyssInput(5)) * .5f * Screen.width,
                             (1f + AbyssInput(6)) * .5f * Screen.height);
        return true;
    }

    public static void SetMode(bool swimming, bool modal)
    {
        AbyssMode(modal ? 0 : swimming ? 2 : 1);
    }
#else
    public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
    public static bool PauseRequested => false;
    public static Vector2 SwimTurn(float sensitivity) => Turn(sensitivity);
    public static bool OutsideCockpit(ref Vector2 cursor) =>
        cursor.x < 0 || cursor.y < 0 || cursor.x > Screen.width || cursor.y > Screen.height;
    public static Vector2 Turn(float sensitivity) => Mouse.current.delta.ReadValue() * sensitivity;

    public static void SetMode(bool swimming, bool modal)
    {
        Cursor.lockState = modal ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = !Locked;
    }
#endif
}
