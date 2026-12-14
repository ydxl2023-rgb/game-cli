using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Runs the original receipt effect independently of the committed transaction.</summary>
public sealed class ShopFlight : MonoBehaviour
{
    /// <summary>Quality border enclosing the flying icon.</summary>
    [SerializeField]
    private Image frame;

    /// <summary>Moving item art.</summary>
    [SerializeField]
    private Image item;

    /// <summary>Backpack landing marker.</summary>
    [SerializeField]
    private CanvasGroup bag;

    /// <summary>Isolated UI particle stage.</summary>
    [SerializeField]
    private GameObject arrival;

    /// <summary>Native effect camera.</summary>
    [SerializeField]
    private Camera lens;

    /// <summary>Transparent landing effect surface.</summary>
    [SerializeField]
    private RawImage surface;

    /// <summary>Per-flight render target released on completion or interrupted close.</summary>
    private RenderTexture target;

    /// <summary>Creates an independently disposable flight from the submitted slot center.</summary>
    /// <param name="origin">Displayed card icon.</param>
    /// <param name="border">Actual quality frame.</param>
    public void Play(Image origin, Sprite border)
    {
        var flight = Instantiate(this, transform.parent, false);
        flight.name = name;
        flight.frame.sprite = border;
        flight.item.sprite = origin.sprite;
        flight.gameObject.SetActive(true);
        var start = origin.rectTransform.TransformPoint(origin.rectTransform.rect.center);
        float scale = origin.rectTransform.rect.width * origin.rectTransform.lossyScale.x
            / (flight.frame.rectTransform.rect.width * flight.frame.rectTransform.lossyScale.x);
        flight.StartCoroutine(flight.Animate(start, scale));
    }

    /// <summary>Advances the 600 ms move followed by the bag pulse and fade.</summary>
    /// <param name="start">World coordinates of the original slot.</param>
    /// <param name="scale">Starting slot scale.</param>
    /// <returns>Receipt frames independent of gameplay time scale.</returns>
    private IEnumerator Animate(Vector3 start, float scale)
    {
        float began = Time.unscaledTime;
        while (Time.unscaledTime - began < 0.6f)
        {
            float elapsed = Time.unscaledTime - began;
            float t = elapsed / 0.6f;
            frame.transform.position = Vector3.Lerp(start, bag.transform.position, t * t * t * t);
            frame.transform.localScale = Vector3.one * (scale * (1f - t * t * t * t));
            bag.alpha = Mathf.Clamp01(elapsed / 0.2f);
            yield return null;
        }

        frame.enabled = false;
        item.enabled = false;
        target = new RenderTexture(384, 384, 24, RenderTextureFormat.ARGB32);
        lens.targetTexture = target;
        surface.texture = target;
        arrival.transform.SetParent(null, false);
        arrival.transform.position = new Vector3(16000 + transform.GetSiblingIndex() * 10, 16000, 16000);
        arrival.transform.localScale = Vector3.one;
        arrival.SetActive(true);
        foreach (var particles in arrival.GetComponentsInChildren<ParticleSystem>())
            particles.Play(false);

        lens.Render();
        surface.enabled = true;
        began = Time.unscaledTime;
        while (Time.unscaledTime - began < 0.8f)
        {
            float elapsed = Time.unscaledTime - began;
            bag.alpha = Mathf.Clamp01(2f - elapsed / 0.2f);
            float pulse = Mathf.PingPong(Mathf.Min(3f, elapsed * 10f), 1f);
            bag.transform.localScale = Vector3.one * (1f + pulse * 0.1f);
            yield return null;
        }

        Destroy(gameObject);
    }

    /// <summary>Detaches native render resources on completion or window teardown.</summary>
    private void OnDestroy()
    {
        if (target)
        {
            if (lens)
            {
                lens.enabled = false;
                lens.targetTexture = null;
            }

            if (arrival)
                Destroy(arrival);

            target.Release();
            Destroy(target);
        }
    }
}
