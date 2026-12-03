using System;
using UnityEngine;


// Optional hook for Itali's AI: anything that makes noise calls Emit().
// The AI can subscribe (NoiseEvents.OnNoise += HearNoise) or ignore it entirely.
// loudness is 0..1.

public static class NoiseEvents
{
    public static event Action<Vector3, float> OnNoise;

    public static void Emit(Vector3 position, float loudness)
    {
        OnNoise?.Invoke(position, Mathf.Clamp01(loudness));
    }
}
