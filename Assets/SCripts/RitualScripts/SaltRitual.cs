using UnityEngine;

public class SaltRitual : MonoBehaviour, IRitual
{
    [SerializeField] private SaltSpot[] saltSpots;

    public bool IsCompleted { get; private set; }

    private void Update()
    {
        // Stop checking if the ritual is completed or has no assigned spots.
        if (IsCompleted || saltSpots.Length == 0)
            return;

        // Check whether every required salt spot has been completed.
        foreach (SaltSpot spot in saltSpots)
        {
            if (spot == null || !spot.IsCompleted)
                return;
        }

        // All required salt spots have been completed.
        IsCompleted = true;

        Debug.Log("Salt ritual completed");
    }
}