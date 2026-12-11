using UnityEngine;

/// <summary>Plays one particle hierarchy on the same clock as its owning battle lane.</summary>
public sealed class BattleEffectView : MonoBehaviour
{
    /// <summary>Root particle systems whose children share their simulation clock.</summary>
    private ParticleSystem[] particles;

    /// <summary>Elapsed playback time since creation.</summary>
    private float elapsed;

    /// <summary>Maximum lifetime of this one-shot presentation.</summary>
    private float lifetime;

    /// <summary>Current source speed applied once by the owner's manual particle clock.</summary>
    private float playbackSpeed = 1f;

    /// <summary>Freezes automatic simulation and starts the effect from its first frame.</summary>
    /// <param name="duration">Maximum playback lifetime in seconds.</param>
    /// <param name="preserveLoop">Whether source looping emitters retain their authored behavior until disposal.</param>
    public void Initialize(float duration, bool preserveLoop = false)
    {
        lifetime = duration;
        particles = GetComponentsInChildren<ParticleSystem>();
        foreach (var particle in particles)
        {
            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particle.main;
            if (duration > 0 && !preserveLoop)
                main.loop = false;
            particle.Simulate(0, false, true, false);
        }
    }

    /// <summary>Advances every layer once at the selected playback speed.</summary>
    /// <param name="delta">Elapsed owner frame time before the single local speed conversion.</param>
    public void Tick(float delta)
    {
        delta *= playbackSpeed;
        elapsed += delta;
        foreach (var particle in particles)
            particle.Simulate(delta, false, false, false);

        if (lifetime > 0 && elapsed >= lifetime)
            Destroy(gameObject);
    }

    /// <summary>Receives the synchronous source speed notification without advancing particle time.</summary>
    /// <param name="speed">Current local battle multiplier; presentation-only owners retain one.</param>
    internal void SetPlaybackSpeed(float speed)
    {
        playbackSpeed = speed;
    }
}
