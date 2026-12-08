using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders an original building upgrade effect with the existing isolated UI camera mechanism.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class BuildingUpgradeEffect : MonoBehaviour
{
    /// <summary>Exact recovered source hierarchy, particle modules and native materials.</summary>
    [SerializeField]
    private GameObject effectPrefab;

    /// <summary>Original UI camera conversion after the product's established 1.5 design scale.</summary>
    [SerializeField]
    private float pixelsPerUnit;

    /// <summary>Original GGraph origin relative to this native surface's center in design pixels.</summary>
    [SerializeField]
    private Vector2 effectOffset;

    /// <summary>Authored isolated stage location, distinct from other existing UI particle owners.</summary>
    [SerializeField]
    private Vector3 stagePosition;

    /// <summary>Whether the original one-shot releases its surface after every emitter finishes.</summary>
    [SerializeField]
    private bool oneShot;

    /// <summary>Actual isolated scene object owned by this visible surface.</summary>
    private GameObject stage;

    /// <summary>Actual transparent render target owned by this visible surface.</summary>
    private RenderTexture surface;

    /// <summary>Recovered emitters used only to replay and release this actual presentation.</summary>
    private ParticleSystem[] particles;

    /// <summary>Replays only an actual successful upgrade presentation.</summary>
    public void Play()
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);
        else
        {
            foreach (var emitter in particles)
            {
                emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                emitter.Play(false);
            }
        }
    }

    /// <summary>Creates the same isolated transparent stage used by the existing original UI particles.</summary>
    private void OnEnable()
    {
        var rectangle = (RectTransform)transform;
        stage = new GameObject(nameof(BuildingUpgradeEffect));
        stage.transform.position = stagePosition;
        var effect = Instantiate(effectPrefab, stage.transform, false);
        effect.transform.localPosition = new Vector3(effectOffset.x / pixelsPerUnit,
            effectOffset.y / pixelsPerUnit, 0);
        effect.transform.localRotation = Quaternion.identity;
        effect.transform.localScale = Vector3.one;
        foreach (var child in effect.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = 31;

        surface = new RenderTexture(Mathf.CeilToInt(rectangle.rect.width),
            Mathf.CeilToInt(rectangle.rect.height), 24, RenderTextureFormat.ARGB32);
        surface.Create();
        var view = new GameObject(nameof(Camera));
        view.transform.SetParent(stage.transform, false);
        view.transform.localPosition = new Vector3(0, 0, -50);
        var camera = view.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = rectangle.rect.height / (2 * pixelsPerUnit);
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100;
        camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.targetTexture = surface;
        var image = GetComponent<RawImage>();
        image.texture = surface;
        image.raycastTarget = false;
        effect.SetActive(true);
        particles = effect.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var emitter in particles)
            emitter.Play(false);
    }

    /// <summary>Uses actual original emitter completion instead of inventing a display timeout.</summary>
    private void Update()
    {
        if (oneShot && particles.All(emitter => !emitter.IsAlive(true)))
            gameObject.SetActive(false);
    }

    /// <summary>Releases the original emitters, camera and render target whenever the owner closes.</summary>
    private void OnDisable()
    {
        GetComponent<RawImage>().texture = null;
        if (stage)
            Destroy(stage);

        if (surface)
        {
            surface.Release();
            Destroy(surface);
        }

        stage = null;
        surface = null;
        particles = null;
    }
}
