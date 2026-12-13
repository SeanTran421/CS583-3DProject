using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject _mainPanel;
    [SerializeField] private GameObject _settingsPanel;

    [Header("Settings Toggles")]
    [SerializeField] private Toggle _musicToggle;
    [SerializeField] private Toggle _audioToggle;

    [Header("Scene Navigation")]
    [SerializeField] private string _gameplaySceneName = "MainLevel"; // Update to match team's scene name

    private void Start()
    {
        // Ensure cursor is visible and unlocked when returning from gameplay
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (_mainPanel) _mainPanel.SetActive(true);
        if (_settingsPanel) _settingsPanel.SetActive(false);

        // Sync UI toggles with saved player preferences (1 = On, 0 = Off)
        bool musicOn = PlayerPrefs.GetInt("MusicEnabled", 1) == 1;
        bool audioOn = PlayerPrefs.GetInt("AudioEnabled", 1) == 1;

        if (_musicToggle) _musicToggle.isOn = musicOn;
        if (_audioToggle) _audioToggle.isOn = audioOn;

        ApplyAudioSettings(musicOn, audioOn);
    }

    public void OnPlayClicked()
    {
        PlayClickSound();
        SceneManager.LoadScene(_gameplaySceneName);
    }

    public void OnOpenSettingsClicked()
    {
        PlayClickSound();
        if (_mainPanel) _mainPanel.SetActive(false);
        if (_settingsPanel) _settingsPanel.SetActive(true);
    }

    public void OnCloseSettingsClicked()
    {
        PlayClickSound();
        if (_settingsPanel) _settingsPanel.SetActive(false);
        if (_mainPanel) _mainPanel.SetActive(true);
    }

    public void OnQuitClicked()
    {
        PlayClickSound();
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OnMusicToggled(bool isOn)
    {
        PlayerPrefs.SetInt("MusicEnabled", isOn ? 1 : 0);
        var listener = AudioManager.Instance.GetComponent<GameAudioListener>();
        if (listener) listener.ToggleMusic(isOn);
    }

    public void OnAudioToggled(bool isOn)
    {
        PlayerPrefs.SetInt("AudioEnabled", isOn ? 1 : 0);
        var listener = AudioManager.Instance.GetComponent<GameAudioListener>();
        if (listener) listener.ToggleAllAudio(isOn);
    }

    private void ApplyAudioSettings(bool musicOn, bool audioOn)
    {
        var listener = AudioManager.Instance.GetComponent<GameAudioListener>();
        if (!listener) return;
        listener.ToggleMusic(musicOn);
        listener.ToggleAllAudio(audioOn);
    }

    private void PlayClickSound()
    {
        var listener = AudioManager.Instance.GetComponent<GameAudioListener>();
        if (listener) listener.PlayUIClick();
    }
}