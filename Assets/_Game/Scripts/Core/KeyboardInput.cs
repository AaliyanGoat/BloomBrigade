using UnityEngine.InputSystem;

// Keyboard controls for the PC build: Left / Right arrows (or A / D) slide the cannon,
// Space fires bees (hold) and launches the Queen Bee (let go when her meter is full).
// Works alongside the mouse / touch controls in PointerInput.
public static class KeyboardInput
{
    private static Keyboard Keys => Keyboard.current;

    // -1 = left, +1 = right, 0 = none (or both held).
    public static float Horizontal
    {
        get
        {
            if (Keys == null) return 0f;
            float dir = 0f;
            if (Keys.leftArrowKey.isPressed || Keys.aKey.isPressed) dir -= 1f;
            if (Keys.rightArrowKey.isPressed || Keys.dKey.isPressed) dir += 1f;
            return dir;
        }
    }

    public static bool FireHeld => Keys != null && Keys.spaceKey.isPressed;
    public static bool FirePressedThisFrame => Keys != null && Keys.spaceKey.wasPressedThisFrame;
    public static bool FireReleasedThisFrame => Keys != null && Keys.spaceKey.wasReleasedThisFrame;
}
