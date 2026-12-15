using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource _source;

    public AudioSource Source => _source;

    private static AudioManager _instance;

    public static AudioManager Instance
    {
        get
        {
            if (_instance) return _instance;

            _instance = FindAnyObjectByType<AudioManager>();
            if (_instance) return _instance;

            var go = new GameObject(nameof(AudioManager), typeof(AudioSource));
            _instance = go.AddComponent<AudioManager>();
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;

        if (!_source && !TryGetComponent(out _source))
        {
            _source = gameObject.AddComponent<AudioSource>();
        }

        DontDestroyOnLoad(gameObject);
    }
}