using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


/// Press E to hide, press E again to leave.


public class HidingSpot : MonoBehaviour, IInteractable
{
    [Header("Setup")]
    [SerializeField] string displayName = "table";
    [SerializeField] Transform hidePoint;
    [SerializeField] Transform exitPoint;

    [Header("Feel")]
    [SerializeField] float transitionTime = 0.6f;
    [SerializeField] float yawLimit = 60f;
    [SerializeField] float pitchLimit = 25f;
    [SerializeField] float lookSensitivity = 0.1f;

    [Header("Text")]
    [SerializeField] TextMeshProUGUI leavePromptText;

    // ---- Hooks for the enemy AI (not needed yet) ----
    /// <summary>The spot the player is hiding in right now, or null.</summary>
    public static HidingSpot Active { get; private set; }
    /// <summary>Fires the moment the player starts entering a spot. The AI can check line of sight here.</summary>
    public static event Action<HidingSpot> PlayerEntered;
    public static event Action<HidingSpot> PlayerExited;

    public bool IsOccupied => occupied;

    bool occupied;
    bool settled;          // true only while fully hidden (not mid-transition)
    PlayerInteractor player;
    Transform camT;
    Transform rootT;
    CharacterController cc;
    Vector3 camLocalPos;
    Quaternion camLocalRot;
    float yaw, pitch;
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();

    void Awake()
    {
        if (hidePoint == null || exitPoint == null)
            Debug.LogError($"HidingSpot on {name} needs both a HidePoint and an ExitPoint assigned.", this);

        if (leavePromptText != null) leavePromptText.gameObject.SetActive(false);
    }

    // ---------- IInteractable ----------
    public string GetPrompt(PlayerInteractor p) => occupied ? "" : $"[E] Hide {displayName}";

    public bool CanInteract(PlayerInteractor p) => !occupied && hidePoint != null && exitPoint != null;

    public void Interact(PlayerInteractor p)
    {
        if (!occupied) StartCoroutine(EnterRoutine(p));
    }

    // ---------- Enter / exit ----------
    IEnumerator EnterRoutine(PlayerInteractor p)
    {
        occupied = true;
        settled = false;
        player = p;
        Active = this;
        PlayerEntered?.Invoke(this);

        camT = p.PlayerCamera.transform;
        rootT = p.State.transform;
        cc = rootT.GetComponent<CharacterController>();
        camLocalPos = camT.localPosition;
        camLocalRot = camT.localRotation;

        p.State.SetControlMode(ControlMode.Hidden);   // freezes normal movement/look

        // Move the body under the furniture, but keep the camera where it is so nothing visibly jumps.
        Vector3 startPos = camT.position;
        Quaternion startRot = camT.rotation;
        HideBody();                                          // so the camera can't see the model under the table
        Teleport(hidePoint.position, hidePoint.rotation);   // leaves the CharacterController disabled
        camT.SetPositionAndRotation(startPos, startRot);

        yield return Tween(hidePoint.position, hidePoint.rotation);

        yaw = 0f;
        pitch = 0f;
        settled = true;

        if (leavePromptText != null)
        {
            leavePromptText.text = "[E] Leave";
            leavePromptText.gameObject.SetActive(true);
        }
    }

    IEnumerator ExitRoutine()
    {
        settled = false;

        if (leavePromptText != null) leavePromptText.gameObject.SetActive(false);

        Vector3 startPos = camT.position;
        Quaternion startRot = camT.rotation;
        Teleport(exitPoint.position, exitPoint.rotation);
        camT.SetPositionAndRotation(startPos, startRot);

        // Where the camera normally sits on the player
        Transform par = camT.parent;
        Vector3 targetPos = par != null ? par.TransformPoint(camLocalPos) : camLocalPos;
        Quaternion targetRot = par != null ? par.rotation * camLocalRot : camLocalRot;

        yield return Tween(targetPos, targetRot);

        if (cc != null) cc.enabled = true;
        ShowBody();
        occupied = false;
        Active = null;
        player.State.SetControlMode(ControlMode.Gameplay);
        PlayerExited?.Invoke(this);
    }

    IEnumerator Tween(Vector3 toPos, Quaternion toRot)
    {
        Vector3 fromPos = camT.position;
        Quaternion fromRot = camT.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, transitionTime);
            float s = Mathf.SmoothStep(0f, 1f, t);
            camT.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, s), Quaternion.Slerp(fromRot, toRot, s));
            yield return null;
        }
        camT.SetPositionAndRotation(toPos, toRot);
    }

    /// <summary>
    /// Turns off every visible part of the player model (meshes, shadows included) while hiding.
    /// Held items are left alone so the player still "has" them in hand.
    /// Only renderers that were visible are touched, and only those get turned back on.
    /// </summary>
    void HideBody()
    {
        hiddenRenderers.Clear();
        foreach (Renderer r in rootT.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (r.GetComponentInParent<PickupItem>() != null) continue;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }
    }

    void ShowBody()
    {
        foreach (Renderer r in hiddenRenderers)
            if (r != null) r.enabled = true;
        hiddenRenderers.Clear();
    }

    /// <summary>Moves the player's body (X/Z and facing only). Disables the CharacterController so it can't block the move.</summary>
    void Teleport(Vector3 worldPos, Quaternion worldRot)
    {
        if (cc != null) cc.enabled = false;
        rootT.position = new Vector3(worldPos.x, rootT.position.y, worldPos.z);
        rootT.rotation = Quaternion.Euler(0f, worldRot.eulerAngles.y, 0f);
        Physics.SyncTransforms();
    }

    // ---------- While hidden ----------
    void Update()
    {
        // Exit is handled here because PlayerInteractor is paused outside Gameplay mode.
        if (occupied && settled && InteractionInput.Interact)
            StartCoroutine(ExitRoutine());
    }

    void LateUpdate()
    {
        if (!occupied || !settled) return;

        Vector2 look = InteractionInput.LookDelta;
        yaw = Mathf.Clamp(yaw + look.x * lookSensitivity, -yawLimit, yawLimit);
        pitch = Mathf.Clamp(pitch - look.y * lookSensitivity, -pitchLimit, pitchLimit);

        camT.SetPositionAndRotation(hidePoint.position, hidePoint.rotation * Quaternion.Euler(pitch, yaw, 0f));
    }

    void OnDrawGizmosSelected()
    {
        if (hidePoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(hidePoint.position, 0.08f);
            Gizmos.DrawRay(hidePoint.position, hidePoint.forward * 0.6f);
        }
        if (exitPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(exitPoint.position, 0.2f);
            Gizmos.DrawRay(exitPoint.position, exitPoint.forward * 0.6f);
        }
    }
}
