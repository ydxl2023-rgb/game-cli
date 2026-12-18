using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>Owns one captured Home pointer and translates it into existing runtime intentions.</summary>
public sealed class HomeSceneInput : MonoBehaviour
{
    /// <summary>One actual world renderer and its original ordered click profile.</summary>
    [System.Serializable]
    private sealed class HeroVoice
    {
        /// <summary>Spine renderer hidden when the actor leaves the town.</summary>
        public MeshRenderer visual;

        /// <summary>Original ClickSound choices for this actor.</summary>
        public AudioClip[] clips;
    }

    /// <summary>World actors only, independent of recruitment display portraits.</summary>
    [SerializeField]
    private HeroVoice[] heroVoices;

    /// <summary>Scene-owned non-spatial click source.</summary>
    [SerializeField]
    private AudioSource heroAudio;

    /// <summary>Fixed-position joystick presentation.</summary>
    [SerializeField]
    private ActorJoystick joystick;

    /// <summary>Whether an accepted gesture owns the joystick.</summary>
    private bool gestureActive;

    /// <summary>Camera used for scene raycasts.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>The visitor controlled by the initial town interaction.</summary>
    [SerializeField]
    private int visitorId;

    /// <summary>Stable building instance identifier from the recovered building table.</summary>
    [SerializeField]
    private int buildingId;

    /// <summary>Original hospital pointer collider.</summary>
    [SerializeField]
    private Collider hospitalCollider;

    /// <summary>Authored building entrance hit target.</summary>
    [SerializeField]
    private Collider buildingCollider;

    /// <summary>Authored visitor hit target.</summary>
    [SerializeField]
    private Collider visitorCollider;

    /// <summary>Pointer movement threshold in pixels at the portrait design width.</summary>
    [SerializeField]
    private float clickThreshold = 12f;

    /// <summary>The runtime that explicitly initialized this scene instance.</summary>
    private HomeRuntime owner;

    /// <summary>Validated configuration for input projection and camera smoothing.</summary>
    private Config.Actor playerConfig;

    /// <summary>Initial position of the accepted pointer gesture.</summary>
    private Vector2 pressPosition;

    /// <summary>Whether a pointer gesture remains eligible to click.</summary>
    private bool pressed;

    /// <summary>Whether the current Home presentation permits scene gestures.</summary>
    private bool inputEnabled;

    /// <summary>Whether the original building-cost flight currently permits manual movement.</summary>
    private bool repairInputEnabled = true;

    /// <summary>Identity of the only accepted touch or mouse gesture.</summary>
    private int pointerId;

    /// <summary>Reusable UI hit list, preventing clicks through modal pages.</summary>
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    /// <summary>Binds the current scene executor and validates the authored input projection.</summary>
    /// <param name="runtime">Current Home scene executor.</param>
    /// <param name="config">Validated player movement configuration.</param>
    /// <returns>Whether all original input bindings are usable.</returns>
    public bool Bind(HomeRuntime runtime, Config.Actor config)
    {
        if (!sceneCamera || !hospitalCollider || !buildingCollider || !visitorCollider || buildingId <= 0
            || !joystick || !joystick.Initialize(config.JoystickRadius, config.JoystickSourceWidth))
            return false;

        owner = runtime;
        playerConfig = config;
        SetInputEnabled(false);

        return true;
    }

    /// <summary>Releases the pointer on input transitions and preserves a drag through repeated HUD refreshes.</summary>
    /// <param name="value">Whether the current Home presentation accepts input.</param>
    public void SetInputEnabled(bool value)
    {
        if (value && inputEnabled && gestureActive)
            return;

        CancelPointer();
        inputEnabled = value;
        if (joystick)
            joystick.SetVisible(value && repairInputEnabled);
    }

    /// <summary>Combines the original cost-flight movement gate with the existing page permission.</summary>
    /// <param name="value">Whether the active repair presentation releases movement.</param>
    public void SetRepairInputEnabled(bool value)
    {
        if (value && repairInputEnabled && gestureActive)
            return;

        CancelPointer();
        repairInputEnabled = value;
        if (joystick)
            joystick.SetVisible(inputEnabled && repairInputEnabled);
    }

    /// <summary>Projects the existing joystick after the scene camera has followed its actor.</summary>
    /// <param name="position">Logical player position.</param>
    public void Follow(Vector3 position)
    {
        joystick.Follow(position, sceneCamera);
    }

    /// <summary>Retires input before the scene and logical actors are released.</summary>
    public void Release()
    {
        SetInputEnabled(false);
        if (heroAudio)
            heroAudio.Stop();
        owner = null;
        playerConfig = null;
    }

    /// <summary>Disables superseded prototype hit targets after village initialization.</summary>
    public void HidePrototypeTargets()
    {
        buildingCollider.enabled = false;
        visitorCollider.enabled = false;
    }

    /// <summary>Begins a pointer gesture only outside blocking UI.</summary>
    /// <param name="position">Screen position.</param>
    /// <param name="id">Mouse or touch identifier.</param>
    /// <returns>Whether the gesture was accepted.</returns>
    public bool BeginPointer(Vector2 position, int id)
    {
        if (gestureActive)
            return false;

        pressed = inputEnabled && repairInputEnabled
            && owner != null
            && owner.IsReady()
            && sceneCamera.pixelRect.Contains(position)
            && !IsBlocked(position);
        pressPosition = position;
        pointerId = id;

        gestureActive = pressed;
        if (gestureActive)
            joystick.Begin(position);

        return pressed;
    }

