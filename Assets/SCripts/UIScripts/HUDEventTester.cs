using UnityEngine;
using UnityEngine.InputSystem;

public class HudEventTester : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
            GameEvents.RaiseTasksUpdated(2, 5); // Shows "Tasks Left: 3" + plays bell

        if (Keyboard.current.hKey.wasPressedThisFrame)
            GameEvents.RaiseHauntTimerStarted(10f); // Starts red vignette pulse + countdown + clock tick

        if (Keyboard.current.kKey.wasPressedThisFrame)
            GameEvents.RaiseGameOver(false); // Shows red "You died." screen

        if (Keyboard.current.vKey.wasPressedThisFrame)
            GameEvents.RaiseGameOver(true); // Shows Win screen
    }
}