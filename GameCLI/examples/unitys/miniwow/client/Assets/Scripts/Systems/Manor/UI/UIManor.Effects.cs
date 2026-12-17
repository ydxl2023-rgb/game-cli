using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Replays only the visual changes between committed territory snapshots.</summary>
public sealed partial class UIManor
{
    /// <summary>Native entry clip for newly generated points.</summary>
    [SerializeField]
    private AnimationClip resourceShow;

    /// <summary>Floating resource after entry.</summary>
    [SerializeField]
    private AnimationClip resourceIdle;

    /// <summary>Scene path clips ordered by original slot.</summary>
    [SerializeField]
    private AnimationClip[] deliveries;

    /// <summary>Separate display objects for removed resource instances.</summary>
    [SerializeField]
    private Image[] deliveredIcons;

    /// <summary>Neutral and returning path lights in pairs.</summary>
    [SerializeField]
    private GameObject[] laneLights;

    /// <summary>Six independent spawn flashes.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] spawnEffects;

    /// <summary>Original upgrade row graphs.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] growthEffects;

    /// <summary>Original star and stage graphs.</summary>
    [SerializeField]
    private BuildingUpgradeEffect[] blessingEffects;

    /// <summary>Previous snapshot retained only through the refresh pass.</summary>
    private ManorView previousManor;

    /// <summary>Continuous display per slot, independent of transaction time.</summary>
    private Coroutine[] resourceLoops;

    /// <summary>At most one outgoing animation per slot.</summary>
    private Coroutine[] deliveryLoops;

    /// <summary>Release every mounted emitter when the page leaves.</summary>
    private void ResetManorEffects()
    {
        previousManor = null;
        resourceLoops = null;
        deliveryLoops = null;
        foreach (var image in deliveredIcons)
            image.transform.parent.gameObject.SetActive(false);

        foreach (var particle in spawnEffects.Concat(growthEffects).Concat(blessingEffects))
            particle.gameObject.SetActive(false);
    }

    /// <summary>Preserve the old instance IDs before the new sprites are bound.</summary>
    /// <param name="view">Committed state or a read-only preview.</param>
    private void PrepareManorEffects(ManorView view)
    {
        previousManor = view.revision != state?.revision ? state : null;
    }

    /// <summary>Drive changed graph and slot identities after layout projection.</summary>
    private void PlayManorEffects()
    {
        resourceLoops ??= new Coroutine[locations.Length];
        deliveryLoops ??= new Coroutine[locations.Length];
        for (int i = 0; i < locations.Length; i++)
        {
            var before = VisiblePoints(previousManor)?.FirstOrDefault(p => p.index == i);
            var current = VisiblePoints(state).FirstOrDefault(p => p.index == i);
            int direction = current == null || current.speed == 0 ? 0 : current.speed < 0 ? 1 : 2;
            for (int mode = 0; mode < 3; ++mode)
                laneLights[3 * i + mode].SetActive(mode == direction);

            if (before?.id == current?.id)
                continue;

            if (resourceLoops[i] != null)
                StopCoroutine(resourceLoops[i]);

            if (deliveryLoops[i] != null)
                StopCoroutine(deliveryLoops[i]);

            deliveredIcons[i].transform.parent.gameObject.SetActive(false);
            spawnEffects[i].gameObject.SetActive(false);
            if (before != null && before.endTime > 0 && before.endTime <= state.now &&
                (before.owner == 1 && before.attacker == 0 && before.workers.Count > 0
                    || state.results.Any(r => r.owner == before.owner && r.resourceId == before.id && r.winner == 1)))
            {
                deliveredIcons[i].sprite = Art(Excel.manorResourceConfig[before.defId].Icon);
                deliveryLoops[i] = StartCoroutine(DeliverResource(i));
            }

            if (current != null)
                resourceLoops[i] = StartCoroutine(DisplayResource(i, previousManor != null));
        }

        if (previousManor != null && state.auraLevel > previousManor.auraLevel)
        {
            int star = previousManor.auraLevel % 31 / 5;
            blessingEffects[star].Play();
        }

        if (previousManor != null && state.level > previousManor.level)
        {
            var old = Excel.manorLevelConfig[previousManor.level];
            var next = Excel.manorLevelConfig[state.level];
            for (int i = 0; i < old.ResourceTypes.Count; i++)
            {
                int row = next.ResourceTypes.IndexOf(old.ResourceTypes[i]);
                if (row >= 0 && next.MaxLevels[row] > old.MaxLevels[i])
                    growthEffects[row].Play();
            }

            if (next.BuyWokerLimit > old.BuyWokerLimit)
                growthEffects[11].Play();

            if (next.WorkerMaxLv > old.WorkerMaxLv)
                growthEffects[12].Play();
        }

        previousManor = null;
    }

    /// <summary>Project the actual show and idle curves onto the resource and case.</summary>
    /// <param name="index">Scene slot.</param>
    /// <param name="added">A live addition instead of page initialization.</param>
    /// <returns>Entry followed by idle while this resource exists.</returns>
    private IEnumerator DisplayResource(int index, bool added)
    {
        var target = locations[index].gameObject;
        if (added)
            spawnEffects[index].Play();

        float start = Time.unscaledTime;
        while (target.activeSelf)
        {
            float elapsed = Time.unscaledTime - start;
            if (added && elapsed < resourceShow.length)
                resourceShow.SampleAnimation(target, elapsed);
            else
            {
                float offset = added ? resourceShow.length : 0;
                resourceIdle.SampleAnimation(target, (elapsed - offset) % resourceIdle.length);
            }

            yield return null;
        }
    }

    /// <summary>Animate a noninteractive copy after committed delivery.</summary>
    /// <param name="index">Source path index.</param>
    /// <returns>Lifetime of the original path.</returns>
    private IEnumerator DeliverResource(int index)
    {
        var target = deliveredIcons[index].transform.parent.gameObject;
        var clip = deliveries[index];
        target.SetActive(true);
        for (float elapsed = 0; elapsed < clip.length; elapsed += Time.unscaledDeltaTime)
        {
            clip.SampleAnimation(target, elapsed);
            yield return null;
        }

        target.SetActive(false);
        deliveryLoops[index] = null;
    }
}