    /// <summary>Cancels click eligibility after dragging beyond the threshold.</summary>
    /// <param name="position">Current screen position.</param>
    /// <returns>Whether the active gesture projected its movement to the player.</returns>
    public bool MovePointer(Vector2 position)
    {
        if (!gestureActive)
            return false;

        if (!inputEnabled || !repairInputEnabled)
        {
            CancelPointer();

            return false;
        }

        Vector2 intent = joystick.Move(position);
        Vector3 forward = Vector3.ProjectOnPlane(sceneCamera.transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(sceneCamera.transform.right, Vector3.up).normalized;
        owner.SetPlayerInput(forward * intent.y + right * (intent.x * playerConfig.HorizontalScale));

        float threshold = clickThreshold * Screen.width / 1080f;
        if ((position - pressPosition).sqrMagnitude > threshold * threshold)
            pressed = false;

        return true;
    }

    /// <summary>Ends a valid gesture and dispatches its authored scene target.</summary>
    /// <param name="position">Release screen position.</param>
    /// <param name="id">Mouse or touch identifier.</param>
    /// <returns>Whether an interaction was accepted by the system.</returns>
    public bool EndPointer(Vector2 position, int id)
    {
        if (id != pointerId)
            return false;

        MovePointer(position);
        bool accepted = pressed && inputEnabled && id == pointerId && owner != null && owner.IsReady();
        CancelPointer();
        if (!accepted || !sceneCamera.pixelRect.Contains(position) || IsBlocked(position))
            return false;

        Ray ray = sceneCamera.ScreenPointToRay(position);
        if (hospitalCollider.Raycast(ray, out _, sceneCamera.farClipPlane))
        {
            Oathx.Core.XPluginUtility.PostEvent(new ReqHospitalVisit());

            return true;
        }

        bool hitBuilding = buildingCollider.Raycast(ray, out RaycastHit buildingHit, sceneCamera.farClipPlane);
        bool hitVisitor = visitorCollider.Raycast(ray, out RaycastHit visitorHit, sceneCamera.farClipPlane);
        if (hitVisitor && (!hitBuilding || visitorHit.distance < buildingHit.distance))
            return owner.ReturnNpc(visitorId);

        if (hitBuilding)
            return owner.VisitBuilding(buildingId);

        if (heroAudio && heroVoices != null)
        {
            HeroVoice selected = null;
            float nearest = sceneCamera.farClipPlane;
            foreach (var voice in heroVoices)
            {
                var visual = voice.visual;
                if (!visual || !visual.enabled || !visual.gameObject.activeInHierarchy
                    || !visual.bounds.IntersectRay(ray, out float distance) || distance >= nearest)
                    continue;

                nearest = distance;
                selected = voice;
            }
            if (selected != null && selected.clips.Length > 0)
            {
                heroAudio.PlayOneShot(selected.clips[Random.Range(0, selected.clips.Length)], 0.5f);

                return true;
            }
        }

        return false;
    }

    /// <summary>Stops logical input and releases the captured pointer.</summary>
    public void CancelPointer()
    {
        pressed = false;
        gestureActive = false;
        if (owner != null)
            owner.SetPlayerInput(Vector3.zero);

        if (joystick)
            joystick.ResetInput();
    }

    /// <summary>Reports whether this scene accepts new movement intent.</summary>
    /// <returns>Whether interaction is enabled.</returns>
    public bool AcceptsInput()
    {
        return inputEnabled && repairInputEnabled && isActiveAndEnabled;
    }

    /// <summary>Reads page and map permission independently of the cost flight's own movement gate.</summary>
    /// <returns>Whether the current Home page still permits the world repair presentation.</returns>
    public bool AllowsPageInput()
    {
        return inputEnabled && isActiveAndEnabled;
    }

    /// <summary>Releases a captured gesture when the component is disabled.</summary>
    private void OnDisable()
    {
        CancelPointer();
    }

    /// <summary>Samples one pointer and rejects multitouch or canceled gestures.</summary>
    private void Update()
    {
        if (owner == null)
            return;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (Input.touchCount > 1 || touch.phase == TouchPhase.Canceled)
                CancelPointer();
            else if (gestureActive && touch.fingerId != pointerId)
                CancelPointer();
            else if (touch.phase == TouchPhase.Began)
                BeginPointer(touch.position, touch.fingerId);
            else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                MovePointer(touch.position);
            else if (touch.phase == TouchPhase.Ended)
                EndPointer(touch.position, touch.fingerId);

            return;
        }

        if (gestureActive && pointerId >= 0)
            CancelPointer();

        if (Input.GetMouseButtonDown(0))
            BeginPointer(Input.mousePosition, -1);

        if (Input.GetMouseButton(0))
            MovePointer(Input.mousePosition);

        if (Input.GetMouseButtonUp(0))
            EndPointer(Input.mousePosition, -1);
    }

    /// <summary>Cancels pending gestures when focus leaves the application.</summary>
    /// <param name="focused">Whether the application has focus.</param>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
            CancelPointer();
    }

    /// <summary>Cancels captured movement when the application is suspended.</summary>
    /// <param name="paused">Whether the application is suspended.</param>
    private void OnApplicationPause(bool paused)
    {
        if (paused)
            CancelPointer();
    }

    /// <summary>Tests current graphic raycasts instead of relying on stale pointer hover state.</summary>
    /// <param name="position">Screen position to test.</param>
    /// <returns>Whether any active UI graphic blocks this pointer.</returns>
    private bool IsBlocked(Vector2 position)
    {
        if (!EventSystem.current)
            return false;

        uiHits.Clear();
        var pointer = new PointerEventData(EventSystem.current) { position = position };

        EventSystem.current.RaycastAll(pointer, uiHits);

        return uiHits.Count > 0;
    }

}
