using UnityEngine;

/// <summary>Projects player follow, facility framing and camp zoom on the existing Home camera.</summary>
public sealed class HomeSceneCamera : MonoBehaviour
{
    /// <summary>The authored camera used to project pointer movement.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>The authored camera handle translated across the town.</summary>
    [SerializeField]
    private Transform cameraHandle;

    /// <summary>Limits presentation movement around the initial focus.</summary>
    [SerializeField]
    private float movementRadius = 45f;

    /// <summary>Initial presentation position, independent of gameplay state.</summary>
    private Vector3 origin;

    /// <summary>Player data read by camera presentation, never modified by it.</summary>
    private ActorEntity player;

    /// <summary>Validated configuration for input projection and camera smoothing.</summary>
    private Config.Actor playerConfig;

    /// <summary>Camera offset established once when binding the player.</summary>
    private Vector3 cameraOffset;

    /// <summary>Optional facility framing while an interior page owns the camera.</summary>
    private Vector3? facilityCameraPosition;

    /// <summary>Original first-battle camera focus and zoom.</summary>
    [SerializeField]
    private Vector4 gatheringFocus;

    /// <summary>Original soul-sanctuary focus and zoom from BuildingGameMode.rebirthCameraFocus.</summary>
    [SerializeField]
    private Vector4 graveyardFocus;

    /// <summary>Original temporary sanctuary handle range from FocusTarget's third argument.</summary>
    [SerializeField]
    private Vector2 graveyardVerticalRange;

    /// <summary>Actual zoom borrowed by the sanctuary, zero when the page does not own framing.</summary>
    private float previousGraveyardZoom;

    /// <summary>Camera zoom restored when the group-battle presentation closes.</summary>
    private float previousGatheringZoom;

    /// <summary>Original wide deployment zoom before all heroes arrive.</summary>
    [SerializeField]
    private float gatheringWideZoom = 160f;

    /// <summary>Current deployment camera zoom destination.</summary>
    private float gatheringZoom;

    /// <summary>Source camera speed multiplied by five during interpolation.</summary>
    private float gatheringCameraSpeed;

    /// <summary>Binds the logical player and restores the original initial camera framing.</summary>
    /// <param name="actor">Logical player, independent of its Shape visibility.</param>
    /// <param name="config">Validated follow configuration.</param>
    /// <returns>Whether the original camera bindings are available.</returns>
    public bool Bind(ActorEntity actor, Config.Actor config)
    {
        if (!sceneCamera || !cameraHandle)
            return false;

        player = actor;
        playerConfig = config;
        Vector3 focus = player.position + Vector3.up * 3f;
        Vector3 forward = sceneCamera.transform.forward;
        Vector3 handlePosition = focus - forward * (focus.y / forward.y);
        cameraOffset = handlePosition - player.position;
        cameraHandle.position = handlePosition;

        return true;
    }

    /// <summary>Frames a facility at the original viewport height, or resumes player follow.</summary>
    /// <param name="target">Original resident world position, or null.</param>
    public void FocusFacility(Vector3? target)
    {
        facilityCameraPosition = null;
        if (target.HasValue)
        {
            float depth = sceneCamera.WorldToViewportPoint(target.Value).z;
            Vector3 framed = sceneCamera.ViewportToWorldPoint(new Vector3(.5f, .84f, depth));
            facilityCameraPosition = cameraHandle.position + target.Value - framed;
        }
    }

    /// <summary>Uses the original instant sanctuary focus and restores the actual previous camera on exit.</summary>
    /// <param name="visible">Whether the initialized sanctuary page owns framing.</param>
    public void FocusGraveyard(bool visible)
    {
        if (!visible)
        {
            if (previousGraveyardZoom <= 0)
                return;

            sceneCamera.transform.localPosition = new Vector3(0, 0, -previousGraveyardZoom);
            previousGraveyardZoom = 0;
            facilityCameraPosition = null;
            cameraHandle.position = player.position + cameraOffset;

            return;
        }
        if (previousGraveyardZoom <= 0)
            previousGraveyardZoom = -sceneCamera.transform.localPosition.z;

        var focus = new Vector3(graveyardFocus.x, graveyardFocus.y, graveyardFocus.z);
        Vector3 forward = sceneCamera.transform.forward;
        Vector3 target = focus - forward * (focus.y / forward.y);
        Vector3 local = cameraHandle.parent.InverseTransformPoint(target);
        local.z = Mathf.Clamp(local.z, graveyardVerticalRange.x, graveyardVerticalRange.y);
        facilityCameraPosition = cameraHandle.parent.TransformPoint(local);
        cameraHandle.position = facilityCameraPosition.Value;
        sceneCamera.transform.localPosition = new Vector3(0, 0, -graveyardFocus.w);
    }

