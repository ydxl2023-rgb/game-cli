using UnityEngine;
using UnityEngine.UI;

/// <summary>Renders the recovered native arrow particles into the opening overlay.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class OperationArrowRenderer : MonoBehaviour
{
    /// <summary>Original arrow hierarchy with recovered particle modules and materials.</summary>
    [SerializeField]
    private GameObject effectPrefab;

    /// <summary>Authored camera framing in native effect units.</summary>
    [SerializeField]
    private float viewSize = 0.6f;

    /// <summary>Authored render surface resolution.</summary>
    [SerializeField]
    private Vector2Int resolution = new Vector2Int(256, 320);

    /// <summary>Isolated effect stage owned by this visible arrow.</summary>
    private GameObject stage;

    /// <summary>Transparent rendering surface owned by this visible arrow.</summary>
    private RenderTexture surface;

    /// <summary>Starts original particles whenever the operation becomes visible.</summary>
    private void OnEnable()
    {
        stage = new GameObject(nameof(OperationArrowRenderer));
        stage.transform.position = new Vector3(10000f, 10000f, 10000f);
        var effect = Instantiate(effectPrefab, stage.transform);
        effect.transform.localPosition = Vector3.zero;
        foreach (var child in effect.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = 31;

        surface = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.ARGB32);
        surface.Create();
        var view = new GameObject(nameof(Camera));
        view.transform.SetParent(stage.transform, false);
        view.transform.localPosition = new Vector3(0f, 0f, -10f);
        var camera = view.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = viewSize;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 20f;
        camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.targetTexture = surface;
        var image = GetComponent<RawImage>();
        image.texture = surface;
        image.raycastTarget = false;
        effect.SetActive(true);
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>())
            particles.Play(false);
    }

    /// <summary>Releases the isolated render stage when the operation closes.</summary>
    private void OnDisable()
    {
        GetComponent<RawImage>().texture = null;
        Destroy(stage);
        surface.Release();
        Destroy(surface);
    }
}
