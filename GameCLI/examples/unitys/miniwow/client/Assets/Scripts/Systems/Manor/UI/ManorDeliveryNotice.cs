using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Play the original Common delivery strip without consuming page input.</summary>
public sealed class ManorDeliveryNotice : MonoBehaviour
{
    /// <summary>Localized resource name and completion text.</summary>
    [SerializeField]
    private Text caption;

    /// <summary>Background, title and decoration on the original 720-wide stage.</summary>
    [SerializeField]
    private RectTransform[] parts;

    /// <summary>Resource definitions in committed delivery order.</summary>
    private readonly Queue<int> pending = new Queue<int>();

    /// <summary>Unscaled origin of the displayed completion.</summary>
    private float started;

    /// <summary>Display one arriving point without opening or granting its reward again.</summary>
    /// <param name="defId">Original resource identity.</param>
    public void Show(int defId)
    {
        if (gameObject.activeSelf)
            pending.Enqueue(defId);
        else
            Present(defId);
    }

    /// <summary>Continue the next committed arrival or close at the final key.</summary>
    private void Update()
    {
        float elapsed = Time.unscaledTime - started;
        if (elapsed < 1.5f)
            Animate(elapsed);
        else if (pending.Count > 0)
            Present(pending.Dequeue());
        else
            gameObject.SetActive(false);
    }

    /// <summary>Drop transient messages when the owner is removed.</summary>
    private void OnDisable()
    {
        pending.Clear();
    }

    /// <summary>Start the source slide at frame zero.</summary>
    /// <param name="defId">Original resource definition.</param>
    private void Present(int defId)
    {
        string nameKey = Config.Excel.manorResourceConfig[defId].Name;
        string title = int.TryParse(nameKey, out int id) ? Config.Excel.propLanguageById(id) : nameKey;
        caption.text = string.Format(CommonText.Get(Config.Excel.TEXT_MANOR_DELIVERED), title);
        started = Time.unscaledTime;
        Animate(0);
        gameObject.SetActive(true);
    }

    /// <summary>Sample the ten-frame quadratic ease-out at the product canvas scale.</summary>
    /// <param name="elapsed">Unscaled seconds from presentation.</param>
    private void Animate(float elapsed)
    {
        float ratio = 1 - Mathf.Clamp01(elapsed * 2.4f);
        float offset = ratio * ratio;
        parts[0].anchoredPosition = new Vector2(-9.5f - 300 * offset, -1) * 1.5f;
        parts[1].anchoredPosition = new Vector2(11 - 293 * offset, -10) * 1.5f;
        parts[2].anchoredPosition = new Vector2(244 - 300 * offset, 7) * 1.5f;
    }
}
