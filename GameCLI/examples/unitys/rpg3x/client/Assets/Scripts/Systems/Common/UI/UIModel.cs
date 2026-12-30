using Oathx.Battle.Render;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Reusable isolated preview of an assembled avatar.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class UIModel : MonoBehaviour, IDragHandler
{
    /// <summary>Preview-only camera.</summary>
    private Camera view;

    /// <summary>Current preview avatar.</summary>
    private ActorShape shape;

    /// <summary>Owned preview texture.</summary>
    private RenderTexture texture;

    /// <summary>Most recent preview request.</summary>
    private int request;

    /// <summary>Load and frame only the latest requested appearance.</summary>
    public void Apply(UnitAvatar avatar)
    {
        if (!view)
        {
            view = new GameObject("Avatar Preview", typeof(Camera)).GetComponent<Camera>();
            view.transform.position = new Vector3(0, -500, 0);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            view.orthographic = true;
            view.cullingMask = 1 << 30;
            view.farClipPlane = 20;
            var light = new GameObject("Portrait Light").AddComponent<Light>();
            light.transform.SetParent(view.transform, false);
            light.transform.localPosition = new Vector3(-1.2f, 1.6f, 3.6f);
            light.type = LightType.Point;
            light.intensity = 10;
            light.range = 8;
            light.cullingMask = view.cullingMask;
            light.shadows = LightShadows.None;

            view.allowHDR = false;
            texture = new RenderTexture(640, 640, 24);
            view.targetTexture = texture;
            GetComponent<RawImage>().texture = texture;
        }

        int id = ++request;
        ActorShapeFactory.LoadPreview(avatar, view.transform, value =>
        {
            if (!this || id != request)
                return false;

            shape?.Dispose();
            shape = value;

            // Keep the armed pose selected by the factory. Stand exits through the sheathed Idle pose.
            if (!avatar.armed)
                shape.Play("Stand");

            var root = shape.transform;
            root.localRotation = Quaternion.Euler(0, 180, 0);
            root.localPosition = Vector3.forward * 6;
            var bounds = new Bounds(root.position, Vector3.zero);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                renderer.gameObject.layer = 30;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bounds.Encapsulate(renderer.bounds);
            }

            view.orthographicSize = bounds.extents.y * 2.05f;
            root.position += view.transform.position + Vector3.forward * 6 - bounds.center
                + Vector3.up * (bounds.extents.y - view.orthographicSize * 0.46f);

            return true;
        }, Debug.LogException);
    }

    /// <summary>Turn the preview one revolution across the draggable width.</summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (shape == null || eventData.button != PointerEventData.InputButton.Left)
            return;

        var image = GetComponent<RawImage>();
        var width = image.rectTransform.rect.width - image.raycastPadding.x - image.raycastPadding.z;
        var degrees = -360f * eventData.delta.x / (width * image.canvas.scaleFactor);

        shape.transform.Rotate(0f, degrees, 0f, Space.Self);
    }

    /// <summary>Release camera and render target with the widget.</summary>
    private void OnDestroy()
    {
        shape?.Dispose();
        if (view)
        {
            view.targetTexture = null;
            Destroy(view.gameObject);
            texture.Release();
            Destroy(texture);
        }
    }
}
