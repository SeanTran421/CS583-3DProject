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
        StartCoroutine(HauntSequence());

        Debug.Log("Ritual Completed!");
    }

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
    }

    private void ActivateEnemy()
    {
        if (enemy != null)
        {
            enemy.SetActive(true);
        }

        if (audioListener != null)
            audioListener.SetEnemyHauntAudio(true);
    }

}
