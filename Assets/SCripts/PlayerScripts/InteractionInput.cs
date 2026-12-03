using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Tiny wrapper so the interaction scripts work with either Unity input system.
// Keys:  E = interact   Q = drop right hand   Z = drop left hand   X = throw right hand
// Change the keys here in one place.

public static class InteractionInput
{
#if ENABLE_INPUT_SYSTEM
    static Keyboard K => Keyboard.current;
    public static bool Interact => K != null && K.eKey.wasPressedThisFrame;
    public static bool DropRight => K != null && K.qKey.wasPressedThisFrame;
    public static bool DropLeft => K != null && K.zKey.wasPressedThisFrame;
    public static bool ThrowRight => K != null && K.xKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
    public static bool Interact   => Input.GetKeyDown(KeyCode.E);
    public static bool DropRight  => Input.GetKeyDown(KeyCode.Q);
    public static bool DropLeft   => Input.GetKeyDown(KeyCode.Z);
    public static bool ThrowRight => Input.GetKeyDown(KeyCode.X);
#else
    public static bool Interact   => false;
    public static bool DropRight  => false;
    public static bool DropLeft   => false;
    public static bool ThrowRight => false;
#endif
}