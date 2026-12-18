using UnityEngine;
using TMPro;

public class ChantingRitual : MonoBehaviour, IRitual
{
    [Header("UI References")]
    [SerializeField] private GameObject chantingPanel;
    [SerializeField] private TMP_InputField chantInput;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Ritual Settings")]
    [SerializeField] private string requiredChant =
        "Begone from this house";

    public bool IsCompleted { get; private set; }

    private PlayerState playerState;

    private void Start()
    {
        chantingPanel.SetActive(false);
    }

    // Opens the chanting minigame
    public void OpenRitual()
    {
        if (IsCompleted)
            return;

        playerState = FindAnyObjectByType<PlayerState>();

        if (playerState == null)
            return;

        playerState.SetControlMode(ControlMode.Minigame);

        chantingPanel.SetActive(true);
        chantInput.text = "";
        feedbackText.text = "";

        chantInput.Select();
        chantInput.ActivateInputField();
    }

    // Checks whether the entered chant is correct
    public void SubmitChant()
    {
        if (IsCompleted)
            return;

        if (string.Equals(chantInput.text.Trim(),
            requiredChant.Trim(),
            System.StringComparison.OrdinalIgnoreCase))
        {
            IsCompleted = true;

            Debug.Log("Chanting ritual completed");

            CloseRitual();

            GameEvents.TriggerRitualStepCompleted();
        }
        else
        {
            feedbackText.text = "Incorrect chant. Try again.";
            chantInput.Select();
            chantInput.ActivateInputField();
        }
    }

    // Closes the minigame and restores player controls
    public void CloseRitual()
    {
        chantingPanel.SetActive(false);

        if (playerState != null)
            playerState.SetControlMode(ControlMode.Gameplay);
    }
}