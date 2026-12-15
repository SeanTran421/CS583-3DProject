using UnityEngine;

// Tracks the completion of the overall holy water ritual
public class HolyWaterRitual : MonoBehaviour, IRitual
{
    // Assign all required holy water spots through the Inspector
    // The number of spots can be changed without modifying the script
    [SerializeField] private HolyWaterSpot[] holyWaterSpots;

    public bool IsCompleted { get; private set; }

    private void Update()
    {
        // Stop checking if the ritual is completed or has no assigned spots
        if (IsCompleted || holyWaterSpots.Length == 0)
            return;

        // Check whether every required holy water spot has been completed
        foreach (HolyWaterSpot spot in holyWaterSpots)
        {
            if (spot == null || !spot.IsCompleted)
                return;
        }

        // All required holy water spots have been completed
        IsCompleted = true;

        Debug.Log("Holy water ritual completed");
    }
}
