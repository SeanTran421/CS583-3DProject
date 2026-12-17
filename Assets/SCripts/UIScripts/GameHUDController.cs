using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameHUDController : MonoBehaviour
{
    [Header("Teammate References")]
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerInteractor _playerInteractor;

    [Header("HUD Elements")]
    [SerializeField] private Slider _staminaBar;
    [SerializeField] private GameObject _cursorDot;
    [SerializeField] private TMP_Text _interactPromptText;   // e.g., "[E] Open"
    [SerializeField] private TMP_Text _popupBannerText;      // "Tasks Left: 3" or "Hold shift to sprint"

    [Header("Popup Fade Settings")]
    [SerializeField] private float _fadeInDuration = 0.35f;
    [SerializeField] private float _fadeOutDuration = 0.5f;

    [Header("Haunt / Clock Visual Warning")]
    [SerializeField] private CanvasGroup _hauntVignette;
    [SerializeField] private TMP_Text _hauntWarningText;
    [SerializeField] private float hauntWarningDelay = 5f;

    [Header("Menus & End Screens")]
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private GameObject _deathPanel;         // Red "You died." + Retry/Quit
    [SerializeField] private GameObject _winPanel;
    [SerializeField] private float winPanelDelay = 5f;

    [Header("Pause & Controls UI")]
    [SerializeField] private GameObject pauseMainGroup; // holds Resume, Controls, Quit buttons
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private MonoBehaviour playerLookScript;

    [Header("Ritual HUD")]
    [SerializeField] private TextMeshProUGUI ritualsLeftText;
    [SerializeField] private RitualManager ritualManager;

    [Header("Intro Popup")]
    [SerializeField] private GameObject introPopupPanel;

    [Header("Audio")]
    [SerializeField] private AudioSource ambientSource;

    private CanvasGroup _bannerCanvasGroup;
    private Coroutine _popupRoutine;
    private Coroutine _hauntRoutine;
    private Coroutine _winDelayRoutine;
    private Coroutine _hauntWarningDelayRoutine;

    private void Awake()
    {
        if (!_playerState) _playerState = FindAnyObjectByType<PlayerState>();
        if (!_playerInteractor) _playerInteractor = FindAnyObjectByType<PlayerInteractor>();

        if (_popupBannerText)
        {
            _bannerCanvasGroup = _popupBannerText.GetComponent<CanvasGroup>();
            if (!_bannerCanvasGroup)
                _bannerCanvasGroup = _popupBannerText.gameObject.AddComponent<CanvasGroup>();
            _bannerCanvasGroup.alpha = 0f;
            _popupBannerText.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (_interactPromptText)
        {
            _interactPromptText.text = "";
            _interactPromptText.gameObject.SetActive(false);
        }

        // Stamina bar starts hidden until Shift is held
        if (_staminaBar) _staminaBar.gameObject.SetActive(false);

        if (ritualManager == null)
            ritualManager = FindAnyObjectByType<RitualManager>();

        if (ritualManager != null)
        {
            // Initialize UI at start (e.g., "Rituals Left: 3")
            UpdateRitualsLeft(ritualManager.TotalRituals - ritualManager.CompletedRituals, ritualManager.TotalRituals);

            // Subscribe to updates
            ritualManager.OnRitualProgressChanged += HandleRitualProgress;
            ritualManager.OnAllRitualsCompleted += ShowWinPanel;
        }

        if (introPopupPanel != null)
        {
            introPopupPanel.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void OnDestroy()
    {
        if (ritualManager != null)
        {
            ritualManager.OnRitualProgressChanged -= HandleRitualProgress;
            ritualManager.OnAllRitualsCompleted -= ShowWinPanel;
        }
    }

    private void HandleRitualProgress(int completedCount)
    {
        int remaining = ritualManager.TotalRituals - completedCount;
        UpdateRitualsLeft(remaining, ritualManager.TotalRituals);

        if (completedCount == 1 || completedCount == 3)
        {
            if (_hauntWarningDelayRoutine != null)
                StopCoroutine(_hauntWarningDelayRoutine);

            _hauntWarningDelayRoutine = StartCoroutine(TriggerHauntWarningAfterDelay());
        }
    }

    private void OnEnable()
    {
        if (_playerState != null)
        {
            _playerState.OnCaught += HandlePlayerCaught;
            _playerState.OnModeChanged += HandleControlModeChanged;
        }
        if (_playerInteractor != null)
        {
            _playerInteractor.OnPromptChanged += UpdateInteractPrompt;
        }

        GameEvents.OnStaminaChanged += UpdateStamina;
        GameEvents.OnTasksUpdated += HandleTasksUpdated;
        GameEvents.OnShowInteractPrompt += ShowInteract;
        GameEvents.OnHideInteractPrompt += HideInteract;
        GameEvents.OnShowTutorialPopup += ShowTemporaryBanner;
        GameEvents.OnHauntTimerStarted += StartHauntVisual;
        GameEvents.OnHauntTimerStopped += StopHauntVisual;
        GameEvents.OnGamePaused += TogglePause;
        GameEvents.OnGameOver += ShowEndScreen;
        GameEvents.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        if (_playerState != null)
        {
            _playerState.OnCaught -= HandlePlayerCaught;
            _playerState.OnModeChanged -= HandleControlModeChanged;
        }
        if (_playerInteractor != null)
        {
            _playerInteractor.OnPromptChanged -= UpdateInteractPrompt;
        }

        GameEvents.OnStaminaChanged -= UpdateStamina;
        GameEvents.OnTasksUpdated -= HandleTasksUpdated;
        GameEvents.OnShowInteractPrompt -= ShowInteract;
        GameEvents.OnHideInteractPrompt -= HideInteract;
        GameEvents.OnShowTutorialPopup -= ShowTemporaryBanner;
        GameEvents.OnHauntTimerStarted -= StartHauntVisual;
        GameEvents.OnHauntTimerStopped -= StopHauntVisual;
        GameEvents.OnGamePaused -= TogglePause;
        GameEvents.OnGameOver -= ShowEndScreen;
        GameEvents.OnGameOver -= HandleGameOver;
    }

    // Called by PlayerHudHelper when Shift is pressed or released
    public void SetStaminaBarVisible(bool visible)
    {
        if (_staminaBar && _staminaBar.gameObject.activeSelf != visible)
            _staminaBar.gameObject.SetActive(visible);
    }

    private void HandleControlModeChanged(ControlMode mode)
    {
        bool showCrosshair = mode == ControlMode.Gameplay || mode == ControlMode.Hidden;
        if (_cursorDot) _cursorDot.SetActive(showCrosshair);
        if (!showCrosshair && _interactPromptText) _interactPromptText.gameObject.SetActive(false);
    }

    private void UpdateInteractPrompt(string prompt)
    {
        if (!_interactPromptText) return;
        _interactPromptText.text = prompt ?? "";
        _interactPromptText.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
    }

    private void HandlePlayerCaught()
    {
        Debug.Log($"2. GameHUDController HandlePlayerCaught fired! deathPanel assigned={_deathPanel != null}");
        GameEvents.RaisePlayerDied();
        ShowEndScreen(false);
    }

    private void UpdateStamina(float current, float max)
    {
        if (_staminaBar) _staminaBar.value = max > 0 ? current / max : 0f;
    }

    // Triggered only when a task is completed; displays remaining count
    private void HandleTasksUpdated(int completed, int total)
    {
        int remaining = Mathf.Max(0, total - completed);
        ShowTemporaryBanner($"Rituals Left: {remaining}", 3.5f);
    }

    private void ShowInteract(string prompt)
    {
        if (!_interactPromptText) return;
        _interactPromptText.text = prompt;
        _interactPromptText.gameObject.SetActive(true);
    }

    private void HideInteract()
    {
        if (_interactPromptText) _interactPromptText.gameObject.SetActive(false);
    }

    private void ShowTemporaryBanner(string message, float holdDuration)
    {
        if (!_popupBannerText || !_bannerCanvasGroup) return;
        if (_popupRoutine != null) StopCoroutine(_popupRoutine);
        _popupRoutine = StartCoroutine(BannerFadeRoutine(message, holdDuration));
    }

    private IEnumerator BannerFadeRoutine(string message, float holdDuration)
    {
        _popupBannerText.text = message;
        _popupBannerText.gameObject.SetActive(true);

        // Fade In
        float t = 0f;
        while (t < _fadeInDuration)
        {
            t += Time.deltaTime;
            _bannerCanvasGroup.alpha = Mathf.Clamp01(t / _fadeInDuration);
            yield return null;
        }
        _bannerCanvasGroup.alpha = 1f;

        // Hold visible
        yield return new WaitForSeconds(holdDuration);

        // Fade Out
        t = 0f;
        while (t < _fadeOutDuration)
        {
            t += Time.deltaTime;
            _bannerCanvasGroup.alpha = 1f - Mathf.Clamp01(t / _fadeOutDuration);
            yield return null;
        }
        _bannerCanvasGroup.alpha = 0f;
        _popupBannerText.gameObject.SetActive(false);
    }

    private void StartHauntVisual(float warningSeconds)
    {
        if (_hauntRoutine != null) StopCoroutine(_hauntRoutine);
        _hauntRoutine = StartCoroutine(HauntPulseRoutine(warningSeconds));
    }

    private void StopHauntVisual()
    {
        if (_hauntRoutine != null)
        {
            StopCoroutine(_hauntRoutine);
            _hauntRoutine = null;
        }

        if (_hauntVignette) _hauntVignette.alpha = 0f;
        if (_hauntWarningText) _hauntWarningText.gameObject.SetActive(false);
    }

    private IEnumerator HauntPulseRoutine(float warningSeconds)
    {
        float remaining = warningSeconds;
        if (_hauntWarningText) _hauntWarningText.gameObject.SetActive(true);

        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            if (_hauntVignette)
                _hauntVignette.alpha = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI));

            yield return null;
        }
        GameEvents.RaiseHauntTimerStopped();
        FindAnyObjectByType<EventManager>()?.StartHaunt();
    }

    private void TogglePause(bool isPaused)
    {
        if (introPopupPanel != null && introPopupPanel.activeSelf) return;

        if (_playerState != null && _playerState.IsDead) return;

        if (_pausePanel) _pausePanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;

        if (isPaused)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (_playerState != null)
        {
            bool freeCursor = _playerState.Mode == ControlMode.Minigame || _playerState.Mode == ControlMode.Dead;
            Cursor.lockState = freeCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = freeCursor;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ShowEndScreen(bool didWin)
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (_pausePanel) _pausePanel.SetActive(false);
        if (_cursorDot) _cursorDot.SetActive(false);
        if (playerLookScript) playerLookScript.enabled = false;

        if (didWin && _winPanel) _winPanel.SetActive(true);
        else if (!didWin && _deathPanel) _deathPanel.SetActive(true);
    }

    private IEnumerator ShowWinPanelAfterDelay()
    {
        yield return new WaitForSecondsRealtime(winPanelDelay);
        ShowEndScreen(true);
    }

    private IEnumerator TriggerHauntWarningAfterDelay()
    {
        yield return new WaitForSecondsRealtime(hauntWarningDelay);
        _hauntWarningDelayRoutine = null;
        TriggerHauntWarning();
    }

    private void HandleGameOver(bool didWin)
    {
        if (didWin && ambientSource != null)
            ambientSource.Stop();
    }

    public void ShowDeathPanel() { /* enable DeathPanel, unlock cursor, pause if needed */ }
    public void ShowWinPanel()
    {
        if (_winDelayRoutine != null) return; // Prevents starting twice

        _winDelayRoutine = StartCoroutine(ShowWinPanelAfterDelay());
    }
    public void TriggerHauntWarning()
    {
        float warningSeconds = 10f;
        GameEvents.RaiseHauntTimerStarted(warningSeconds);
    }
    public void UpdateRitualsLeft(int remaining, int total)
    {
        if (ritualsLeftText != null)
        {
            ritualsLeftText.text = $"Rituals Left: {remaining}";
        }
    }

    public void OnResumeButton() => GameEvents.RaiseGamePaused(false);
    public void OnRetryButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void OnQuitToMenuButton()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void OpenControls()
    {
        if (pauseMainGroup != null) pauseMainGroup.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(true);
    }

    public void CloseControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (pauseMainGroup != null) pauseMainGroup.SetActive(true);
    }

    public void PauseGame()
    {
        _pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (playerLookScript != null)
            playerLookScript.enabled = false;
    }

    public void ResumeGame()
    {
        CloseControls(); // keeps controls submenu from sticking open
        _pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerLookScript != null)
            playerLookScript.enabled = true;
    }

    public void CloseIntroPopup()
    {
        if (introPopupPanel != null)
            introPopupPanel.SetActive(false);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}