using UnityEngine;

// Tracks the number of dolls burned in the fireplace
public class DollRitual : MonoBehaviour, IRitual
{
    // Number of dolls required to complete the ritual
    [SerializeField] private int requiredDolls = 3;

    public int DollsBurned { get; private set; }
    public bool IsCompleted { get; private set; }

    // Called by SimpleInteractable when a doll is burned.
    public void BurnDoll()
    {
        // Prevent progress after the ritual is completed
        if (IsCompleted)
            return;

        DollsBurned++;

        FindAnyObjectByType<GameAudioListener>()?.PlayBurnDoll();

        GameEvents.TriggerRitualStepCompleted();

        Debug.Log("Dolls burned: " + DollsBurned + "/" + requiredDolls);

        // Check whether all required dolls have been burned
        if (DollsBurned >= requiredDolls)
        {
            IsCompleted = true;

            // Temporary visual indicator for ritual completion
            // Remove when final visuals are implemented
            // GetComponent<Renderer>().material.color = Color.green;

            // Disable further interactions with the fireplace
            GetComponent<SimpleInteractable>().enabled = false;
            GetComponent<Collider>().enabled = false;

            Debug.Log("Doll ritual completed");
        }
    }
}