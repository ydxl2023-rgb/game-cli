using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Owns one lane's particles, projectiles and combo appearance without advancing its report.</summary>
public sealed class BattleLaneEffects : MonoBehaviour
{
    /// <summary>Source skill-play identities that require their exact recovered particles.</summary>
    [SerializeField]
    private int[] sourceEffectKeys;

    /// <summary>Exact source cast particles, including explicit empty source entries.</summary>
    [SerializeField]
    private GameObject[] sourceCastEffects;

    /// <summary>Exact source impact particles in skill-play key order.</summary>
    [SerializeField]
    private GameObject[] sourceHitEffects;

    /// <summary>Exact source projectile particles in skill-play key order.</summary>
    [SerializeField]
    private GameObject[] sourceProjectileEffects;

    /// <summary>Source particle mapping selected by the current frozen choreography.</summary>
    private int sourceEffectIndex = -1;

    /// <summary>Native projectiles owned by the current source action.</summary>
    private readonly List<Transform> sourceProjectiles = new List<Transform>();

    /// <summary>Original bullet starts corresponding to the current native projectiles.</summary>
    private readonly List<Vector3> sourceProjectileStarts = new List<Vector3>();

    /// <summary>Original bullet destinations corresponding to the current native projectiles.</summary>
    private readonly List<Vector3> sourceProjectileEnds = new List<Vector3>();

    /// <summary>Original playback keys paired with authored effect hierarchies.</summary>
    [SerializeField]
    private int[] effectKeys;

    /// <summary>Cast effects in playback-key order.</summary>
    [SerializeField]
    private GameObject[] castEffects;

    /// <summary>Hit effects in playback-key order.</summary>
    [SerializeField]
    private GameObject[] hitEffects;

    /// <summary>Bullet visual independent of the muzzle flash.</summary>
    [SerializeField]
    private GameObject projectilePrefab;

    /// <summary>Final ground slash of the boss skill.</summary>
    [SerializeField]
    private GameObject bossFinish;

    /// <summary>Post-defeat debris.</summary>
    [SerializeField]
    private GameObject defeatDebris;

    /// <summary>Active combo status icon.</summary>
    [SerializeField]
    private Sprite comboIcon;

    /// <summary>Effects owned by this lane and advanced on its playback clock.</summary>
    private readonly List<BattleEffectView> liveEffects = new List<BattleEffectView>();

    /// <summary>Projectile currently travelling toward its recorded victim.</summary>
    private Transform projectile;

    /// <summary>Projectile origin frozen at cast time.</summary>
    private Vector3 projectileStart;

    /// <summary>Projectile destination frozen at cast time.</summary>
    private Vector3 projectileEnd;

    /// <summary>Original playback key used for the current effect lookup.</summary>
    private int effectIndex;

    /// <summary>Visible combo buff retained until the current encounter ends.</summary>
    private SpriteRenderer comboStatus;

    /// <summary>Particle multiplier set synchronously by the report owner.</summary>
    private float playbackSpeed = 1;

    /// <summary>Selects authored particle keys for the next frozen action.</summary>
    /// <param name="play">Frozen action choreography.</param>
    /// <param name="source">Whether this report uses original multi-member presentation.</param>
    /// <returns>Whether the original source effect entry exists.</returns>
    public bool Select(Config.FightPlay play, bool source)
    {
        effectIndex = System.Array.IndexOf(effectKeys, play.ID);
        sourceEffectIndex = source ? System.Array.IndexOf(sourceEffectKeys, play.ID) : -1;

        return sourceEffectIndex >= 0;
    }

    /// <summary>Plays the original combo icon on the already selected striker.</summary>
    /// <param name="striker">Current lane-owned striker transform.</param>
    public void ShowCombo(Transform striker)
    {
        ClearEncounter();
        var icon = new GameObject("ComboRateUp").AddComponent<SpriteRenderer>();
        comboStatus = icon;
        icon.transform.SetParent(striker, false);
        icon.transform.localPosition = new Vector3(0, 1.35f / striker.localScale.y, 0);
        icon.transform.localScale = Vector3.one * (.19f / striker.localScale.y);
        icon.sprite = comboIcon;
        icon.sortingOrder = 85;
    }

