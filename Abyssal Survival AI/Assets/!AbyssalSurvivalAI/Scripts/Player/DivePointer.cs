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

    public static bool Outside => AbyssInput(4) > 0;
    public static bool TakeEntry() => AbyssInput(5) > 0;
    public static bool TakeRecenter() => AbyssInput(6) > 0;
    public static bool Placing => AbyssInput(9) > 0;
    public static Vector2 AfterPress => new(AbyssInput(10), AbyssInput(11));
    public static Vector2 ViewSize => new(Mathf.Max(1f, AbyssInput(7)), Mathf.Max(1f, AbyssInput(8)));

    public static Vector2 SwimTurn(float sensitivity)
    {
        bool locked = Locked;
        Vector2 motion = Turn(1f);
        if (locked)
            return motion * sensitivity;
        Vector2 size = ViewSize;
        return new Vector2(motion.x * 450f / size.x, motion.y * 180f / size.y);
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
        AbyssMode(modal ? 0 : swimming ? 2 : 1);
    }
#else
    public static bool Locked => Cursor.lockState == CursorLockMode.Locked;
    public static bool PauseRequested => false;
    public static Vector2 SwimTurn(float sensitivity) => Turn(sensitivity);
    public static Vector2 Turn(float sensitivity) => Mouse.current.delta.ReadValue() * sensitivity;
    public static bool Outside => false;
    public static bool TakeEntry() => false;
    public static bool TakeRecenter() => false;
    public static bool Placing => false;
    public static Vector2 AfterPress => Vector2.zero;
    public static Vector2 ViewSize => new(Screen.width, Screen.height);

    public static void SetMode(bool swimming, bool modal)
    {
        Cursor.lockState = modal ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = !Locked;
    }
#endif
}
