using UnityEngine;

public class GameAudioListener : MonoBehaviour
{
    [Header("Looping Sources (Children of AudioManager)")]
    [SerializeField] private AudioSource _ambienceLoop;
    [SerializeField] private AudioSource _heartbeatLoop;
    [SerializeField] private AudioSource _breathingLoop;
    [SerializeField] private AudioSource _clockTickLoop;

    [Header("One-Shot SFX Clips")]
    [SerializeField] private AudioClip _walkClip;
    [SerializeField] private AudioClip _sprintClip;
    [SerializeField] private AudioClip _flashlightClip;
    [SerializeField] private AudioClip _pickupClip;
    [SerializeField] private AudioClip _dropClip;
    [SerializeField] private AudioClip _taskBellClip;
    [SerializeField] private AudioClip _ritualCompleteClip;
    [SerializeField] private AudioClip _playerDeathClip;
    [SerializeField] private AudioClip _uiClickClip;

    private bool _audioEnabled = true;
    private bool _musicEnabled = true;

    private void OnEnable()
    {
        GameEvents.OnPlayerFootstep += () => PlayOneShot(_walkClip, 0.6f);
        GameEvents.OnPlayerSprintStep += () => PlayOneShot(_sprintClip, 0.8f);
        GameEvents.OnFlashlightToggled += () => PlayOneShot(_flashlightClip);
        GameEvents.OnObjectPickedUp += () => PlayOneShot(_pickupClip);
        GameEvents.OnObjectDropped += () => PlayOneShot(_dropClip);
        GameEvents.OnTasksUpdated += (_, __) => PlayOneShot(_taskBellClip);
        GameEvents.OnRitualCompleted += () => PlayOneShot(_ritualCompleteClip);
        GameEvents.OnPlayerDied += () => PlayOneShot(_playerDeathClip);

        GameEvents.OnExhaustedStateChanged += HandleBreathing;
        GameEvents.OnGhostProximityChanged += HandleHeartbeat;
        GameEvents.OnHauntTimerStarted += _ => SetLoop(_clockTickLoop, true);
        GameEvents.OnHauntTimerStopped += () => SetLoop(_clockTickLoop, false);
    }

    private void OnDisable()
    {
        // Note: if using lambdas above, restart scene cleanly or extract named methods if needed
        SetLoop(_heartbeatLoop, false);
        SetLoop(_breathingLoop, false);
        SetLoop(_clockTickLoop, false);
    }

    private void PlayOneShot(AudioClip clip, float vol = 1f)
    {
        if (!_audioEnabled || !clip) return;
        AudioManager.Instance.Source.PlayOneShot(clip, vol);
    }

    private void HandleBreathing(bool isExhausted) => SetLoop(_breathingLoop, isExhausted && _audioEnabled);

    private void HandleHeartbeat(float intensity01)
    {
        if (!_heartbeatLoop || !_audioEnabled) return;
        if (intensity01 <= 0.05f)
        {
            if (_heartbeatLoop.isPlaying) _heartbeatLoop.Stop();
            return;
        }
        if (!_heartbeatLoop.isPlaying) _heartbeatLoop.Play();
        _heartbeatLoop.volume = intensity01;
        _heartbeatLoop.pitch = Mathf.Lerp(0.9f, 1.4f, intensity01); // Faster heartbeat as ghost nears
    }

    private void SetLoop(AudioSource src, bool active)
    {
        if (!src) return;
        if (active && _audioEnabled && !src.isPlaying) src.Play();
        else if (!active && src.isPlaying) src.Stop();
    }

    // Hook to Settings Menu Toggles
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