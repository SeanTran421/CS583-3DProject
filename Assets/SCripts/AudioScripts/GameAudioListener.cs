using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameAudioListener : MonoBehaviour
{
    [Header("Teammate References (Auto-found if left empty)")]
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerInteractor _playerInteractor;
    [SerializeField] private CharacterController _controller;

    [Header("Audio Sources (Assign 5 separate AudioSources)")]
    [SerializeField] private AudioSource _sfxSource;          // One-shots (clicks, footsteps)
    [SerializeField] private AudioSource _ambienceSource;     // Loop: Ambience
    [SerializeField] private AudioSource _ghostComingSource;  // Loop: Ghost_coming
    [SerializeField] private AudioSource _heartbeatSource;    // Loop: Heartbeat
    [SerializeField] private AudioSource _lowStaminaSource;   // Loop: Low_stamina

    [Header("Loop Clips")]
    [SerializeField] private AudioClip _ambienceClip;
    [SerializeField] private AudioClip _ghostComingClip;
    [SerializeField] private AudioClip _heartbeatClip;
    [SerializeField] private AudioClip _lowStaminaClip;
    [SerializeField] private AudioClip _youDiedLoopClip;      // Plays on Death Panel after Ghost_attack

    [Header("One-Shot Clips")]
    [SerializeField] private AudioClip _flashlightClickClip;
    [SerializeField] private AudioClip _ghostAttackClip;
    [SerializeField] private AudioClip _itemDropClip;
    [SerializeField] private AudioClip _itemPickupClip;
    [SerializeField] private AudioClip _quitButtonClip;
    [SerializeField] private AudioClip _ritualCompleteClip;
    [SerializeField] private AudioClip _sprintStepClip;
    [SerializeField] private AudioClip _toggleClip;
    [SerializeField] private AudioClip _walkStepClip;
    [SerializeField] private AudioClip _winSoundClip;

    [Header("Footstep & Volume Tuning")]
    [SerializeField] private float _walkStepInterval = 0.52f;
    [SerializeField] private float _sprintStepInterval = 0.34f;
    [SerializeField, Range(0f, 1f)] private float _sfxVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _hauntLoopVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float _lowStaminaVolume = 0.65f;

    private float _stepTimer;
    private bool _isExhausted;
    private bool _isPaused;
    private bool _gameEnded;
    private Coroutine _deathAudioRoutine;

    private void Awake()
    {
        if (!_playerState) _playerState = FindAnyObjectByType<PlayerState>();
        if (!_playerInteractor) _playerInteractor = FindAnyObjectByType<PlayerInteractor>();
        if (!_controller)
        {
            _controller = _playerState != null
                ? _playerState.GetComponent<CharacterController>()
                : FindAnyObjectByType<CharacterController>();
        }

        // Ignore AudioListener.pause so You_died loop and Quit_button still play when Time.timeScale = 0
        if (_sfxSource) _sfxSource.ignoreListenerPause = true;
        if (_ambienceSource) _ambienceSource.ignoreListenerPause = true;

        InitLoop(_ambienceSource, _ambienceClip, _ambienceVolume, playNow: true);
        InitLoop(_ghostComingSource, _ghostComingClip, _hauntLoopVolume, playNow: false);
        InitLoop(_heartbeatSource, _heartbeatClip, _hauntLoopVolume, playNow: false);
        InitLoop(_lowStaminaSource, _lowStaminaClip, _lowStaminaVolume, playNow: false);
    }

    private void OnEnable()
    {
        GameEvents.OnExhaustedStateChanged += HandleExhausted;
        GameEvents.OnHauntTimerStarted += HandleHauntStarted;
        GameEvents.OnHauntTimerStopped += HandleHauntStopped;
        GameEvents.OnRitualCompleted += PlayRitualComplete;
        GameEvents.OnPlayerDied += HandlePlayerDied;
        GameEvents.OnGameOver += HandleGameOver;
        GameEvents.OnGamePaused += HandleGamePaused;
    }

    private void OnDisable()
    {
        GameEvents.OnExhaustedStateChanged -= HandleExhausted;
        GameEvents.OnHauntTimerStarted -= HandleHauntStarted;
        GameEvents.OnHauntTimerStopped -= HandleHauntStopped;
        GameEvents.OnRitualCompleted -= PlayRitualComplete;
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        GameEvents.OnGameOver -= HandleGameOver;
        GameEvents.OnGamePaused -= HandleGamePaused;
    }

    private void Update()
    {
        if (_isPaused || _gameEnded || _controller == null) return;
        if (_playerState != null && (_playerState.IsDead || _playerState.Mode == ControlMode.Minigame))
            return;

        UpdateFootsteps();
    }

    private void UpdateFootsteps()
    {
        float horizontalSpeed = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude;
        if (!_controller.isGrounded || horizontalSpeed < 0.5f)
        {
            _stepTimer = 0f;
            return;
        }

        bool shiftHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        bool isSprinting = shiftHeld && !_isExhausted;

        _stepTimer -= Time.deltaTime;
        if (_stepTimer <= 0f)
        {
            AudioClip stepClip = isSprinting ? _sprintStepClip : _walkStepClip;
            PlayOneShot(stepClip, isSprinting ? 0.85f : 0.65f);
            _stepTimer = isSprinting ? _sprintStepInterval : _walkStepInterval;
        }
    }

    private void InitLoop(AudioSource source, AudioClip clip, float volume, bool playNow)
    {
        if (!source) return;
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = volume;
        if (playNow && clip != null)
            source.Play();
    }

    private void PlayOneShot(AudioClip clip, float scale = 1f)
    {
        if (_sfxSource && clip)
            _sfxSource.PlayOneShot(clip, _sfxVolume * scale);
    }

    // Event Handlers

    private void HandleExhausted(bool exhausted)
    {
        _isExhausted = exhausted;
        if (!_lowStaminaSource || !_lowStaminaClip) return;

        if (exhausted && !_gameEnded)
        {
            if (!_lowStaminaSource.isPlaying) _lowStaminaSource.Play();
        }
        else
        {
            _lowStaminaSource.Stop();
        }
    }

    private void HandleHauntStarted(float warningSeconds)
    {
        if (_gameEnded) return;

        if (_ghostComingSource && _ghostComingClip && !_ghostComingSource.isPlaying)
            _ghostComingSource.Play();

        if (_heartbeatSource && _heartbeatClip && !_heartbeatSource.isPlaying)
            _heartbeatSource.Play();
    }

    private void HandleHauntStopped()
    {
        if (_ghostComingSource) _ghostComingSource.Stop();
        if (_heartbeatSource) _heartbeatSource.Stop();
    }

    private void HandlePlayerDied()
    {
        if (_gameEnded) return;
        _gameEnded = true;

        StopGameplayLoops();

        if (_deathAudioRoutine != null) StopCoroutine(_deathAudioRoutine);
        _deathAudioRoutine = StartCoroutine(DeathAudioSequence());
    }

    private IEnumerator DeathAudioSequence()
    {
        // Ghost_attack plays immediately when caught
        float attackDelay = 0f;
        if (_ghostAttackClip)
        {
            PlayOneShot(_ghostAttackClip, 1f);
            attackDelay = Mathf.Min(_ghostAttackClip.length, 1.2f);
        }

        if (attackDelay > 0f)
            yield return new WaitForSecondsRealtime(attackDelay);

        // Transition into You_died loop on the Death Panel
        if (_ambienceSource && _youDiedLoopClip)
        {
            _ambienceSource.clip = _youDiedLoopClip;
            _ambienceSource.volume = _ambienceVolume;
            _ambienceSource.loop = true;
            _ambienceSource.Play();
        }
    }

    private void HandleGameOver(bool didWin)
    {
        if (!didWin)
        {
            HandlePlayerDied();
            return;
        }

        if (_gameEnded) return;
        _gameEnded = true;

        StopGameplayLoops();
        PlayOneShot(_winSoundClip, 1f);
    }

    private void HandleGamePaused(bool isPaused)
    {
        _isPaused = isPaused;
        if (isPaused)
        {
            if (_ghostComingSource) _ghostComingSource.Pause();
            if (_heartbeatSource) _heartbeatSource.Pause();
            if (_lowStaminaSource) _lowStaminaSource.Pause();
        }
        else
        {
            if (_ghostComingSource && _ghostComingSource.time > 0f) _ghostComingSource.UnPause();
            if (_heartbeatSource && _heartbeatSource.time > 0f) _heartbeatSource.UnPause();
            if (_lowStaminaSource && _isExhausted) _lowStaminaSource.UnPause();
        }
    }

    private void StopGameplayLoops()
    {
        if (_ambienceSource) _ambienceSource.Stop();
        if (_ghostComingSource) _ghostComingSource.Stop();
        if (_heartbeatSource) _heartbeatSource.Stop();
        if (_lowStaminaSource) _lowStaminaSource.Stop();
    }

    // Public Hooks (Wire to UI Buttons, Flashlight, or Item Scripts)

    public void PlayRitualComplete() => PlayOneShot(_ritualCompleteClip, 1f);
    public void PlayFlashlightClick() => PlayOneShot(_flashlightClickClip, 0.85f);
    public void PlayItemPickup() => PlayOneShot(_itemPickupClip, 0.9f);
    public void PlayItemDrop() => PlayOneShot(_itemDropClip, 0.9f);
    public void PlayQuitButton() => PlayOneShot(_quitButtonClip, 1f);
    public void PlayToggle() => PlayOneShot(_toggleClip, 0.9f);
    private bool _musicEnabled = true;
    private bool _allAudioEnabled = true;

    // Optional UI Toggle hooks for Pause Menu (Master Audio & BG Ambience)
    public void SetMasterAudioEnabled(bool enabled)
    {
        AudioListener.volume = enabled ? 1f : 0f;
        PlayToggle();
    }

    public void SetBackgroundMusicEnabled(bool enabled)
    {
        if (_ambienceSource) _ambienceSource.mute = !enabled;
        PlayToggle();
    }

    public void ToggleMusic() => ToggleMusic(!_musicEnabled);
    public void ToggleMusic(bool enabled)
    {
        _musicEnabled = enabled;
        if (_ambienceSource) _ambienceSource.mute = !_musicEnabled;
        PlayToggle();
    }

    public void ToggleAllAudio() => ToggleAllAudio(!_allAudioEnabled);
    public void ToggleAllAudio(bool enabled)
    {
        _allAudioEnabled = enabled;
        AudioListener.volume = _allAudioEnabled ? 1f : 0f;
        PlayToggle();
    }

    public void PlayUIClick()
    {
        PlayOneShot(_toggleClip, 0.9f);
    }

    public void PlayUIClick(AudioClip clip)
    {
        PlayOneShot(clip != null ? clip : _toggleClip, 0.9f);
    }

    private void OnDestroy()
    {
        StopAllAudioCleanly();
    }

    private void OnApplicationQuit()
    {
        StopAllAudioCleanly();
    }

    private void StopAllAudioCleanly()
    {
        if (_sfxSource) _sfxSource.Stop();
        if (_ambienceSource) _ambienceSource.Stop();
        if (_ghostComingSource) _ghostComingSource.Stop();
        if (_heartbeatSource) _heartbeatSource.Stop();
        if (_lowStaminaSource) _lowStaminaSource.Stop();
    }
}