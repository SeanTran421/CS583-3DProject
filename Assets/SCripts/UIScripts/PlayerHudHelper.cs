using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerHudHelper : MonoBehaviour
{
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _drainPerSecond = 25f;
    [SerializeField] private float _regenPerSecond = 18f;

    private float _currentStamina;
    private bool _isExhausted;
    private bool _isPaused;
    private CharacterController _controller;

    private void Start()
    {
        _currentStamina = _maxStamina;
        _controller = FindAnyObjectByType<CharacterController>();
        GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);
    }

    private void Update()
    {
        // Escape key to toggle Pause Menu
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _isPaused = !_isPaused;
            GameEvents.RaiseGamePaused(_isPaused);
        }

        if (_isPaused || _controller == null) return;

        // Track sprint stamina and heavy breathing
        bool isMoving = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude > 0.5f;
        bool isSprinting = isMoving && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        if (isSprinting && _currentStamina > 0f)
        {
            _currentStamina = Mathf.Max(0f, _currentStamina - _drainPerSecond * Time.deltaTime);
            GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);

            if (_currentStamina <= 15f && !_isExhausted)
            {
                _isExhausted = true;
                GameEvents.RaiseExhausted(true);
            }
        }
        else if (_currentStamina < _maxStamina)
        {
            _currentStamina = Mathf.Min(_maxStamina, _currentStamina + _regenPerSecond * Time.deltaTime);
            GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);

            if (_currentStamina >= 40f && _isExhausted)
            {
                _isExhausted = false;
                GameEvents.RaiseExhausted(false);
            }
        }
    }
}