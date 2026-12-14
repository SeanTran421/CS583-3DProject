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
    [SerializeField] private TMP_Text _popupBannerText;      // "Tasks Left: 3" or "Hold Shift to Sprint"

    [Header("Haunt / Clock Visual Warning")]
    [SerializeField] private CanvasGroup _hauntVignette;     // Red/dark border image for visual clock warning
    [SerializeField] private TMP_Text _hauntWarningText;     // "Purify the room! 10s"

    [Header("Menus & End Screens")]
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private GameObject _deathPanel;         // Red "You died." + Retry/Quit
    [SerializeField] private GameObject _winPanel;

    private Coroutine _popupRoutine;
    private Coroutine _hauntRoutine;

    private void Awake()
    {
        if (!_playerState) _playerState = FindAnyObjectByType<PlayerState>();
        if (!_playerInteractor) _playerInteractor = FindAnyObjectByType<PlayerInteractor>();
    }

    private void Start()
    {
        if (_interactPromptText) _interactPromptText.text = "";
        ShowTemporaryBanner("Hold Shift to Sprint", 4f);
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
        GameEvents.RaisePlayerDied();
        ShowEndScreen(false);
    }

    private void UpdateStamina(float current, float max)
    {
        if (_staminaBar) _staminaBar.value = max > 0 ? current / max : 0f;
    }

    private void HandleTasksUpdated(int completed, int total)
    {
        int remaining = Mathf.Max(0, total - completed);
        ShowTemporaryBanner($"Tasks Left: {remaining}", 3.5f);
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

    private void ShowTemporaryBanner(string message, float duration)
    {
        if (!_popupBannerText) return;
        if (_popupRoutine != null) StopCoroutine(_popupRoutine);
        _popupRoutine = StartCoroutine(BannerRoutine(message, duration));
    }

    private IEnumerator BannerRoutine(string message, float duration)
    {
        _popupBannerText.text = message;
        _popupBannerText.gameObject.SetActive(true);
        yield return new WaitForSeconds(duration);
        _popupBannerText.gameObject.SetActive(false);
    }

    private void StartHauntVisual(float seconds)
    {
        if (_hauntRoutine != null) StopCoroutine(_hauntRoutine);
        _hauntRoutine = StartCoroutine(HauntPulseRoutine(seconds));
    }

    private void StopHauntVisual()
    {
        if (_hauntRoutine != null) StopCoroutine(_hauntRoutine);
        if (_hauntVignette) _hauntVignette.alpha = 0f;
        if (_hauntWarningText) _hauntWarningText.gameObject.SetActive(false);
    }

    private IEnumerator HauntPulseRoutine(float seconds)
    {
        float remaining = seconds;
        if (_hauntWarningText) _hauntWarningText.gameObject.SetActive(true);

        while (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            if (_hauntVignette)
                _hauntVignette.alpha = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI));

            if (_hauntWarningText)
                _hauntWarningText.text = $"When the clock ticks, you have {Mathf.CeilToInt(remaining)}s left!";

            yield return null;
        }
        StopHauntVisual();
    }

    private void TogglePause(bool isPaused)
    {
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

        if (didWin && _winPanel) _winPanel.SetActive(true);
        else if (!didWin && _deathPanel) _deathPanel.SetActive(true);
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
}