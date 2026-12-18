using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Single place that reads player input, so no other script depends on the input backend.
/// Works with the new Input System package (default in Unity 6) and with the legacy Input Manager.
/// Input actions: Throttle (W/Up, S/Down), Steer (A/Left, D/Right), Brake (Space), Nitro (Shift), Pause (Esc).
/// </summary>
public static class GameInput
{
#if ENABLE_INPUT_SYSTEM
    private static bool Held(Key a, Key b)
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb[a].isPressed || kb[b].isPressed);
    }

    public static float Throttle =>
        (Held(Key.W, Key.UpArrow) ? 1f : 0f) - (Held(Key.S, Key.DownArrow) ? 1f : 0f);

    public static float Steer =>
        (Held(Key.D, Key.RightArrow) ? 1f : 0f) - (Held(Key.A, Key.LeftArrow) ? 1f : 0f);

    public static bool Brake
    {
        get { Keyboard kb = Keyboard.current; return kb != null && kb.spaceKey.isPressed; }
    }

    public static bool Nitro => Held(Key.LeftShift, Key.RightShift);

    public static bool PausePressed
    {
        get { Keyboard kb = Keyboard.current; return kb != null && kb.escapeKey.wasPressedThisFrame; }
    }
#else
    public static float Throttle =>
        ((Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f) -
        ((Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ? 1f : 0f);

    public static float Steer =>
        ((Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) ? 1f : 0f) -
        ((Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) ? 1f : 0f);

    public static bool Brake => Input.GetKey(KeyCode.Space);

    public static bool Nitro => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

    public static bool PausePressed => Input.GetKeyDown(KeyCode.Escape);
#endif
}