    /// <summary>Starts the original wide camp framing and saves the actual previous zoom.</summary>
    /// <returns>The ready-focus camera position borrowed by the screen transition.</returns>
    public Vector3 FocusGathering()
    {
        previousGatheringZoom = -sceneCamera.transform.localPosition.z;
        Vector3 focus = new Vector3(gatheringFocus.x, gatheringFocus.y, gatheringFocus.z);
        Vector3 forward = sceneCamera.transform.forward;
        facilityCameraPosition = focus - forward * (focus.y / forward.y);
        gatheringZoom = gatheringWideZoom;
        gatheringCameraSpeed = 1f;

        return facilityCameraPosition.Value - forward * gatheringFocus.w;
    }

    /// <summary>Moves to the original ready zoom after the last actual camp arrival.</summary>
    public void FinishGathering()
    {
        gatheringZoom = gatheringFocus.w;
        gatheringCameraSpeed = .75f;
    }

    /// <summary>Restores the actual pre-camp zoom and resumes player following.</summary>
    public void EndGathering()
    {
        facilityCameraPosition = null;
        if (previousGatheringZoom > 0)
            sceneCamera.transform.localPosition = new Vector3(0, 0, -previousGatheringZoom);
        previousGatheringZoom = 0;
    }

    /// <summary>Advances once from HomeScene after actor visibility and before world overlays.</summary>
    /// <param name="delta">Original scene presentation delta.</param>
    /// <param name="gathering">Whether the scene currently presents the gathering party.</param>
    public void Tick(float delta, bool gathering)
    {
        float follow = gathering ? gatheringCameraSpeed * 5f * delta
            : 1f - Mathf.Exp(-playerConfig.FollowRate * delta);
        cameraHandle.position = Vector3.Lerp(cameraHandle.position,
            facilityCameraPosition ?? player.position + cameraOffset, follow);
        if (gathering)
        {
            float zoom = Mathf.Lerp(-sceneCamera.transform.localPosition.z, gatheringZoom, follow);
            sceneCamera.transform.localPosition = new Vector3(0, 0, -zoom);
        }
    }

    /// <summary>Releases logical follow ownership without changing actor data.</summary>
    public void Release()
    {
        FocusGraveyard(false);
        EndGathering();
        player = null;
        playerConfig = null;
    }

    /// <summary>Moves the presentation camera using two screen-space points.</summary>
    /// <param name="from">Previous pointer position.</param>
    /// <param name="to">Current pointer position.</param>
    /// <returns>True when both points intersect the town plane.</returns>
    public bool Pan(Vector2 from, Vector2 to)
    {
        if (!sceneCamera || !cameraHandle)
            return false;

        Plane plane = new Plane(Vector3.up, new Vector3(0f, 35.17353f, 0f));
        Ray first = sceneCamera.ScreenPointToRay(from);
        Ray second = sceneCamera.ScreenPointToRay(to);
        if (!plane.Raycast(first, out float firstDistance) || !plane.Raycast(second, out float secondDistance))
            return false;

        Vector3 delta = first.GetPoint(firstDistance) - second.GetPoint(secondDistance);
        Vector3 offset = cameraHandle.position + delta - origin;
        offset.y = 0f;

        cameraHandle.position = origin + Vector3.ClampMagnitude(offset, movementRadius);

        return true;
    }

    /// <summary>Captures the serialized camera setup after scene activation.</summary>
    private void Awake()
    {
        if (!sceneCamera || !cameraHandle)
        {
            enabled = false;

            return;
        }

        origin = cameraHandle.position;
    }

}
