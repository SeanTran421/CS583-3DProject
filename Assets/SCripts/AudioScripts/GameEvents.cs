using System;

public static class GameEvents
{
    // HUD & Player State
    public static event Action<float, float> OnStaminaChanged;       // (current, max)
    public static event Action<bool> OnExhaustedStateChanged;        // true = heavy breathing
    public static event Action<int, int> OnTasksUpdated;             // (completed, total) -> triggers popup + bell

    // Interaction & Ritual Prompts
    public static event Action<string> OnShowInteractPrompt;         // e.g., "[E] Place Salt" or "[E] Open"
    public static event Action OnHideInteractPrompt;
    public static event Action<string, float> OnShowTutorialPopup;   // (message, duration) e.g., "Hold Shift to Sprint"

    // Ghost / Haunt Tension Events
    public static event Action<float> OnGhostProximityChanged;       // 0.0 (far) to 1.0 (in room) -> drives heartbeat
    public static event Action<float> OnHauntTimerStarted;           // seconds remaining -> triggers clock + visual warning
    public static event Action OnHauntTimerStopped;

    // Game Flow & Endings
    public static event Action<bool> OnGamePaused;                   // true = paused
    public static event Action<bool> OnGameOver;                     // true = Win, false = Died

    // Gameplay Audio Triggers (for teammates' scripts)
    public static event Action OnPlayerFootstep;
    public static event Action OnPlayerSprintStep;
    public static event Action OnFlashlightToggled;
    public static event Action OnObjectPickedUp;
    public static event Action OnObjectDropped;
    public static event Action OnRitualCompleted;
    public static event Action OnPlayerDied;
    public static event Action OnRitualStepCompleted;

    // Broadcast Helpers (Teammates call these)
    public static void RaiseStaminaChanged(float current, float max) => OnStaminaChanged?.Invoke(current, max);
    public static void RaiseExhausted(bool isExhausted) => OnExhaustedStateChanged?.Invoke(isExhausted);
    public static void RaiseTasksUpdated(int completed, int total) => OnTasksUpdated?.Invoke(completed, total);

    public static void RaiseShowInteract(string prompt) => OnShowInteractPrompt?.Invoke(prompt);
    public static void RaiseHideInteract() => OnHideInteractPrompt?.Invoke();
    public static void RaiseTutorialPopup(string msg, float duration = 3f) => OnShowTutorialPopup?.Invoke(msg, duration);

    public static void RaiseGhostProximity(float intensity01) => OnGhostProximityChanged?.Invoke(intensity01);
    public static void RaiseHauntTimerStarted(float seconds) => OnHauntTimerStarted?.Invoke(seconds);
    public static void RaiseHauntTimerStopped() => OnHauntTimerStopped?.Invoke();

    public static void RaiseGamePaused(bool isPaused) => OnGamePaused?.Invoke(isPaused);
    public static void RaiseGameOver(bool didWin) => OnGameOver?.Invoke(didWin);

    public static void RaiseFootstep(bool isSprinting)
    {
        if (isSprinting) OnPlayerSprintStep?.Invoke();
        else OnPlayerFootstep?.Invoke();
    }
    public static void RaiseFlashlightToggled() => OnFlashlightToggled?.Invoke();
    public static void RaiseObjectPickedUp() => OnObjectPickedUp?.Invoke();
    public static void RaiseObjectDropped() => OnObjectDropped?.Invoke();
    public static void RaiseRitualCompleted() => OnRitualCompleted?.Invoke();
    public static void RaisePlayerDied() => OnPlayerDied?.Invoke();
    public static void TriggerRitualStepCompleted() => OnRitualStepCompleted?.Invoke();
}