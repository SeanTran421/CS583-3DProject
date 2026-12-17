using UnityEngine;
using System;

// Tracks the overall completion of all assigned rituals
public class RitualManager : MonoBehaviour
{
    // Assign components that implement IRitual through the Inspector
    [SerializeField] private GameObject[] rituals;

    public int CompletedRituals { get; private set; }
    public int TotalRituals => rituals.Length;
    public bool AllRitualsCompleted { get; private set; }

    // Events for other systems such as enemy AI and UI
    public event Action<int> OnRitualProgressChanged;
    public event Action OnAllRitualsCompleted;

    private void Update()
    {
        // Stop checking once all rituals are completed
        if (AllRitualsCompleted || TotalRituals == 0)
            return;

        int completed = 0;

        // Count all completed rituals
        foreach (GameObject ritual in rituals)
        {
            // Skip any unassigned ritual objects
            if (ritual == null)
                continue;

            // Find the component that implements IRitual
            IRitual currentRitual = ritual.GetComponent<IRitual>();

            if (currentRitual != null && currentRitual.IsCompleted)
                completed++;
        }

        // Notify other systems when ritual progress changes
        if (completed != CompletedRituals)
        {
            CompletedRituals = completed;

            Debug.Log("Rituals completed: " + CompletedRituals
                + "/" + TotalRituals);

            OnRitualProgressChanged?.Invoke(CompletedRituals);
            GameEvents.RaiseTasksUpdated(CompletedRituals, TotalRituals);
        }

        // Check whether every required ritual has been completed
        if (CompletedRituals == TotalRituals)
        {
            AllRitualsCompleted = true;

            Debug.Log("All rituals completed");

            OnAllRitualsCompleted?.Invoke();
        }
    }
}