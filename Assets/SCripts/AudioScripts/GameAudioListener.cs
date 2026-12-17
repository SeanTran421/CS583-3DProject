using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameAudioListener : MonoBehaviour
{
    [Header("Teammate References (Auto-found if left empty)")]
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerInteractor _playerInteractor;
    [SerializeField] private CharacterController _controller;
    [SerializeField] private RitualManager _ritualManager;

    [Header("Audio Sources (Assign 5 separate AudioSources)")]
    [SerializeField] private AudioSource _sfxSource;          // One-shots (clicks, footsteps, stings)
    [SerializeField] private AudioSource _ambienceSource;     // Loop: Ambience / You_died
    [SerializeField] private AudioSource _ghostComingSource;  // Loop: Ghost_coming
    [SerializeField] private AudioSource _heartbeatSource;    // Non-looping: Heartbeat
    [SerializeField] private AudioSource _lowStaminaSource;   // Loop: Low_stamina
    [SerializeField] private AudioSource _footstepSource;
    [SerializeField, Range(0f, 1f)] private float _footstepVolume = 0.25f;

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
    [SerializeField] private AudioClip _lightOnClip;
    [SerializeField] private AudioClip _lightOffClip;

    [Header("Footstep & Volume Tuning")]
    [SerializeField] private float _walkStepInterval = 0.52f;
    [SerializeField] private float _sprintStepInterval = 0.34f;
    [SerializeField, Range(0f, 1f)] private float _sfxVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float _ambienceVolume = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _hauntLoopVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float _lowStaminaVolume = 0.65f;

    [Header("Item & Ritual SFX")]
    [SerializeField] private AudioClip itemPickupClip;
    [SerializeField] private AudioClip itemDropClip;
    [SerializeField] private AudioClip sprayPaintClip;
    [SerializeField] private AudioClip sprayWaterClip;
    [SerializeField] private AudioClip burnDollClip;
    [SerializeField] private AudioClip saltShakerClip;

    [Header("Enemy AI SFX")]
    [SerializeField] private AudioSource enemyAudioSource; // 3D spatial AudioSource on the ghost/enemy
    [SerializeField] private AudioClip enemyHauntLoopClip;
    [SerializeField] private AudioClip enemySpottedClip;

    private float _stepTimer;
    private bool _isExhausted;
    private bool _isPaused;
    private bool _gameEnded;
    private bool _musicEnabled = true;
    private bool _allAudioEnabled = true;
    private Coroutine _deathAudioRoutine;

    private void Awake()
    {
        FindSceneReferences();

        if (_sfxSource) _sfxSource.ignoreListenerPause = true;
        if (_ambienceSource) _ambienceSource.ignoreListenerPause = true;

        InitLoop(_ambienceSource, _ambienceClip, _ambienceVolume, loop: true, playNow: true);
        InitLoop(_ghostComingSource, _ghostComingClip, _hauntLoopVolume, loop: true, playNow: false);
        InitLoop(_heartbeatSource, _heartbeatClip, _hauntLoopVolume, loop: false, playNow: false);
        InitLoop(_lowStaminaSource, _lowStaminaClip, _lowStaminaVolume, loop: true, playNow: false);
    }

    private void FindSceneReferences()
    {
        if (!_playerState) _playerState = FindAnyObjectByType<PlayerState>();
        if (!_playerInteractor) _playerInteractor = FindAnyObjectByType<PlayerInteractor>();
        if (!_controller)
        {
            _controller = _playerState != null
                ? _playerState.GetComponent<CharacterController>()
                : FindAnyObjectByType<CharacterController>();
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;

        GameEvents.OnExhaustedStateChanged += HandleExhausted;
        GameEvents.OnHauntTimerStarted += HandleHauntStarted;
        GameEvents.OnHauntTimerStopped += HandleHauntStopped;
        GameEvents.OnRitualCompleted += PlayRitualComplete;
        GameEvents.OnPlayerDied += HandlePlayerDied;
        GameEvents.OnGameOver += HandleGameOver;
        GameEvents.OnGamePaused += HandleGamePaused;

        if (_ritualManager != null)
        {
            _ritualManager.OnRitualProgressChanged += HandleRitualCompleted;
            _ritualManager.OnAllRitualsCompleted += HandleAllRitualsCompleted;
        }

        GameEvents.OnPlayerDied += StopGhostSound;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        GameEvents.OnExhaustedStateChanged -= HandleExhausted;
        GameEvents.OnHauntTimerStarted -= HandleHauntStarted;
        GameEvents.OnHauntTimerStopped -= HandleHauntStopped;
        GameEvents.OnRitualCompleted -= PlayRitualComplete;
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        GameEvents.OnGameOver -= HandleGameOver;
        GameEvents.OnGamePaused -= HandleGamePaused;

        if (_ritualManager != null)
        {
            _ritualManager.OnRitualProgressChanged -= HandleRitualCompleted;
            _ritualManager.OnAllRitualsCompleted -= HandleAllRitualsCompleted;
        }

        GameEvents.OnPlayerDied -= StopGhostSound;
    }

    private void OnDestroy()
    {
        StopAllAudioCleanly();
    }

    private void OnApplicationQuit()
    {
        StopAllAudioCleanly();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (_deathAudioRoutine != null)
        {
            StopCoroutine(_deathAudioRoutine);
            _deathAudioRoutine = null;
        }

        _gameEnded = false;
        _isPaused = false;
        _isExhausted = false;

        StopAllAudioCleanly();

        // Unsubscribe from the previous scene's RitualManager
        if (_ritualManager != null)
        {
            _ritualManager.OnRitualProgressChanged -= HandleRitualCompleted;
            _ritualManager.OnAllRitualsCompleted -= HandleAllRitualsCompleted;
        }

        FindSceneReferences();

        // Subscribe to the newly loaded scene's RitualManager
        if (_ritualManager != null)
        {
            _ritualManager.OnRitualProgressChanged += HandleRitualCompleted;
            _ritualManager.OnAllRitualsCompleted += HandleAllRitualsCompleted;
        }

        if (_ambienceSource && _ambienceClip)
        {
            _ambienceSource.clip = _ambienceClip;
            _ambienceSource.volume = _ambienceVolume;
            _ambienceSource.loop = true;
            _ambienceSource.mute = !_musicEnabled;
            _ambienceSource.Play();
        }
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
        // Stop immediately if paused, game over, or hiding
        if (_isPaused || _gameEnded || (_playerState != null && _playerState.IsHidden))
        {
            _stepTimer = 0f;
            if (_footstepSource != null && _footstepSource.isPlaying)
                _footstepSource.Stop();
            return;
        }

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
            if (_allAudioEnabled && _footstepSource != null && stepClip != null)
            {
                float stepMult = isSprinting ? 0.85f : 0.65f;
                _footstepSource.PlayOneShot(stepClip, _footstepVolume * stepMult);
            }
            _stepTimer = isSprinting ? _sprintStepInterval : _walkStepInterval;
        }
    }

    private void InitLoop(AudioSource source, AudioClip clip, float volume, bool loop, bool playNow)
    {
        if (!source) return;
        source.clip = clip;
        source.loop = loop;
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

    // --- Event Handlers ---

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
        {
            _ghostComingSource.loop = true;
            _ghostComingSource.Play();
        }

        if (_heartbeatSource && _heartbeatClip)
        {
            _heartbeatSource.loop = false;
            _heartbeatSource.Stop();
            _heartbeatSource.Play();
        }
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
        float attackDelay = 0f;
        if (_ghostAttackClip)
        {
            PlayOneShot(_ghostAttackClip, 1f);
            attackDelay = Mathf.Min(_ghostAttackClip.length, 1.2f);
        }

        if (attackDelay > 0f)
            yield return new WaitForSecondsRealtime(attackDelay);

        if (!_gameEnded) yield break;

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
            if (_heartbeatSource && _heartbeatSource.isPlaying) _heartbeatSource.UnPause();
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

    public void StopAllAudioCleanly()
    {
        if (_deathAudioRoutine != null)
        {
            StopCoroutine(_deathAudioRoutine);
            _deathAudioRoutine = null;
        }

        if (_sfxSource) _sfxSource.Stop();
        StopGameplayLoops();
    }

    private void HandleRitualCompleted(int completedCount)
    {
        PlayOneShot(_ritualCompleteClip);
    }

    private void HandleAllRitualsCompleted()
    {
        PlayOneShot(_winSoundClip);
    }

    private void StopGhostSound()
    {
        if (enemyAudioSource != null && enemyAudioSource.isPlaying)
        {
            enemyAudioSource.Stop();
        }
    }

    // Public Hooks

    public void PlayRitualComplete() => PlayOneShot(_ritualCompleteClip, 1f);
    public void PlayFlashlightClick() => PlayOneShot(_flashlightClickClip, 0.85f);
    public void PlayItemPickup() => PlayOneShot(_itemPickupClip, 0.9f);
    public void PlayItemDrop() => PlayOneShot(_itemDropClip, 0.9f);
    public void PlaySprayWater() => PlayOneShot(sprayWaterClip);
    public void PlayBurnDoll() => PlayOneShot(burnDollClip);
    public void PlaySaltShaker() => PlayOneShot(saltShakerClip);
    public void PlayEnemySpotted() => PlayOneShot(enemySpottedClip);
    public void PlayLightOn() => PlayOneShot(_lightOnClip, 0.9f);
    public void PlayLightOff() => PlayOneShot(_lightOffClip, 0.9f);

    public void SetEnemyHauntAudio(bool active)
    {
        if (enemyAudioSource == null) return;
        if (active && !enemyAudioSource.isPlaying)
        {
            enemyAudioSource.clip = enemyHauntLoopClip;
            enemyAudioSource.loop = true;
            enemyAudioSource.Play();
        }
        else if (!active && enemyAudioSource.isPlaying)
        {
            enemyAudioSource.Stop();
        }
    }
    public void PlayQuitButton()
    {
        StopGameplayLoops();
        PlayOneShot(_quitButtonClip, 1f);
    }
    public void PlayToggle() => PlayOneShot(_toggleClip, 0.9f);

    public void SetMasterAudioEnabled(bool enabled)
    {
        _allAudioEnabled = enabled;

        if (_sfxSource) _sfxSource.mute = !enabled;
        if (_footstepSource) _footstepSource.mute = !enabled;

        if (!enabled)
        {
            if (_sfxSource) _sfxSource.Stop();
            if (_footstepSource) _footstepSource.Stop();
        }
        else
        {
            PlayToggle();
        }
    }

    public void SetBackgroundMusicEnabled(bool enabled)
    {
        _musicEnabled = enabled;
        if (_ambienceSource) _ambienceSource.mute = !enabled;
        PlayToggle();
    }

    public void ToggleMusic() => SetBackgroundMusicEnabled(!_musicEnabled);
    public void ToggleMusic(bool enabled) => SetBackgroundMusicEnabled(enabled);

    public void ToggleAllAudio() => SetMasterAudioEnabled(!_allAudioEnabled);
    public void ToggleAllAudio(bool enabled) => SetMasterAudioEnabled(enabled);

    public void PlayUIClick() => PlayOneShot(_toggleClip, 0.9f);
    public void PlayUIClick(AudioClip clip) => PlayOneShot(clip != null ? clip : _toggleClip, 0.9f);
}