    /// <summary>Creates the selected cast effect and legacy projectile at the original cast boundary.</summary>
    /// <param name="play">Frozen choreography.</param>
    /// <param name="source">Whether the selected action has original source effects.</param>
    /// <param name="from">Lane-local striker position.</param>
    /// <param name="to">Lane-local original first-target position.</param>
    /// <param name="direction">Original allied or enemy direction.</param>
    public void PlayCast(Config.FightPlay play, bool source, Vector3 from, Vector3 to, int direction)
    {
        if (source)
        {
            if (sourceCastEffects[sourceEffectIndex])
                SpawnSourceEffect(sourceCastEffects[sourceEffectIndex], from + new Vector3(
                    play.SourceCastX * direction, play.SourceCastY, play.SourceCastZ), direction);
        }
        else if (effectIndex >= 0 && castEffects[effectIndex])
            SpawnEffect(castEffects[effectIndex], play.ID == 8000001 ? to + Vector3.right * .5f : from, 1);

        if (!source && play.Projectile != 0)
        {
            projectile = SpawnEffect(projectilePrefab, from + Vector3.up * .55f, 1).transform;
            projectileStart = from + Vector3.up * .55f;
            projectileEnd = to + Vector3.up * .45f;
        }
    }

    /// <summary>Creates one source bullet at the caller's exact FireTime and frozen target mount.</summary>
    /// <param name="start">Original lane-local bullet start.</param>
    /// <param name="end">Original lane-local target mount.</param>
    /// <param name="direction">Original striker direction.</param>
    public void FireSourceProjectile(Vector3 start, Vector3 end, int direction)
    {
        var prefab = sourceProjectileEffects[sourceEffectIndex];
        if (!prefab)
            throw new System.InvalidOperationException("A source projectile is missing its verified particle asset.");

        var bullet = SpawnSourceEffect(prefab, start, direction).transform;
        var facing = (end - start) * direction;
        bullet.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
        sourceProjectiles.Add(bullet);
        sourceProjectileStarts.Add(start);
        sourceProjectileEnds.Add(end);
    }

    /// <summary>Samples bullets from the lane's absolute action time without a second action clock.</summary>
    /// <param name="actionTime">Lane-owned elapsed action time.</param>
    /// <param name="play">Frozen choreography.</param>
    public void AdvanceProjectiles(float actionTime, Config.FightPlay play)
    {
        if (projectile)
            projectile.localPosition = Vector3.Lerp(projectileStart, projectileEnd,
                Mathf.Clamp01((actionTime - play.CastDelay)
                    / Mathf.Max(.01f, play.HitTimes[0] - play.CastDelay)));

        float progress = play.BulletMoveTime <= 0 ? 1
            : Mathf.Clamp01((actionTime - play.BulletDelay) / play.BulletMoveTime);
        float eased = 1 - Mathf.Cos(progress * Mathf.PI * .5f);
        for (int index = 0; index < sourceProjectiles.Count; index++)
            if (sourceProjectiles[index])
                sourceProjectiles[index].localPosition = Vector3.Lerp(
                    sourceProjectileStarts[index], sourceProjectileEnds[index], eased);
    }

    /// <summary>Plays an already selected target's hit particle without consuming damage.</summary>
    /// <param name="play">Frozen choreography.</param>
    /// <param name="source">Whether the selected action has original source effects.</param>
    /// <param name="point">Lane-local target root or exact source mount.</param>
    /// <param name="direction">Original target direction.</param>
    /// <param name="impact">Current ordered impact index.</param>
    public void PlayHit(Config.FightPlay play, bool source, Vector3 point, int direction, int impact)
    {
        if (source)
        {
            if (sourceHitEffects[sourceEffectIndex])
                SpawnSourceEffect(sourceHitEffects[sourceEffectIndex], point + new Vector3(
                    play.HitX * direction, play.HitY, play.HitZ), direction);
        }
        else if (effectIndex >= 0 && hitEffects[effectIndex])
        {
            bool cleave = play.ID == 8000001;
            SpawnEffect(cleave && impact == 2 ? bossFinish : hitEffects[effectIndex],
                point + (cleave ? Vector3.right * .55f : Vector3.up * .4f), 1);
        }
    }

