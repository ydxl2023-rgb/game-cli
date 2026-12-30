using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// Preserves the source perspective while supporting bounded ground-plane pan and zoom.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class HomeCamera : MonoBehaviour
{
    /// <summary>
    /// Source Unity camera angles, before Blender coordinate conversion.
    /// </summary>
    [SerializeField]
    private Vector3 viewAngles = new Vector3(35f, -135f, 0f);

    /// <summary>
    /// Original player position plus the original three-unit focus lift.
    /// </summary>
    [SerializeField]
    private Vector3 sourceFocus = new Vector3(-23.90721f, 38.17353f, 14.11279f);

    /// <summary>
    /// World translation applied to the imported source geometry.
    /// </summary>
    [SerializeField]
    private Vector3 worldOffset = new Vector3(0f, -35f, 0f);

    /// <summary>
    /// Original vertical perspective field of view.
    /// </summary>
    [SerializeField]
    private float fieldOfView = 25f;

    /// <summary>
    /// Original CameraController ground-projection zoom distance.
    /// </summary>
    [SerializeField]
    private float defaultDistance = 145.9f;

    /// <summary>
    /// Allowed zoom interval, retaining the reference starting distance.
    /// </summary>
    [SerializeField]
    private Vector2 distanceRange = new Vector2(100f, 180f);

    /// <summary>
    /// Maximum ground-plane displacement from the initial view.
    /// </summary>
    [SerializeField]
    private float panRadius = 45f;

    /// <summary>
    /// Imported ground elevation used for cursor ray intersection.
    /// </summary>
    [SerializeField]
    private float groundHeight = 0.17353f;

    /// <summary>
    /// Owned perspective camera.
    /// </summary>
    private Camera view;

    /// <summary>
    /// Walkable ground bounds in world X and Z.
    /// </summary>
    private Rect ground;

    /// <summary>
    /// Home surface providing the same seasonal material beyond the playable area.
    /// </summary>
    private Terrain terrain;

    /// <summary>
    /// Four strips of grass outside the grid, without collision or navigation.
    /// </summary>
    private Mesh grass;

    /// <summary>
    /// Grass layer parameters shared by the four strips.
    /// </summary>
    private MaterialPropertyBlock grassLayer;

    /// <summary>
    /// Ground offsets of the viewport corners at one unit of camera height.
    /// </summary>
    private Rect projection;

    /// <summary>
    /// Last aspect ratio used to project the viewport.
    /// </summary>
    private float projectionAspect;

    /// <summary>
    /// Current bounded pan displacement.
    /// </summary>
    private Vector3 pan;

    /// <summary>Transient story framing independent of the player's pan and zoom.</summary>
    private (Vector3 offset, float start, float seconds) preview;

    /// <summary>
    /// Current clamped zoom distance.
    /// </summary>
    private float distance;

    /// <summary>
    /// Whether an eligible pointer started outside UI.
    /// </summary>
    private bool dragging;

    /// <summary>
    /// Previous pointer screen position.
    /// </summary>
    private Vector2 lastPointer;

    /// <summary>
    /// Tracked touch identity, preventing finger replacement jumps.
    /// </summary>
    private int fingerId = -1;

    /// <summary>
    /// Previous pinch separation, zero when no pinch is active.
    /// </summary>
    private float pinchDistance;

    /// <summary>
    /// Optional actor presentation target.
    /// </summary>
    private Transform followTarget;

    /// <summary>
    /// Target position at handoff, preserving the approved initial framing.
    /// </summary>
    private Vector3 followOrigin;

    /// <summary>
    /// Touches whose initial press belongs to the world rather than UI.
    /// </summary>
    private readonly HashSet<int> worldTouches = new HashSet<int>();

    /// <summary>Whether the chief owns primary pointer gestures.</summary>
    private bool steering;

    /// <summary>
    /// Reserve primary drags for steering while Home is active.
    /// </summary>
    public bool floatingJoystick
    {
        get { return steering; }
        set
        {
            steering = value;
            dragging = false;
            fingerId = -1;
            pinchDistance = 0f;
            worldTouches.Clear();

            if (steering)
                pan = Vector3.zero;
        }
    }

    /// <summary>
    /// Restore the source camera projection and initial framing.
    /// </summary>
    public void ResetView()
    {
        view = GetComponent<Camera>();
        view.orthographic = false;
        view.fieldOfView = fieldOfView;
        projectionAspect = 0f;
        terrain = Terrain.activeTerrain;
        ground = default;
        if (terrain && terrain.gameObject.scene == gameObject.scene)
        {
            var origin = terrain.transform.position;
            var size = terrain.terrainData.size;
            ground = new Rect(origin.x, origin.z, size.x, size.z);
        }

        pan = Vector3.zero;
        distance = Mathf.Clamp(defaultDistance, distanceRange.x, distanceRange.y);
        dragging = false;
        pinchDistance = 0f;
        ApplyView();
    }

    /// <summary>
    /// Follow actor displacement without changing the original projection or angles.
    /// </summary>
    /// <param name="target">Actor view, or null to release following.</param>
    /// <param name="preserveOrigin">Keep framing when replacing the same actor appearance.</param>
    public void Follow(Transform target, bool preserveOrigin = false)
    {
        followTarget = target;
        if (!preserveOrigin)
        {
            preview = default;
            followOrigin = target ? target.position : Vector3.zero;
        }

        ApplyView();
    }

    /// <summary>Ease from the chief to the named site and back while the speaker is visible.</summary>
    /// <param name="position">Scene bounds center of the facility.</param>
    /// <param name="seconds">Total duration including the return.</param>
    public void PreviewSite(Vector3 position, float seconds)
    {
        var forward = transform.forward;
        var center = transform.position + forward * ((groundHeight - transform.position.y) / forward.y);
        var offset = position - center;
        offset.y = 0f;
        preview = (Vector3.ClampMagnitude(offset, panRadius), Time.unscaledTime, seconds);
    }

    /// <summary>
    /// Set a zoom distance within the authored bounds.
    /// </summary>
    /// <param name="value">Requested source camera distance.</param>
    public void SetDistance(float value)
    {
        distance = Mathf.Clamp(value, distanceRange.x, distanceRange.y);
        ApplyView();
    }

    /// <summary>
    /// Move the view on the imported ground plane within its authored boundary.
    /// </summary>
    /// <param name="delta">World-space ground displacement.</param>
    public void Pan(Vector3 delta)
    {
        delta.y = 0f;
        if (ground.width > 0f)
        {
            var forward = transform.forward;
            var center = transform.position + forward * ((groundHeight - transform.position.y) / forward.y);
            delta.x = Mathf.Clamp(center.x + delta.x, ground.xMin, ground.xMax) - center.x;
            delta.z = Mathf.Clamp(center.z + delta.z, ground.yMin, ground.yMax) - center.z;
        }

        pan = Vector3.ClampMagnitude(pan + delta, panRadius);
        ApplyView();
    }

    /// <summary>
    /// Initialize the authored source view.
    /// </summary>
    private void Awake()
    {
        ResetView();
    }

    /// <summary>
    /// Clear gesture ownership when this component is disabled.
    /// </summary>
    private void OnDisable()
    {
        dragging = false;
        fingerId = -1;
        pinchDistance = 0f;
        worldTouches.Clear();
    }

    /// <summary>
    /// Process mouse or touch input without moving through UI gestures.
    /// </summary>
    private void Update()
    {
        if (!view || !view.enabled)
            return;

        if (Input.touchCount > 0)
        {
            UpdateTouches();

            return;
        }

        fingerId = -1;
        pinchDistance = 0f;
        worldTouches.Clear();
        int button = floatingJoystick ? 1 : 0;
        if (Input.GetMouseButtonDown(button))
        {
            dragging = !OverUI(-1);
            lastPointer = Input.mousePosition;
        }

        if (Input.GetMouseButton(button) && dragging)
        {
            Drag(lastPointer, Input.mousePosition);
            lastPointer = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(button))
            dragging = false;

        if (!OverUI(-1) && Mathf.Abs(Input.mouseScrollDelta.y) > 0f)
            SetDistance(distance - Input.mouseScrollDelta.y * 5f);
    }

    /// <summary>
    /// Follow the rendered actor after the fixed movement host updates.
    /// </summary>
    private void LateUpdate()
    {
        if (!view || !view.enabled)
            return;

        if (followTarget)
            ApplyView();

        if (ground.width > 0f)
            DrawGrass();
    }

    /// <summary>
    /// Apply the original Utility.CameraToFocus projection, then the import translation.
    /// </summary>
    private void ApplyView()
    {
        transform.rotation = Quaternion.Euler(viewAngles);
        Vector3 forward = transform.forward;
        Vector3 projected = new Vector3(sourceFocus.x, 0f, sourceFocus.z);
        projected += new Vector3(-forward.x / forward.y, 0f, -forward.z / forward.y) * sourceFocus.y;
        var displacement = followTarget ? followTarget.position - followOrigin : Vector3.zero;
        if (preview.seconds > 0f)
        {
            float t = (Time.unscaledTime - preview.start) / preview.seconds;
            if (t >= 1f)
                preview = default;
            else
                displacement += preview.offset * Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 3f);
        }

        transform.position = projected + worldOffset + pan + displacement - forward * distance;
    }

    /// <summary>
    /// Fill the background only when a corner of the view leaves the terrain.
    /// </summary>
    private void DrawGrass()
    {
        if (projectionAspect != view.aspect)
            ProjectGround();

        var position = transform.position;
        float height = position.y - groundHeight;
        if (position.x + height * projection.xMin >= ground.xMin
            && position.x + height * projection.xMax <= ground.xMax
            && position.z + height * projection.yMin >= ground.yMin
            && position.z + height * projection.yMax <= ground.yMax)
            return;

        if (!grass)
            CreateGrass();

        Graphics.DrawMesh(grass, Matrix4x4.identity, terrain.materialTemplate, terrain.gameObject.layer,
            view, 0, grassLayer, ShadowCastingMode.Off, true);
    }

    /// <summary>
    /// Continue the flat grass to the far plane using the terrain's day and weather shading.
    /// </summary>
    private void CreateGrass()
    {
        float edge = view.farClipPlane;
        float left = ground.xMin;
        float right = ground.xMax;
        float bottom = ground.yMin;
        float top = ground.yMax;
        float y = groundHeight;
        grass = new Mesh { name = "Home Distant Grass" };
        grass.vertices = new[]
        {
            new Vector3(left, y, bottom), new Vector3(left, y, top),
            new Vector3(right, y, top), new Vector3(right, y, bottom),
            new Vector3(left - edge, y, bottom - edge), new Vector3(left - edge, y, top + edge),
            new Vector3(right + edge, y, top + edge), new Vector3(right + edge, y, bottom - edge)
        };
        grass.triangles = new[]
        {
            4, 5, 1, 4, 1, 0, 5, 6, 2, 5, 2, 1,
            6, 7, 3, 6, 3, 2, 7, 4, 0, 7, 0, 3
        };
        grass.RecalculateNormals();

        var layer = terrain.terrainData.terrainLayers[0];
        grassLayer = new MaterialPropertyBlock();
        grassLayer.SetTexture("_Control", terrain.terrainData.GetAlphamapTexture(0));
        for (int i = 0; i < 4; i++)
        {
            grassLayer.SetTexture("_Splat" + i, layer.diffuseTexture);
            grassLayer.SetVector("_DiffuseRemapScale" + i, layer.diffuseRemapMax);
            grassLayer.SetVector("_MaskMapRemapScale" + i, layer.maskMapRemapMax);
            grassLayer.SetFloat("_Smoothness" + i, layer.smoothness);
        }
    }

    /// <summary>
    /// Release the optional background when Home unloads.
    /// </summary>
    private void OnDestroy()
    {
        if (grass)
            Destroy(grass);
    }

    /// <summary>
    /// Project all four corners because the view is both pitched and rotated.
    /// </summary>
    private void ProjectGround()
    {
        projectionAspect = view.aspect;
        var min = Vector2.positiveInfinity;
        var max = Vector2.negativeInfinity;
        for (int i = 0; i < 4; i++)
        {
            var direction = view.ViewportPointToRay(new Vector3(i % 2, i / 2)).direction;
            var offset = new Vector2(direction.x, direction.z) / -direction.y;
            min = Vector2.Min(min, offset);
            max = Vector2.Max(max, offset);
        }

        projection = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>
    /// Translate a screen gesture using two intersections with the same ground plane.
    /// </summary>
    /// <param name="previous">Previous screen position.</param>
    /// <param name="current">Current screen position.</param>
    private void Drag(Vector2 previous, Vector2 current)
    {
        var plane = new Plane(Vector3.up, new Vector3(0f, groundHeight, 0f));
        Ray before = view.ScreenPointToRay(previous);
        Ray after = view.ScreenPointToRay(current);
        if (plane.Raycast(before, out float a) && plane.Raycast(after, out float b))
            Pan(before.GetPoint(a) - after.GetPoint(b));
    }

    /// <summary>
    /// Handle single-finger pan and two-finger pinch without gesture handoff jumps.
    /// </summary>
    private void UpdateTouches()
    {
        for (int index = 0; index < Input.touchCount; index++)
        {
            Touch touch = Input.GetTouch(index);
            if (touch.phase == TouchPhase.Began && !OverUI(touch.fingerId))
                worldTouches.Add(touch.fingerId);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                worldTouches.Remove(touch.fingerId);
        }

        Touch first = Input.GetTouch(0);
        if (Input.touchCount == 2)
        {
            Touch second = Input.GetTouch(1);
            float separation = Vector2.Distance(first.position, second.position);
            bool blocked = !worldTouches.Contains(first.fingerId) || !worldTouches.Contains(second.fingerId)
                || OverUI(first.fingerId) || OverUI(second.fingerId);
            var center = (first.position + second.position) * 0.5f;
            if (!blocked && pinchDistance > 0f)
            {
                if (floatingJoystick)
                    Drag(lastPointer, center);

                SetDistance(distance * pinchDistance / Mathf.Max(1f, separation));
            }

            lastPointer = center;

            pinchDistance = blocked ? 0f : separation;
            dragging = false;
            fingerId = -1;

            return;
        }

        pinchDistance = 0f;
        if (floatingJoystick || Input.touchCount != 1)
        {
            dragging = false;

            return;
        }

        if (first.phase == TouchPhase.Began)
        {
            dragging = !OverUI(first.fingerId);
            fingerId = first.fingerId;
            lastPointer = first.position;
        }

        if (dragging && first.fingerId == fingerId && first.phase == TouchPhase.Moved)
            Drag(lastPointer, first.position);

        lastPointer = first.position;
        if (first.phase == TouchPhase.Ended || first.phase == TouchPhase.Canceled)
        {
            dragging = false;
            fingerId = -1;
        }
    }

    /// <summary>
    /// Check whether a pointer currently belongs to the event-system UI.
    /// </summary>
    /// <param name="pointerId">Mouse or touch pointer identifier.</param>
    /// <returns>True when UI should retain the gesture.</returns>
    private bool OverUI(int pointerId)
    {
        return EventSystem.current && EventSystem.current.IsPointerOverGameObject(pointerId);
    }
}
