using UnityEngine;

// Handles an individual salt placement location.
public class SaltSpot : MonoBehaviour
{
    // Tracks whether salt has been placed at this spot.
    public bool IsCompleted { get; private set; }

    public void PlaceSalt()
    {
        // Prevent the same spot from being completed twice.
        if (IsCompleted)
            return;

        FindAnyObjectByType<GameAudioListener>()?.PlaySaltShaker();

        IsCompleted = true;

        GameEvents.TriggerRitualStepCompleted();

        // Temporarily change the object's color to show completion.
        // Replace with an actual salt pile later.
        GetComponent<Renderer>().material.color = Color.white;

        Debug.Log("Salt placed successfully");
    }
}