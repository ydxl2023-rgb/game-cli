using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;

/// <summary>Projects the original per-hero Ghost material block through instance-owned Spine overrides.</summary>
public sealed class HomeGraveyardGhost : MonoBehaviour
{
    /// <summary>Actual owned hero identity, distinct from the native actor instance.</summary>
    [SerializeField]
    private int heroId;

    /// <summary>Exact source hero renderer supplied by native scene authoring.</summary>
    [SerializeField]
    private SkeletonRenderer skeleton;

    /// <summary>Authored actor that supplies replacement visuals without retaining prefab dependencies.</summary>
    [SerializeField]
    private ActorShape actorShape;

    /// <summary>Normal-pass source formula recovered from the original compiled shader.</summary>
    [SerializeField]
    private Shader ghostShader;

    /// <summary>Private transient replacements keyed by original Spine material.</summary>
    private readonly Dictionary<Material, Material> replacements = new Dictionary<Material, Material>();

    /// <summary>Original renderer property-block mechanism, isolated from shared material assets.</summary>
    private MaterialPropertyBlock properties;

    /// <summary>Reads actual current health and applies no durable or UI-owned death state.</summary>
    /// <param name="village">Existing authoritative hero owner.</param>
    public void Invalidate(HomeVillageEntity village)
    {
        if (!skeleton)
            return;

        var hero = village.heroes.Find(heroId);
        bool dead = hero && hero.health == 0;
        if (!dead)
        {
            Clear();

            return;
        }

        if (replacements.Count == 0)
        {
            foreach (var material in skeleton.skeletonDataAsset.atlasAssets
                .SelectMany(atlas => atlas.Materials).Distinct())
            {
                var replacement = new Material(material) { shader = ghostShader };
                replacement.name = material.name + "_OriginalGhost_" + heroId;
                replacements.Add(material, replacement);
                skeleton.CustomMaterialOverride.Add(material, replacement);
            }
        }

        var renderer = skeleton.GetComponent<MeshRenderer>();
        renderer.GetPropertyBlock(properties);
        properties.SetFloat("_Ghost", 1);
        renderer.SetPropertyBlock(properties);
    }

    /// <summary>Releases only this instance's overrides and restores the original living material block.</summary>
    public void Clear()
    {
        if (replacements.Count == 0)
            return;

        foreach (var pair in replacements)
        {
            if (skeleton.CustomMaterialOverride.TryGetValue(pair.Key, out var current) && current == pair.Value)
                skeleton.CustomMaterialOverride.Remove(pair.Key);

            Destroy(pair.Value);
        }

        replacements.Clear();
        var renderer = skeleton.GetComponent<MeshRenderer>();
        renderer.GetPropertyBlock(properties);
        properties.SetFloat("_Ghost", 0);
        renderer.SetPropertyBlock(properties);
    }

    /// <summary>Creates the native renderer block at Unity's actual instance initialization boundary.</summary>
    private void Awake()
    {
        properties = new MaterialPropertyBlock();
    }

    /// <summary>Attaches to the actor's current and future visual instances.</summary>
    private void OnEnable()
    {
        if (actorShape)
            actorShape.SubscribeVisual(BindVisual);
    }

    /// <summary>Releases the transient shader materials whenever the actual hero view is disabled.</summary>
    private void OnDisable()
    {
        if (actorShape)
            actorShape.UnsubscribeVisual(BindVisual);

        Clear();
        if (actorShape)
            skeleton = null;
    }

    /// <summary>Restores the previous instance before accepting a replacement or release.</summary>
    /// <param name="visual">Current actor visual, or null while hidden or pending.</param>
    private void BindVisual(SkeletonRenderer visual)
    {
        Clear();
        skeleton = visual;
    }
}
