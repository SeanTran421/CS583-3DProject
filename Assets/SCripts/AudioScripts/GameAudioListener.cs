using UnityEngine;
using UnityEngine.InputSystem;

public class GameAudioListener : MonoBehaviour
{
    [Header("Teammate Scene References (Auto-found if empty)")]
    [SerializeField] private PlayerHands _playerHands;
    [SerializeField] private CharacterController _playerController;
    [SerializeField] private EnemyAI _enemyAI;

    [Header("Looping Sources (Children of AudioManager)")]
    [SerializeField] private AudioSource _ambienceLoop;
    [SerializeField] private AudioSource _heartbeatLoop;
    [SerializeField] private AudioSource _breathingLoop;
    [SerializeField] private AudioSource _clockTickLoop;

    [Header("One-Shot SFX Clips")]
    [SerializeField] private AudioClip _walkClip;
    [SerializeField] private AudioClip _sprintClip;
    [SerializeField] private AudioClip _pickupClip;
    [SerializeField] private AudioClip _dropClip;
    [SerializeField] private AudioClip _objectImpactClip;
    [SerializeField] private AudioClip _flashlightClip;
    [SerializeField] private AudioClip _taskBellClip;
    [SerializeField] private AudioClip _ritualCompleteClip;
    [SerializeField] private AudioClip _playerDeathClip;
    [SerializeField] private AudioClip _uiClickClip;

    [Header("Footstep & Heartbeat Tuning")]
    [SerializeField] private float _walkStepInterval = 0.55f;
    [SerializeField] private float _sprintStepInterval = 0.35f;
    [SerializeField] private float _heartbeatMaxDistance = 15f;

    private float _stepTimer;
    private bool _audioEnabled = true;
    private bool _musicEnabled = true;

    private void Awake()
    {
        if (!_playerHands) _playerHands = FindAnyObjectByType<PlayerHands>();
        if (!_playerController) _playerController = FindAnyObjectByType<CharacterController>();
        if (!_enemyAI) _enemyAI = FindAnyObjectByType<EnemyAI>();
    }

    private void OnEnable()
    {
        // Direct hooks into teammates' scripts
        if (_playerHands != null) _playerHands.OnHeldChanged += HandleHeldChanged;
        NoiseEvents.OnNoise += HandleObjectImpactNoise;

        // Hooks into GameEvents
        GameEvents.OnTasksUpdated += HandleTasksUpdated;
        GameEvents.OnFlashlightToggled += PlayFlashlightSound;
        GameEvents.OnRitualCompleted += PlayRitualSound;
        GameEvents.OnPlayerDied += PlayDeathSound;
        GameEvents.OnExhaustedStateChanged += HandleBreathing;
        GameEvents.OnHauntTimerStarted += StartClockTick;
        GameEvents.OnHauntTimerStopped += StopClockTick;
    }

    private void OnDisable()
    {
        if (_playerHands != null) _playerHands.OnHeldChanged -= HandleHeldChanged;
        NoiseEvents.OnNoise -= HandleObjectImpactNoise;

        GameEvents.OnTasksUpdated -= HandleTasksUpdated;
        GameEvents.OnFlashlightToggled -= PlayFlashlightSound;
        GameEvents.OnRitualCompleted -= PlayRitualSound;
        GameEvents.OnPlayerDied -= PlayDeathSound;
        GameEvents.OnExhaustedStateChanged -= HandleBreathing;
        GameEvents.OnHauntTimerStarted -= StartClockTick;
        GameEvents.OnHauntTimerStopped -= StopClockTick;

        SetLoop(_heartbeatLoop, false);
        SetLoop(_breathingLoop, false);
        SetLoop(_clockTickLoop, false);
    }

    private void Update()
    {
        if (!_audioEnabled || Time.timeScale == 0f) return;

        UpdateFootsteps();
        UpdateHeartbeatFromEnemy();
    }

    private void UpdateFootsteps()
    {
        if (_playerController == null || !_playerController.isGrounded) return;

        Vector3 horizontalVel = new Vector3(_playerController.velocity.x, 0f, _playerController.velocity.z);
        if (horizontalVel.magnitude < 0.5f)
        {
            _stepTimer = 0f;
            return;
        }

        bool isSprinting = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        float interval = isSprinting ? _sprintStepInterval : _walkStepInterval;

        _stepTimer += Time.deltaTime;
        if (_stepTimer >= interval)
        {
            _stepTimer = 0f;
            PlayOneShot(isSprinting ? _sprintClip : _walkClip, isSprinting ? 0.8f : 0.55f);
        }
    }

    private void UpdateHeartbeatFromEnemy()
    {
        if (_heartbeatLoop == null || _enemyAI == null || _playerController == null) return;

        float dist = Vector3.Distance(_enemyAI.transform.position, _playerController.transform.position);
        float intensity = 1f - Mathf.Clamp01(dist / _heartbeatMaxDistance);
        if (_enemyAI.canSeePlayer) intensity = Mathf.Max(intensity, 0.85f);

        if (intensity <= 0.05f)
        {
            if (_heartbeatLoop.isPlaying) _heartbeatLoop.Stop();
            return;
        }

        if (!_heartbeatLoop.isPlaying) _heartbeatLoop.Play();
        _heartbeatLoop.volume = intensity;
        _heartbeatLoop.pitch = Mathf.Lerp(0.9f, 1.4f, intensity);
    }

    private void HandleHeldChanged(Hand hand, PickupItem item)
    {
        PlayOneShot(item != null ? _pickupClip : _dropClip, 0.75f);
    }

    private void HandleObjectImpactNoise(Vector3 position, float loudness)
    {
        if (!_audioEnabled || !_objectImpactClip) return;
        AudioSource.PlayClipAtPoint(_objectImpactClip, position, loudness);
    }

    private void HandleTasksUpdated(int completed, int total) => PlayOneShot(_taskBellClip);
    private void PlayFlashlightSound() => PlayOneShot(_flashlightClip);
    private void PlayRitualSound() => PlayOneShot(_ritualCompleteClip);
    private void PlayDeathSound() => PlayOneShot(_playerDeathClip);
    private void StartClockTick(float _) => SetLoop(_clockTickLoop, true);
    private void StopClockTick() => SetLoop(_clockTickLoop, false);
    private void HandleBreathing(bool isExhausted) => SetLoop(_breathingLoop, isExhausted && _audioEnabled);

    private void PlayOneShot(AudioClip clip, float vol = 1f)
    {
        if (!_audioEnabled || !clip) return;
        AudioManager.Instance.Source.PlayOneShot(clip, vol);
    }

    private void SetLoop(AudioSource src, bool active)
    {
        if (!src) return;
        if (active && _audioEnabled && !src.isPlaying) src.Play();
        else if (!active && src.isPlaying) src.Stop();
    }

    public void ToggleMusic(bool isOn)
    {
        _musicEnabled = isOn;
        if (_ambienceLoop) _ambienceLoop.mute = !isOn;
    }

    public void ToggleAllAudio(bool isOn)
    {
        _audioEnabled = isOn;
        AudioListener.volume = isOn ? 1f : 0f;
    }

    public void PlayUIClick() => PlayOneShot(_uiClickClip, 0.8f);
}