using UnityEngine;
using UnityEngine.InputSystem;

public class FlashlightController : MonoBehaviour
{

    [SerializeField] private Light flashlight;

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            ToggleFlashlight();
        }
    }

    public void ToggleFlashlight()
    {
        flashlight.enabled = !flashlight.enabled;
    }
}
