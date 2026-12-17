using UnityEngine;
using UnityEngine.UI;

/// <summary>Plays the Common TipsBar in transition without taking raycasts from the underlying page.</summary>
public sealed class ArenaNotice : MonoBehaviour
{
    /// <summary>Original common title strip.</summary>
    [SerializeField]
    private Image strip;

    /// <summary>Localized message on the common strip.</summary>
    [SerializeField]
    private Text caption;

    /// <summary>Real time of the most recent tip.</summary>
    private float origin;

    /// <summary>Restart even if the previous message is still visible.</summary>
    /// <param name="key">Common text alias.</param>
    public void Show(int key)
    {
        Show(CommonText.Get(key));
    }

    /// <summary>Present a message that already contains its localized arguments.</summary>
    /// <param name="message">Localized text.</param>
    public void Show(string message)
    {
        caption.text = message;
        origin = Time.unscaledTime;
        gameObject.SetActive(true);
        Animate(0);
    }

    /// <summary>Complete the non-looping timeline on the local display clock.</summary>
    private void Update()
    {
        float elapsed = Time.unscaledTime - origin;
        if (elapsed >= 2)
            gameObject.SetActive(false);
        else
            Animate(elapsed);
    }

    /// <summary>Sample the original 24 fps quadratic ease-out keys in native canvas units.</summary>
    /// <param name="seconds">Time since display.</param>
    private void Animate(float seconds)
    {
        float enter = 1 - Mathf.Clamp01(seconds * 8);
        float leave = 1 - Mathf.Clamp01((seconds * 24 - 41) / 7);
        float alpha = (1 - enter * enter) * leave * leave;
        strip.color = new Color(1, 1, 1, .7f * alpha);
        caption.color = new Color(1, 1, 1, alpha);
        strip.rectTransform.anchoredPosition = Vector2.up * (135 * (1 - leave * leave) - 57 * enter * enter);
    }
}
