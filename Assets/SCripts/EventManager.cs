using Unity.VisualScripting;
using UnityEngine;

public class EventManager : MonoBehaviour
{

    [Header("Enemy")]
    [SerializeField] private GameObject enemy;

    [Header("Lighting")]
    [SerializeField] private Light[] lights;

    [Header("Game Progress")]
    [SerializeField] private bool ritualCompleted = false;

    public void CompleteRitual()
    {
        if(ritualCompleted)
        {
            return;
        }

        ritualCompleted = true;

        TurnOffLights();
        ActivateEnemy();

        Debug.Log("Ritual Completed!");
    }

    private void TurnOffLights()
    {
        foreach (Light light in lights)
        {
            if (lights != null)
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
    }

}
