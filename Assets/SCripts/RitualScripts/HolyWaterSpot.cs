using UnityEngine;

// Handles an individual holy water placement location
public class HolyWaterSpot : MonoBehaviour
{
    // Tracks whether holy water has been used at this spot
    public bool IsCompleted { get; private set; }

    // Called by SimpleInteractable when the player uses holy water
    public void PlaceHolyWater()
    {
        // Prevent the same spot from being completed twice
        if (IsCompleted)
            return;

        FindAnyObjectByType<GameAudioListener>()?.PlaySprayWater();

        IsCompleted = true;

        GameEvents.TriggerRitualStepCompleted();

        // Temporary visual indicator for a completed holy water spot
        GetComponent<Renderer>().material.color = Color.cyan;

        Debug.Log("Holy water placed successfully");
    }
}