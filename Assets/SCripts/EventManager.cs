using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class EventManager : MonoBehaviour
{

    [Header("Enemy")]
    [SerializeField] private GameObject enemy;
    [SerializeField] private float hauntWarningDelay = 10f;
    [SerializeField] private float hauntDuration = 30f;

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
        TurnOffLights();
        //TurnOnSpots();
        ActivateEnemy();

        if (_hauntDurationRoutine != null)
            StopCoroutine(_hauntDurationRoutine);
        _hauntDurationRoutine = StartCoroutine(HauntDurationRoutine());
    }

    public void EndHaunt()
    {
        //TurnOffSpots();
        TurnOnLights();

        if (enemy != null)
            enemy.SetActive(false);

        if (audioListener != null)
            audioListener.SetEnemyHauntAudio(false);
    }

    private Coroutine _hauntDurationRoutine;

    private IEnumerator HauntSequence()
    {
        // Trigger the 10-second pre-haunt warning on the HUD
        if (hudController != null)
            hudController.TriggerHauntWarning();

        yield return new WaitForSeconds(hauntWarningDelay);

        ActivateEnemy();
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

    private IEnumerator HauntDurationRoutine()
    {
        yield return new WaitForSeconds(hauntDuration);
        EndHaunt();
    }
}
