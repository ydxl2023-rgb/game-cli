using UnityEngine;
using Oathx.Pathfinder;

/// <summary>
/// Serialized scene resources only; never advances or owns a battle.
/// </summary>
public sealed class HomeSceneBindings : MonoBehaviour
{
    /// <summary>
    /// Actor visual template.
    /// </summary>
    [SerializeField]
    private GameObject actorPrefab;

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
    /// Pass authored resources to the composed world without retaining ownership.
    /// </summary>
    /// <param name="world">World owning this loaded scene.</param>
    /// <param name="controller">Scene camera.</param>
    public void Bind(HomeRenderWorld world, HomeCamera controller)
    {
        world.InstallSceneResources(actorPrefab, navigationAsset, joystickPrefab, transform, controller);
    }
}

