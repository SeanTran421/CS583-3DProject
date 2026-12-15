/*

using UnityEngine;


// Zero-setup placeholder: draws a crosshair dot and the current prompt text.
// Jess can delete this and bind a real Canvas/TMP label to PlayerInteractor.OnPromptChanged.

public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] PlayerInteractor interactor;

    string text = "";
    GUIStyle style;

    void Awake()
    {
        if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
    }

    void OnEnable()
    {
        if (interactor != null) interactor.OnPromptChanged += HandlePrompt;
    }

    void OnDisable()
    {
        if (interactor != null) interactor.OnPromptChanged -= HandlePrompt;
    }

    void HandlePrompt(string prompt) => text = prompt;

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22
            };
            style.normal.textColor = Color.white;
        }

        float cx = Screen.width * 0.5f;
        float cy = Screen.height * 0.5f;

        // crosshair dot
        GUI.Label(new Rect(cx - 10, cy - 12, 20, 24), "•", style);

        if (!string.IsNullOrEmpty(text))
            GUI.Label(new Rect(cx - 200, cy + 30, 400, 40), text, style);
    }
}

*/