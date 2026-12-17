using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightController : MonoBehaviour
{
    [SerializeField] private Light flashlight;
    [SerializeField] private PlayerState playerState;

    void Awake()
    {
        if (playerState == null)
            playerState = FindAnyObjectByType<PlayerState>();
    }

    void Update()
    {
        // Prevent flashlight toggling during minigames
        if (playerState != null &&
            playerState.Mode == ControlMode.Minigame)
        {
            return;
        }

        if (Keyboard.current != null &&
            Keyboard.current.fKey.wasPressedThisFrame)
        {
            ToggleFlashlight();
        }
    }

    public void ToggleFlashlight()
    {
        flashlight.enabled = !flashlight.enabled;
        FindAnyObjectByType<GameAudioListener>()?.PlayFlashlightClick();
    }
}