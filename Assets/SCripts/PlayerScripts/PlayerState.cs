using System;
using UnityEngine;

public enum ControlMode
{
    Gameplay,   // normal walking / looking / interacting
    Minigame,   // a ritual puzzle or skill check has taken over (cursor freed, no movement)
    Hidden,     // inside a hiding spot
    Dead        // caught by the ghost
}

// Single source of truth for "what is the player doing right now?"
//
// Teammate usage:
//   Itali (AI):     if (player.IsHidden) ...        player.Caught();
//   Jordan (rituals): player.SetControlMode(ControlMode.Minigame);  ... later ... ControlMode.Gameplay
//   Jess (UI):      player.OnCaught += ShowGameOver;

public class PlayerState : MonoBehaviour
{
    public ControlMode Mode { get; private set; } = ControlMode.Gameplay;

    public bool IsHidden => Mode == ControlMode.Hidden;
    public bool IsDead => Mode == ControlMode.Dead;
    public bool CanMove => Mode == ControlMode.Gameplay;
    public bool CanLook => Mode == ControlMode.Gameplay;   // hiding spots can add limited look later
    public bool CanInteract => Mode == ControlMode.Gameplay;

    public event Action<ControlMode> OnModeChanged;
    public event Action OnCaught;

    void Start() => ApplyCursor();

    public void SetControlMode(ControlMode mode)
    {
        if (IsDead && mode != ControlMode.Dead) return; // no coming back from death
        if (mode == Mode) return;
        Mode = mode;
        ApplyCursor();
        OnModeChanged?.Invoke(mode);
    }

    // Call when the ghost catches the player
    public void Caught()
    {
        if (IsDead) return;
        SetControlMode(ControlMode.Dead);
        OnCaught?.Invoke();
    }

    void ApplyCursor()
    {
        bool freeCursor = Mode == ControlMode.Minigame || Mode == ControlMode.Dead || Time.timeScale == 0f; //From Sean: had to readjust because bugs were not letting the cursor work beginning of MapDraft
        Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = freeCursor;
    }
}