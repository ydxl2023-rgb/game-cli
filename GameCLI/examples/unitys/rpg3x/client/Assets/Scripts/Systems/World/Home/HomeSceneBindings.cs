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

