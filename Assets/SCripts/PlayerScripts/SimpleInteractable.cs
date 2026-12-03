using System;
using UnityEngine;
using UnityEngine.Events;


/// Claude-made interactable you can configure in the Inspector, no code needed.
/// Good for testing, and a starting point for Jordan's ritual objects (salt spots, fireplace, etc.).
///
/// Example: a fireplace.  prompt = "Burn doll",  requiredItemId = "doll",  consumeItem = true,
///          then hook onInteract to whatever the ritual should do.
///
/// For anything more complex, copy this and write your own IInteractable.

public class SimpleInteractable : MonoBehaviour, IInteractable
{
    [Header("Prompt")]
    [SerializeField] string prompt = "Use";
    [SerializeField] string missingItemPrompt = "You need something for this";

    [Header("Requirements")]
    [Tooltip("Leave empty for none. Must be held in either hand.")]
    [SerializeField] string requiredItemId = "";
    [SerializeField] bool consumeItem = false;
    [SerializeField] bool oneShot = false;

    [Header("Result")]
    [SerializeField] UnityEvent onInteract;

    /// <summary>Code-side alternative to the UnityEvent.</summary>
    public event Action<PlayerInteractor> Interacted;

    bool used;

    bool HasRequirement(PlayerInteractor player) =>
        string.IsNullOrEmpty(requiredItemId) || player.Hands.Has(requiredItemId);

    public string GetPrompt(PlayerInteractor player)
    {
        if (oneShot && used) return "";
        return HasRequirement(player) ? $"[E] {prompt}" : missingItemPrompt;
    }

    public bool CanInteract(PlayerInteractor player) =>
        !(oneShot && used) && HasRequirement(player);

    public void Interact(PlayerInteractor player)
    {
        if (consumeItem && !string.IsNullOrEmpty(requiredItemId))
            player.Hands.Consume(requiredItemId);

        used = true;
        onInteract?.Invoke();
        Interacted?.Invoke(player);
    }
}