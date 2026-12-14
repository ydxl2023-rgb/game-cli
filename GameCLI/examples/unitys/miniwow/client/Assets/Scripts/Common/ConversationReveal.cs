using System;
using System.Collections;
using UnityEngine;

/// <summary>Uses the original elapsed conversation clock for both opening and guide text.</summary>
public static class ConversationReveal
{
    /// <summary>Reveals plain conversation text without accumulating per-frame rounding delays.</summary>
    /// <param name="text">Localized line to reveal.</param>
    /// <param name="interval">Original character duration in seconds.</param>
    /// <param name="display">Writes the visible text to the owning widget.</param>
    /// <returns>Nested operation stopped with the owning page's reveal coroutine.</returns>
    public static IEnumerator Play(string text, float interval, Action<string> display)
    {
        float start = Time.unscaledTime;
        int shown = 0;
        while (Time.unscaledTime - start < text.Length * interval)
        {
            int count = Mathf.FloorToInt((Time.unscaledTime - start) / interval);
            if (count > shown)
            {
                shown = count;
                display(text.Substring(0, count));
            }

            yield return null;
        }

        display(text);
    }
}
