using UnityEngine;


// Put this on anything the player can pick up and hold: flashlight, salt, holy water, etc.
// itemId is how rituals identify it (e.g. "salt", "holy_water", "doll", "flashlight").

public class PickupItem : MonoBehaviour, IInteractable
{
    [Header("Identity")]
    public string itemId = "item";
    public string displayName = "Item";

    [Header("How it sits in the hand")]
    public Vector3 heldLocalPosition = Vector3.zero;
    public Vector3 heldLocalEuler = Vector3.zero;

    [Header("Noise when it hits the floor")]
    [Range(0f, 1f)] public float noiseLoudness = 0.6f;
    public float minImpactSpeed = 2f;

    public bool IsHeld { get; private set; }
    public Hand? CurrentHand { get; private set; }

    Rigidbody rb;
    Collider[] colliders;
    Transform originalParent;
    float releasedAt;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        originalParent = transform.parent;
    }

    //  IInteractable 
    public string GetPrompt(PlayerInteractor player)
    {
        if (IsHeld) return "";
        return player.Hands.HasFreeHand ? $"[E] Pick up {displayName}" : "Hands full";
    }

    public bool CanInteract(PlayerInteractor player) => !IsHeld && player.Hands.HasFreeHand;

    public void Interact(PlayerInteractor player) => player.Hands.TryPickup(this);

    //  Called by PlayerHands 
    public void OnPickedUp(Transform anchor, Hand hand)
    {
        IsHeld = true;
        CurrentHand = hand;
        if (rb != null) rb.isKinematic = true;
        foreach (var c in colliders) c.enabled = false;

        transform.SetParent(anchor, false);
        transform.localPosition = heldLocalPosition;
        transform.localRotation = Quaternion.Euler(heldLocalEuler);
    }

    public void OnReleased(Vector3 velocity)
    {
        IsHeld = false;
        CurrentHand = null;
        releasedAt = Time.time;

        transform.SetParent(originalParent, true);
        foreach (var c in colliders) c.enabled = true;
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.AddForce(velocity, ForceMode.VelocityChange);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (IsHeld || Time.time - releasedAt < 0.1f) return;
        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;
        NoiseEvents.Emit(transform.position, noiseLoudness * Mathf.Clamp01(speed / 8f));
    }
}