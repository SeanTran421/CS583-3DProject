using System;
using UnityEngine;

// Each frame this component on the camera looks at what's in the center of the
// screen, finds an IInteractable, shows its prompt, and triggers it on E.
// Also handles dropping and throwing held items.

public class PlayerInteractor : MonoBehaviour
{
    [Header("References (auto-found if left empty)")]
    [SerializeField] Camera playerCamera;
    [SerializeField] PlayerState state;
    [SerializeField] PlayerHands hands;

    [Header("Interaction")]
    [SerializeField] float interactDistance = 2.5f;
    [SerializeField] LayerMask interactMask = ~0;

    [Header("Throwing")]
    [SerializeField] float dropForwardSpeed = 1.5f;
    [SerializeField] float throwSpeed = 8f;

    public PlayerHands Hands => hands;
    public PlayerState State => state;
    public Camera PlayerCamera => playerCamera;

    public IInteractable Current { get; private set; }
    public string CurrentPrompt { get; private set; } = "";

    // Fires whenever the on-screen prompt text changes ("" means hide it)
    public event Action<string> OnPromptChanged;

    readonly RaycastHit[] hitBuffer = new RaycastHit[8];

    void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;
        if (state == null) state = GetComponentInParent<PlayerState>();
        if (hands == null) hands = GetComponentInChildren<PlayerHands>();
        if (hands == null) hands = GetComponentInParent<PlayerHands>();

        if (playerCamera == null || state == null || hands == null)
            Debug.LogError("PlayerInteractor is missing a Camera, PlayerState, or PlayerHands.", this);
    }

    void Update()
    {
        if (state == null || hands == null || playerCamera == null) return;

        if (!state.CanInteract)
        {
            SetCurrent(null);
            return;
        }

        SetCurrent(FindInteractable());

        if (InteractionInput.Interact && Current != null && Current.CanInteract(this))
            Current.Interact(this);

        HandleDropAndThrow();
    }

    IInteractable FindInteractable()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int count = Physics.RaycastNonAlloc(ray, hitBuffer, interactDistance, interactMask,
                                            QueryTriggerInteraction.Collide);

        // pick the nearest hit that isn't part of the player
        float best = float.MaxValue;
        Collider bestCollider = null;
        for (int i = 0; i < count; i++)
        {
            Collider c = hitBuffer[i].collider;
            if (c.transform.IsChildOf(transform.root)) continue;
            if (hitBuffer[i].distance < best)
            {
                best = hitBuffer[i].distance;
                bestCollider = c;
            }
        }

        // The nearest thing blocks the view: if it isn't interactable, nothing is.
        return bestCollider != null ? bestCollider.GetComponentInParent<IInteractable>() : null;
    }

    void SetCurrent(IInteractable next)
    {
        Current = next;
        string prompt = next != null ? next.GetPrompt(this) ?? "" : "";
        if (prompt != CurrentPrompt)
        {
            CurrentPrompt = prompt;
            OnPromptChanged?.Invoke(prompt);
        }
    }

    void HandleDropAndThrow()
    {
        Vector3 fwd = playerCamera.transform.forward;

        if (InteractionInput.DropRight) hands.Release(Hand.Right, fwd * dropForwardSpeed);
        if (InteractionInput.DropLeft) hands.Release(Hand.Left, fwd * dropForwardSpeed);
        if (InteractionInput.ThrowRight) hands.Release(Hand.Right, fwd * throwSpeed);
    }
}