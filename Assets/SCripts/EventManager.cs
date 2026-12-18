using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class EventManager : MonoBehaviour
{

    [Header("Enemy")]
    [SerializeField] private GameObject enemy;
    [SerializeField] private float hauntWarningDelay = 10f;

    [Header("Lighting")]
    [SerializeField] private Light[] lights;

    //[Header("LightHidingSpots")]
    //[SerializeField] private Light[] hideLights;

    [Header("UI and Audio")]
    [SerializeField] private GameHUDController hudController;
    [SerializeField] private GameAudioListener audioListener;

    [Header("Game Progress")]
    [SerializeField] private bool ritualCompleted = false;

    public void CompleteRitual()
    {
        if (ritualCompleted)
        {
            return;
        }

        ritualCompleted = true;

        TurnOffLights();
        //TurnOnSpots();
        StartCoroutine(HauntSequence());

        Debug.Log("Ritual Completed!");
    }

    public void StartHaunt()
    {
        if (_isHauntActive) return;
        _isHauntActive = true;

        TurnOffLights();
        //TurnOnSpots();
        ActivateEnemy();

        GameEvents.RaiseTutorialPopup("[F] Flashlight", 3f);
    }

    public void EndHaunt()
    {
        if (!_isHauntActive) return;
        _isHauntActive = false;

        //TurnOffSpots();
        TurnOnLights();

        if (enemy != null)
            enemy.SetActive(false);

        if (audioListener == null)
            audioListener = FindAnyObjectByType<GameAudioListener>();

        if (audioListener != null)
            audioListener.SetEnemyHauntAudio(false);
    }

    private bool _isHauntActive;

    private IEnumerator HauntSequence()
    {
        // Trigger the 10-second pre-haunt warning on the HUD
        if (hudController != null)
            hudController.TriggerHauntWarning();

        yield return new WaitForSeconds(hauntWarningDelay);

        StartHaunt();
    }

    private void TurnOffLights()
    {
        if (lights == null) return;

        foreach (Light light in lights)
        {
            if (light != null)
            {
                light.enabled = false;
            }
        }

        if (audioListener == null)
            audioListener = FindAnyObjectByType<GameAudioListener>();

        if (audioListener != null)
            audioListener.PlayLightOff();
    }

    private void TurnOnLights()
    {
        if (lights == null) return;

        foreach (Light light in lights)
        {
            if (light != null)
            {
                light.enabled = true;
            }
        }

        if (audioListener == null)
            audioListener = FindAnyObjectByType<GameAudioListener>();

        if (audioListener != null)
            audioListener.PlayLightOn();
    }

    /*private void TurnOnSpots()
    {
        Debug.Log("Turn on spots is on");
        if (hideLights == null)
        {
            Debug.Log("HideLights is NulL!");
            return;
        }

        foreach (Light light in hideLights)
        {
            if(light != null)
            {
                light.enabled = true;
                Debug.Log("Enabled: " + light.name);
            }
        }
    }
    
    private void TurnOffSpots()
    {
        Debug.Log("Turn off spots is on");
        if (hideLights == null)
        {
            Debug.Log("HideLights is NulL!");
            return;
        }

        foreach (Light light in hideLights)
        {
            if (light != null)
            {
                light.enabled = false;
                Debug.Log("Disabled: " + light.name);
            }
        }
    }
    */
    private void ActivateEnemy()
    {
        if (enemy != null)
        {
            enemy.SetActive(true);
        }

        if (audioListener != null)
            audioListener.SetEnemyHauntAudio(true);
    }

    private void OnEnable()
    {
        GameEvents.OnRitualStepCompleted += EndHaunt;
    }

    private void OnDisable()
    {
        GameEvents.OnRitualStepCompleted -= EndHaunt;
    }
}
