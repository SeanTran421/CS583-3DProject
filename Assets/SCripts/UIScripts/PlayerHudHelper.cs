using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerHudHelper : MonoBehaviour
{
    [Header("Stamina Tuning")]
    [SerializeField] private float _maxStamina = 100f;
    [SerializeField] private float _drainPerSecond = 25f;
    [SerializeField] private float _regenPerSecond = 18f;
    [SerializeField] private float _reEnableSprintThreshold = 25f; // Must recover 25% before sprinting again

    [Header("Enemy Sprint Hint")]
    [SerializeField] private float _enemyAlertDistance = 12f;

    [Header("Task Tracking")]
    [SerializeField] private int _totalTasks = 5;

    private int _completedTasks;
    private float _currentStamina;
    private bool _isExhausted;
    private bool _sprintLocked;
    private bool _hasShownSprintHint;
    private bool _isPaused;

    private CharacterController _controller;
    private EnemyAI _enemyAI;
    private GameHUDController _hud;
    private InputAction _sprintAction;

    private void Awake()
    {
        _hud = GetComponent<GameHUDController>();
    }

    private void Start()
    {
        _currentStamina = _maxStamina;
        _controller = FindAnyObjectByType<CharacterController>();
        _enemyAI = FindAnyObjectByType<EnemyAI>();
        _sprintAction = InputSystem.actions.FindAction("Sprint");

        GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);
    }

    private void Update()
    {
        // Escape toggles Pause
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            _isPaused = !_isPaused;
            GameEvents.RaiseGamePaused(_isPaused);
        }

        if (_isPaused) return;

        // Show "Hold shift to sprint" ONCE the first time the enemy spots or approaches the player
        CheckFirstEnemyEncounter();

        // Stamina bar visibility & sprint cutoff
        bool shiftHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        bool showStaminaBar = shiftHeld || _currentStamina < _maxStamina;
        if (_hud) _hud.SetStaminaBarVisible(showStaminaBar);

        if (_controller == null) return;

        bool isMoving = new Vector3(_controller.velocity.x, 0f, _controller.velocity.z).magnitude > 0.5f;
        bool isSprinting = shiftHeld && isMoving && !_sprintLocked;

        if (isSprinting && _currentStamina > 0f)
        {
            _currentStamina = Mathf.Max(0f, _currentStamina - _drainPerSecond * Time.deltaTime);
            GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);

            if (_currentStamina <= 15f && !_isExhausted)
            {
                _isExhausted = true;
                GameEvents.RaiseExhausted(true);
            }

            // Stamina completely depleted: stop sprinting in PlayerController
            if (_currentStamina <= 0f)
            {
                _sprintLocked = true;
                if (_sprintAction != null) _sprintAction.Disable();
            }
        }
        else if (_currentStamina < _maxStamina)
        {
            _currentStamina = Mathf.Min(_maxStamina, _currentStamina + _regenPerSecond * Time.deltaTime);
            GameEvents.RaiseStaminaChanged(_currentStamina, _maxStamina);

            if (_sprintLocked && _currentStamina >= _reEnableSprintThreshold)
            {
                _sprintLocked = false;
                if (_sprintAction != null) _sprintAction.Enable();
            }

            if (_currentStamina >= 40f && _isExhausted)
            {
                _isExhausted = false;
                GameEvents.RaiseExhausted(false);
            }
        }
    }

    private void CheckFirstEnemyEncounter()
    {
        if (_hasShownSprintHint || _enemyAI == null || _controller == null) return;

        float dist = Vector3.Distance(_enemyAI.transform.position, _controller.transform.position);
        if (_enemyAI.canSeePlayer || dist <= _enemyAlertDistance)
        {
            _hasShownSprintHint = true;
            GameEvents.RaiseTutorialPopup("Hold shift to sprint", 4f);
        }
    }

    // Hook this to SimpleInteractable's OnInteract() event in the Inspector for each ritual/task
    public void CompleteTask()
    {
        _completedTasks = Mathf.Min(_totalTasks, _completedTasks + 1);
        GameEvents.RaiseTasksUpdated(_completedTasks, _totalTasks);
        GameEvents.RaiseRitualCompleted();

        if (_completedTasks >= _totalTasks)
            GameEvents.RaiseGameOver(true);
    }

    // Call this 10 seconds before a haunting starts (or hook to your game clock)
    public void TriggerPreHauntWarning()
    {
        GameEvents.RaiseHauntTimerStarted(10f);
    }
}