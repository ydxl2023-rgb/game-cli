using System.Collections;
using UnityEngine;

/// <summary>Reproduces the original conversation text reveal independently of task rules.</summary>
public sealed partial class UIHomeOpening
{
    /// <summary>Original conversation character interval authored on the widget.</summary>
    [SerializeField]
    private float characterInterval;

    /// <summary>Original advance indicator shown after the line is revealed.</summary>
    [SerializeField]
    private GameObject dialogueArrow;

    /// <summary>Page-owned reveal coroutine released on deactivation.</summary>
    private Coroutine typing;

    /// <summary>Full text of the currently displayed localized line.</summary>
    private string fullText;

    /// <summary>Original conversation entry interval that blocks carried-over clicks.</summary>
    [SerializeField]
    private float dialogueInputDelay;

    /// <summary>Time at which the displayed conversation accepts input.</summary>
    private float dialogueInputAt;

    /// <summary>Starts a new line without restarting it when unrelated state refreshes arrive.</summary>
    /// <param name="text">Localized original conversation text.</param>
    private void ShowDialogue(string text)
    {
        if (fullText == text)
            return;

        StopTyping();
        fullText = text;
        dialogueInputAt = Time.unscaledTime + dialogueInputDelay;
        vm.Dialogue = string.Empty;
        dialogueArrow.SetActive(false);
        typing = StartCoroutine(RevealText());
    }

    /// <summary>Reveals characters at the original conversation interval.</summary>
    /// <returns>Owned text presentation operation.</returns>
    private IEnumerator RevealText()
    {
        for (int count = 1; count <= fullText.Length; count++)
        {
            vm.Dialogue = fullText.Substring(0, count);

            yield return new WaitForSecondsRealtime(characterInterval);
        }

        dialogueArrow.SetActive(true);
        typing = null;
    }

    /// <summary>Cancels only this widget's current text reveal.</summary>
    private void StopTyping()
    {
        if (typing != null)
            StopCoroutine(typing);

        typing = null;
    }
}
