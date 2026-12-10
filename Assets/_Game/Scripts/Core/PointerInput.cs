using UnityEngine;
using UnityEngine.InputSystem;

// Reads the mouse or a finger through the new Input System (Pointer covers both).
// Only call these from Update, never FixedUpdate.
public static class PointerInput
{
    // True on the frame the finger / mouse button goes down.
    public static bool PressedThisFrame =>
        Pointer.current != null && Pointer.current.press.wasPressedThisFrame;

    // True on the frame the finger / mouse button is let go (launches the Queen Bee).
    public static bool ReleasedThisFrame =>
        Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;

    // True every frame the finger / mouse button is held.
    public static bool IsHeld =>
        Pointer.current != null && Pointer.current.press.isPressed;

    // Screen position of the pointer in pixels (used to tap honey pots).
    public static Vector2 ScreenPosition =>
        Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;

    // Screen X position of the pointer in pixels.
    public static float ScreenX =>
        Pointer.current != null ? Pointer.current.position.ReadValue().x : 0f;
}