    /// <summary>Plays debris after the lane's actual Boss death hold.</summary>
    /// <param name="position">Original lane-local debris position.</param>
    public void PlayDebris(Vector3 position)
    {
        SpawnEffect(defeatDebris, position, 1);
    }

    /// <summary>Advances existing particle lifetime using the original unmultiplied frame delta.</summary>
    /// <param name="elapsed">Original frame delta; each particle already owns the current multiplier.</param>
    public void Tick(float elapsed)
    {
        for (int index = liveEffects.Count - 1; index >= 0; index--)
        {
            if (liveEffects[index])
                liveEffects[index].Tick(elapsed);
            else
                liveEffects.RemoveAt(index);
        }
    }

    /// <summary>Propagates the synchronous battle multiplier to current particles.</summary>
    /// <param name="speed">Current playback multiplier.</param>
    public void SetPlaybackSpeed(float speed)
    {
        playbackSpeed = speed;
        foreach (var effect in liveEffects)
            if (effect)
                effect.SetPlaybackSpeed(speed);
    }

    /// <summary>Releases the current action's bullets before another action begins.</summary>
    public void EndAction()
    {
        if (projectile)
            Destroy(projectile.gameObject);
        projectile = null;
        foreach (var source in sourceProjectiles)
            if (source)
                Destroy(source.gameObject);
        sourceProjectiles.Clear();
        sourceProjectileStarts.Clear();
        sourceProjectileEnds.Clear();
    }

    /// <summary>Releases the combo appearance at the original encounter boundary.</summary>
    public void ClearEncounter()
    {
        if (comboStatus)
            Destroy(comboStatus.gameObject);
        comboStatus = null;
    }

    /// <summary>Retires all particles and bullets synchronously before scene unload.</summary>
    public void Close()
    {
        EndAction();
        ClearEncounter();
        foreach (var effect in liveEffects)
            if (effect)
                Destroy(effect.gameObject);
        liveEffects.Clear();
    }

    /// <summary>Creates a scoped particle effect using authored modules and the lane clock.</summary>
    /// <param name="prefab">Authored particle hierarchy.</param>
    /// <param name="position">Lane-local effect origin.</param>
    /// <param name="scale">Uniform visual scale.</param>
    /// <returns>The playback owner of the created effect.</returns>
    private BattleEffectView SpawnEffect(GameObject prefab, Vector3 position, float scale)
    {
        var instance = Instantiate(prefab, transform);
        instance.transform.localPosition = position;
        instance.transform.localScale *= scale;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
            renderer.sortingOrder = 75;

        var playback = instance.AddComponent<BattleEffectView>();
        playback.Initialize(2.8f);
        playback.SetPlaybackSpeed(playbackSpeed);
        liveEffects.Add(playback);

        return playback;
    }

    /// <summary>Plays a recovered particle with its original hierarchy, direction and lifetime boundary.</summary>
    /// <param name="prefab">Verified original particle prefab.</param>
    /// <param name="position">Room-local original mount.</param>
    /// <param name="direction">Original allied or enemy horizontal direction.</param>
    /// <returns>The particle owner whose clock follows the battle speed.</returns>
    private BattleEffectView SpawnSourceEffect(GameObject prefab, Vector3 position, int direction)
    {
        var instance = Instantiate(prefab, transform);
        instance.transform.localPosition = position;
        instance.transform.localScale = new Vector3(direction, 1, 1);
        instance.transform.rotation = Quaternion.identity;
        var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        bool looping = particles.Any(particle => particle.main.loop);
        float lifetime = looping ? 5f : particles.Select(particle => particle.main.duration
            + particle.main.startDelay.constantMax + particle.main.startLifetime.constantMax).DefaultIfEmpty(0).Max();
        var playback = instance.AddComponent<BattleEffectView>();
        playback.Initialize(lifetime, true);
        playback.SetPlaybackSpeed(playbackSpeed);
        liveEffects.Add(playback);

        return playback;
    }

}
