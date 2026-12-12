using System.Collections;
using UnityEngine;

/// <summary>Owns one building's original construction smoke and committed upgrade world effect.</summary>
public sealed class HomeBuildingWorldView : MonoBehaviour
{
    /// <summary>Original building whose committed notifications this presentation accepts.</summary>
    [SerializeField]
    private int buildingId;

    /// <summary>Existing scene owner that projects committed model state after smoke completes.</summary>
    [SerializeField]
    private HomeOpeningScene scene;

    /// <summary>Original building-specific world-authored construction smoke hierarchy.</summary>
    [SerializeField]
    private GameObject constructionSmoke;

    /// <summary>Original world upgrade effect at this building's configured Bubble transform.</summary>
    [SerializeField]
    private GameObject upgradeGlow;

    /// <summary>Scene-owned two-dimensional source for the recovered original upgrade one-shot.</summary>
    [SerializeField]
    private AudioSource upgradeAudio;

    /// <summary>Original three-second construction presentation, independent of the zero-duration transaction.</summary>
    [SerializeField]
    private float constructionSeconds;

    /// <summary>Original nonloop smoke-emitter lifetime, including source delays and particle tails.</summary>
    [SerializeField]
    private float smokeSeconds;

    /// <summary>Original EffectBehaviour maximum lifetime of the nonloop upgrade emitters.</summary>
    [SerializeField]
    private float upgradeSeconds;

    /// <summary>Existing source mount used by the service countdown or the forge visibility adaptation.</summary>
    [SerializeField]
    private Transform constructionAnchor;

    /// <summary>Original Bubble mount used by repair operations and their incoming payment arcs.</summary>
    [SerializeField]
    private Transform repairAnchor;

    /// <summary>Actual presentation start used to project the source countdown without changing saved progress.</summary>
    private float constructionStartedAt;

    /// <summary>Actual running smoke presentation owned by this component.</summary>
    private Coroutine construction;

    /// <summary>Actual running one-shot world upgrade presentation owned by this component.</summary>
    private Coroutine upgrade;

    /// <summary>Whether original construction smoke currently delays this building's model replacement.</summary>
    public bool constructing
    { get { return construction != null && Time.time < constructionStartedAt + constructionSeconds; } }

    /// <summary>Matches an original building identity without exposing authored scene references.</summary>
    /// <param name="id">Committed notification's building identity.</param>
    /// <returns>Whether this component owns that building's presentation.</returns>
    public bool Matches(int id)
    {
        return buildingId == id;
    }

    /// <summary>Projects the original three-second countdown from the actual running smoke presentation.</summary>
    /// <param name="remainingSeconds">Remaining model-switch presentation time.</param>
    /// <param name="progress">Original elapsed fraction from zero to one.</param>
    /// <returns>Whether the original construction countdown is presently running.</returns>
    public bool TryGetConstruction(out float remainingSeconds, out float progress)
    {
        remainingSeconds = 0;
        progress = 0;
        if (!constructing)
            return false;

        remainingSeconds = Mathf.Max(0f, constructionStartedAt + constructionSeconds - Time.time);
        progress = 1f - remainingSeconds / constructionSeconds;

        return true;
    }

    /// <summary>Returns the authored existing world mount used by the construction countdown.</summary>
    /// <returns>The retained transform position, without an added countdown offset.</returns>
    public Vector3 GetConstructionPosition()
    {
        return constructionAnchor.position;
    }

    /// <summary>Returns the original operation-bubble mount with its source world offset.</summary>
    /// <returns>The source Bubble position plus half a world unit upward.</returns>
    public Vector3 GetRepairBubblePosition()
    {
        return repairAnchor.position + Vector3.up * 0.5f;
    }

    /// <summary>Projects the original BuildingPlayer payment arc in world coordinates.</summary>
    /// <param name="playerWorldPosition">Actual player position frozen when payment presentation starts.</param>
    /// <param name="progress">Original per-coin linear progress from zero to one.</param>
    /// <returns>The original quadratic Bezier point before camera projection.</returns>
    public Vector3 GetRepairFlightPoint(Vector3 playerWorldPosition, float progress)
    {
        Vector3 start = playerWorldPosition + Vector3.up;
        Vector3 end = repairAnchor.position + Vector3.down;
        Vector3 middle = (start + end) * 0.5f + Vector3.up * 2f;
        float remaining = 1f - progress;

        return remaining * remaining * start + 2f * remaining * progress * middle + progress * progress * end;
    }

    /// <summary>Plays an accepted immediate operation without committing or resetting any business data.</summary>
    /// <param name="id">Original building identity.</param>
    /// <param name="previousLevel">Committed input level.</param>
    /// <param name="level">Committed output level.</param>
    /// <returns>Whether this active owner accepted its own actual level change.</returns>
    public bool Play(int id, int previousLevel, int level)
    {
        if (!isActiveAndEnabled || id != buildingId || level != previousLevel + 1)
            return false;

        if (previousLevel == 0)
        {
            if (construction != null)
                return false;

            constructionStartedAt = Time.time;
            construction = StartCoroutine(Construct());
            scene.RefreshBuildingModels();
        }
        else
        {
            if (upgrade != null)
                StopCoroutine(upgrade);

            upgrade = StartCoroutine(Upgrade());
        }

        return true;
    }

    /// <summary>Releases only this presentation when its scene or building owner is disabled.</summary>
    private void OnDisable()
    {
        if (construction != null)
            StopCoroutine(construction);
        if (upgrade != null)
            StopCoroutine(upgrade);

        construction = null;
        upgrade = null;
        if (constructionSmoke)
            StopEffect(constructionSmoke);
        if (upgradeGlow)
            StopEffect(upgradeGlow);
        if (upgradeAudio)
            upgradeAudio.Stop();
    }

    /// <summary>Preserves the source's smoke duration before replacing only the visible building model.</summary>
    /// <returns>The scene-owned presentation coroutine.</returns>
    private IEnumerator Construct()
    {
        PlayEffect(constructionSmoke);

        yield return new WaitForSeconds(constructionSeconds);

        scene.RefreshBuildingModels();

        while (Time.time < constructionStartedAt + smokeSeconds)
            yield return null;

        StopEffect(constructionSmoke);
        construction = null;
    }

    /// <summary>Releases the original one-shot at the lifetime calculated by source EffectBehaviour.</summary>
    /// <returns>The scene-owned effect coroutine.</returns>
    private IEnumerator Upgrade()
    {
        PlayEffect(upgradeGlow);
        upgradeAudio.PlayOneShot(upgradeAudio.clip, 1f);

        yield return new WaitForSeconds(upgradeSeconds);

        StopEffect(upgradeGlow);
        upgrade = null;
    }

    /// <summary>Restarts an authored recovered hierarchy without accumulating old particles.</summary>
    /// <param name="effect">Serialized original smoke or upgrade effect owned by this component.</param>
    private static void PlayEffect(GameObject effect)
    {
        effect.SetActive(true);
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(false);
        }
    }

    /// <summary>Clears an owned effect when completed, interrupted or released.</summary>
    /// <param name="effect">Serialized original smoke or upgrade effect owned by this component.</param>
    private static void StopEffect(GameObject effect)
    {
        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

        effect.SetActive(false);
    }
}
