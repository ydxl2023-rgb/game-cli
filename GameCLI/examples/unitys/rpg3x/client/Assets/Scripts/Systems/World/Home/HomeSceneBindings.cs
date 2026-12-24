using UnityEngine;
using Oathx.Pathfinder;

/// <summary>
/// Serialized scene resources only; never advances or owns a battle.
/// </summary>
public sealed class HomeSceneBindings : MonoBehaviour
{
    /// <summary>
    /// Baked navigation asset.
    /// </summary>
    [SerializeField]
    private GridMapAsset navigationAsset;

    /// <summary>Ordered reusable chopping anchors, each facing its own tree trunk.</summary>
    [SerializeField]
    private Transform[] timberPoints;

    /// <summary>Tree positions and facing directions sampled at Home startup.</summary>
    public Transform[] harvestPoints
    {
        get { return timberPoints; }
    }

    /// <summary>
    /// Authored joystick template.
    /// </summary>
    [SerializeField]
    private GameObject joystickPrefab;

    /// <summary>
    /// Show the runtime navigation grid and accepted movement route.
    /// </summary>
    [SerializeField]
    private bool showNavigation;

    /// <summary>Authored work points and worker presentation.</summary>
    [SerializeField]
    private HomeMineView mine;

    /// <summary>Authored basin center, independent of attackable facilities.</summary>
    [SerializeField]
    private Transform lifeSpring;

    /// <summary>Read the scene position once during Home setup.</summary>
    public Vector3 springCenter => lifeSpring.position;

    /// <summary>Scene instance shared by the healing zone and siege objective.</summary>
    public Transform springBuilding => lifeSpring;

    /// <summary>One shared, world-space emitter for all healed allies.</summary>
    [SerializeField]
    private ParticleSystem healing;

    /// <summary>Shadowless lights mounted inside the village lanterns.</summary>
    [SerializeField]
    private Light[] streetLights;

    /// <summary>Independent office facade and its night window mask.</summary>
    [SerializeField]
    private MeshRenderer officeWindows;

    /// <summary>Walkable approach outside the office door.</summary>
    [SerializeField]
    private Transform officeVisit;

    /// <summary>Physical mailbox beside the office.</summary>
    [SerializeField]
    private Transform villageMailbox;

    /// <summary>Destination for the HUD mail shortcut.</summary>
    public Vector3 mailboxDestination
    {
        get { return villageMailbox.Find("VisitPoint").position; }
    }

    /// <summary>Anchor above the box for the read action.</summary>
    public Vector3 mailAnchor
    {
        get { return villageMailbox.Find("MailAnchor").position; }
    }

    /// <summary>Horizontal distance to the box, independent of office door access.</summary>
    /// <param name="chief">Village chief ground position.</param>
    /// <returns>Squared distance to the mailbox post.</returns>
    public float MailDistanceSquared(Vector2 chief)
    {
        var mail = villageMailbox.position;

        return (chief - new Vector2(mail.x, mail.z)).sqrMagnitude;
    }

    /// <summary>Accept visitors at the door or the mailbox.</summary>
    /// <param name="chief">Chief position on the ground plane.</param>
    /// <returns>Whether the chief can read mail.</returns>
    public bool NearOffice(Vector2 chief)
    {
        var door = officeVisit.position;

        return (chief - new Vector2(door.x, door.z)).sqrMagnitude <= 4f
            || MailDistanceSquared(chief) <= 6.25f;
    }

    /// <summary>Route the selected prop to its own walkable approach.</summary>
    /// <param name="ray">Pointer ray from the Home camera.</param>
    /// <param name="approach">Mailbox approach resolved against the current grid.</param>
    /// <param name="destination">Walkable arrival position.</param>
    /// <returns>Whether an office object was selected.</returns>
    public bool TryGetOfficeDestination(Ray ray, Vector3 approach, out Vector3 destination)
    {
        if (villageMailbox.GetComponent<BoxCollider>().Raycast(ray, out _, 1000f))
        {
            destination = approach;

            return true;
        }

        destination = officeVisit.position;

        return officeVisit.parent.GetComponent<BoxCollider>().Raycast(ray, out _, 1000f);
    }

    /// <summary>Switch the glass and its pool of light together at sunset and sunrise.</summary>
    /// <param name="night">Whether the village is in its night phase.</param>
    public void SetStreetLights(bool night)
    {
        var properties = new MaterialPropertyBlock();

        foreach (var lamp in streetLights)
        {
            var mesh = lamp.GetComponentInParent<MeshRenderer>();
            mesh.GetPropertyBlock(properties);
            properties.SetColor("_EmissionColor", night ? lamp.color : Color.black);
            mesh.SetPropertyBlock(properties);
            lamp.enabled = night;
        }

        officeWindows.GetPropertyBlock(properties, 0);
        properties.SetColor("_EmissionColor", night ? officeWindows.sharedMaterial.GetColor("_EmissionColor") : Color.black);
        officeWindows.SetPropertyBlock(properties, 0);
    }

    /// <summary>Two rising marks starting beside the affected character.</summary>
    public void ShowSpringHealing(Vector3 position)
    {
        // Keep clinic pulses active even when the spring is hidden.
        if (healing.transform.parent == lifeSpring)
        {
            healing.transform.SetParent(transform, false);
            var main = healing.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            healing.Play();
        }

        var pulse = new ParticleSystem.EmitParams
        {
            position = position + new Vector3(-0.45f, 1.35f, 0),
            velocity = Vector3.up * 1.5f,
            startSize = 0.55f
        };
        healing.Emit(pulse, 1);
        pulse.position = position + new Vector3(0.45f, 0.85f, 0);
        pulse.startSize = 0.38f;
        healing.Emit(pulse, 1);
    }

    /// <summary>Scene-owned gold mine.</summary>
    public HomeMineView goldMine => mine;

    /// <summary>
    /// Current scene navigation display preference.
    /// </summary>
    public bool navigationVisible
    {
        get
        {
            return showNavigation;
        }
    }

    /// <summary>
    /// Pass authored resources to the composed world without retaining ownership.
    /// </summary>
    /// <param name="world">World owning this loaded scene.</param>
    /// <param name="controller">Scene camera.</param>
    public void Bind(HomeDisplayWorld world, HomeCamera controller)
    {
        world.InstallSceneResources(navigationAsset, joystickPrefab, transform, controller, this);
    }
}

