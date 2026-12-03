using System;
using UnityEngine;

public enum Hand { Left, Right }


// The player's two hands. Each holds at most one PickupItem.
// Typical setup: flashlight in one hand, an important item in the other.



public class PlayerHands : MonoBehaviour
{
    [SerializeField] Transform leftAnchor;
    [SerializeField] Transform rightAnchor;

    PickupItem left, right;

    public event Action<Hand, PickupItem> OnHeldChanged; // item is null when a hand empties

    public PickupItem Left => left;
    public PickupItem Right => right;
    public bool HasFreeHand => left == null || right == null;

    public PickupItem Get(Hand hand) => hand == Hand.Left ? left : right;
    public bool IsFree(Hand hand) => Get(hand) == null;

    
    public bool Has(string itemId) => Find(itemId) != null;

    public PickupItem Find(string itemId)
    {
        if (left != null && left.itemId == itemId) return left;
        if (right != null && right.itemId == itemId) return right;
        return null;
    }

    // Picks into the preferred hand if free, otherwise the other one. False if both full.
    public bool TryPickup(PickupItem item, Hand preferred = Hand.Right)
    {
        Hand other = preferred == Hand.Right ? Hand.Left : Hand.Right;
        Hand? target = IsFree(preferred) ? preferred : (IsFree(other) ? other : (Hand?)null);
        if (target == null) return false;

        Set(target.Value, item);
        item.OnPickedUp(AnchorFor(target.Value), target.Value);
        return true;
    }

    // Drops (or throws, if velocity is non-zero) whatever is in that hand.
    public PickupItem Release(Hand hand, Vector3 velocity = default)
    {
        PickupItem item = Get(hand);
        if (item == null) return null;
        Set(hand, null);
        item.OnReleased(velocity);
        return item;
    }

    // Uses up a held item (destroys it). Returns true if one was found.
    public bool Consume(string itemId)
    {
        PickupItem item = Find(itemId);
        if (item == null) return false;
        Hand hand = item.CurrentHand.Value;
        Set(hand, null);
        Destroy(item.gameObject);
        return true;
    }

    void Set(Hand hand, PickupItem item)
    {
        if (hand == Hand.Left) left = item; else right = item;
        OnHeldChanged?.Invoke(hand, item);
    }

    Transform AnchorFor(Hand hand) => hand == Hand.Left ? leftAnchor : rightAnchor;
}