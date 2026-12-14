using UnityEngine;

/// <summary>Play one shared arrival burst before revealing an NPC or monster.</summary>
public sealed class NpcArrivalView : MonoBehaviour
{
    /// <summary>Delay before the NPC becomes visible.</summary>
    [SerializeField]
    private float revealDelay = 0.2f;

    /// <summary>Total effect lifetime driven by the display world.</summary>
    [SerializeField]
    private float duration = 0.9f;

    /// <summary>Authored particle layers.</summary>
    [SerializeField]
    private ParticleSystem[] particles;

    /// <summary>NPC revealed by this appearance.</summary>
    private GameObject target;

    /// <summary>Elapsed presentation time.</summary>
    private float elapsed;

    /// <summary>Drop the old target when this arrival is returned to the pool.</summary>
    private void OnDisable()
    {
        target = null;
    }

    /// <summary>Start the one-shot effect at the NPC feet.</summary>
    /// <param name="npc">Prepared NPC instance.</param>
    public void Begin(GameObject npc)
    {
        target = npc;
        elapsed = 0f;
        transform.position = npc.transform.position;
        npc.SetActive(false);
        foreach (var particle in particles)
            particle.Play(false);
    }

    /// <summary>Advance the reveal and effect lifetime.</summary>
    /// <param name="deltaTime">Running display time.</param>
    /// <returns>True while the effect should remain alive.</returns>
    public bool Advance(float deltaTime)
    {
        if (!target)
            return false;

        float previous = elapsed;
        elapsed += deltaTime;
        if (previous < revealDelay)
        {
            transform.position = target.transform.position;
            if (elapsed >= revealDelay)
                target.SetActive(true);
        }

        return elapsed < duration;
    }

    /// <summary>Check whether a facility refresh must retain the hidden NPC.</summary>
    /// <param name="npc">NPC being refreshed.</param>
    /// <returns>True before this NPC's reveal instant.</returns>
    public bool IsWaitingFor(GameObject npc)
    {
        return target == npc && elapsed < revealDelay;
    }

    /// <summary>Keep particles aligned with the world presentation clock.</summary>
    /// <param name="paused">Whether particle playback should pause.</param>
    public void SetPaused(bool paused)
    {
        foreach (var particle in particles)
        {
            if (paused)
                particle.Pause(false);
            else if (particle.isPaused)
                particle.Play(false);
        }
    }
}
