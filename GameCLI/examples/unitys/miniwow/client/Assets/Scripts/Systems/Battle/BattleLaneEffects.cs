using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Original state animator names shared by state creation and trigger playback.</summary>
public static class BattleBuffAnimationNames
{
    /// <summary>Original normal state trigger.</summary>
    public const string trigger = "trigger";

    /// <summary>Original SpriteBuff trigger animation.</summary>
    public const string attack = "attack";
}

/// <summary>Owns one lane's particles, projectiles and combo appearance without advancing its report.</summary>
public sealed class BattleLaneEffects : MonoBehaviour
{
    /// <summary>One original bullet with its own fire delay and lifetime across parent actions.</summary>
    private sealed class ProjectileVisual
    {
        /// <summary>Frozen original path parameters.</summary>
        public Config.FightProjectile definition { get; set; }

        /// <summary>Verified original source particle template.</summary>
        public GameObject prefab { get; set; }

        /// <summary>Current original particle checkout, absent before its fire delay.</summary>
        public BattleEffectView effect { get; set; }

        /// <summary>Whether this bullet already consumed its one original creation callback.</summary>
        public bool fired { get; set; }

        /// <summary>Frozen original start.</summary>
        public Vector3 start { get; set; }

        /// <summary>Original target or team-average endpoint.</summary>
        public Vector3 end { get; set; }

        /// <summary>Original sampled quadratic control.</summary>
        public Vector3 control { get; set; }

        /// <summary>Source fire delay including scattered target interval.</summary>
        public float delay { get; set; }

        /// <summary>Elapsed battle time since the source Fire call.</summary>
        public float elapsed { get; set; }

        /// <summary>Original caster facing used by particle scale and rotation.</summary>
        public int direction { get; set; }
    }

    /// <summary>One source state presentation whose lifetime belongs to a recorded participant and state source.</summary>
    private sealed class BuffVisual
    {
        /// <summary>Actual participant receiving this state.</summary>
        public int instanceId { get; set; }

        /// <summary>Last recorded state operation and frozen presentation.</summary>
        public FightBuffChange state { get; set; }

        /// <summary>Original logical model root borrowed while the participant exists.</summary>
        public Transform root { get; set; }

        /// <summary>Original model-local attachment point.</summary>
        public Vector3 point { get; set; }

        /// <summary>Unspent original attachment delay in battle seconds.</summary>
        public float remainingDelay { get; set; }

        /// <summary>Current source particle checkout.</summary>
        public BattleEffectView effect { get; set; }

        /// <summary>Whether removal owns immediate disposal of this original looping particle.</summary>
        public bool looping
        { get; set; }

        /// <summary>Original animator attached to that particle, when supplied by the source.</summary>
        public Animator animator { get; set; }
    }

    /// <summary>Original state particle keys paired with native source assets.</summary>
    [SerializeField]
    private string[] buffParticleKeys;

    /// <summary>Native original state particle templates in stable key order.</summary>
    [SerializeField]
    private GameObject[] buffParticlePrefabs;

    /// <summary>Visual state instances indexed by target, definition and original source identity.</summary>
    private readonly Dictionary<(int targetId, int buffId, int sourceId), BuffVisual> buffs =
        new Dictionary<(int targetId, int buffId, int sourceId), BuffVisual>();

    /// <summary>Source skill-play identities that require their exact recovered particles.</summary>
    [SerializeField]
    private int[] sourceEffectKeys;

    /// <summary>Exact source cast particles, including explicit empty source entries.</summary>
    [SerializeField]
    private GameObject[] sourceCastEffects;

    /// <summary>Original particle resource identities shared by array-authored cast timelines.</summary>
    [SerializeField]
    private string[] sourceParticleKeys;

    /// <summary>Verified original particle templates in the same stable resource-key order.</summary>
    [SerializeField]
    private GameObject[] sourceParticlePrefabs;

    /// <summary>Original sound resource identities used by authored action timelines.</summary>
    [SerializeField]
    private string[] soundKeys;

    /// <summary>Verified original sound clips in the same stable key order.</summary>
    [SerializeField]
    private AudioClip[] soundClips;

    /// <summary>Original shield impacts shared by all installed heroes and monsters.</summary>
    [SerializeField]
    private AudioClip[] blockSounds;

    /// <summary>Both accuracy misses and dodges use this same original sound list.</summary>
    [SerializeField]
    private AudioClip[] missSounds;

    /// <summary>Critical damage sounds from the original character sound tables.</summary>
    [SerializeField]
    private AudioClip[] criticalSounds;

    /// <summary>Hero model identities whose original profiles supply both exit sounds.</summary>
    [SerializeField]
    private int[] voicedHeroIds;

    /// <summary>Original shared death response.</summary>
    [SerializeField]
    private AudioClip[] heroDeathSounds;

    /// <summary>Original shared escape response.</summary>
    [SerializeField]
    private AudioClip[] heroFleeSounds;

    /// <summary>Common gain verified against every installed reaction profile at authoring time.</summary>
    [SerializeField]
    private float reactionVolume;

    /// <summary>Lane-owned one-shot source, stopped when its room is retired.</summary>
    [SerializeField]
    private AudioSource battleAudio;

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

    /// <summary>Frozen bullets retain their source lifetime after the parent action ends.</summary>
    private readonly List<ProjectileVisual> frozenProjectiles = new List<ProjectileVisual>();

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

    /// <summary>Plays one original cast-array entry attached to its actual logical character root.</summary>
    /// <param name="key">Original Particles.Name resource key.</param>
    /// <param name="root">Actual caster's logical root.</param>
    /// <param name="offset">Original local particle offset.</param>
    /// <param name="direction">Actual caster facing.</param>
    /// <returns>Whether the original entry names a particle to play.</returns>
    public bool PlayCastParticle(string key, Transform root, Vector3 offset, int direction)
    {
        if (string.IsNullOrEmpty(key))
            return false;

        int index = System.Array.IndexOf(sourceParticleKeys, key);
        if (index < 0 || index >= sourceParticlePrefabs.Length || !sourceParticlePrefabs[index])
            throw new System.InvalidOperationException("The original cast particle is not installed: " + key);

        var particle = SpawnSourceEffect(sourceParticlePrefabs[index], Vector3.zero, direction);
        particle.transform.SetParent(root, false);
        particle.transform.localPosition = offset;
        particle.transform.rotation = Quaternion.identity;
        particle.transform.localScale = new Vector3(direction, 1, 1);

        return true;
    }

    /// <summary>Plays one original timeline sound without changing its sample pitch at battle speed changes.</summary>
    /// <param name="key">Original sound identity.</param>
    /// <param name="volume">Original per-entry volume.</param>
    /// <returns>Whether the entry names a sound to play.</returns>
    public bool PlaySound(string key, float volume)
    {
        if (string.IsNullOrEmpty(key))
            return false;

        int index = System.Array.IndexOf(soundKeys, key);
        if (index < 0 || index >= soundClips.Length || !soundClips[index])
            throw new System.InvalidOperationException("The original battle sound is not installed: " + key);

        battleAudio.PlayOneShot(soundClips[index], volume);

        return true;
    }

    /// <summary>Plays the configured response only for heroes with a nonempty original profile.</summary>
    /// <param name="modelId">Frozen hero configuration identity.</param>
    /// <param name="flee">Whether the report explicitly records an escape instead of death.</param>
    public void PlayHeroExit(int modelId, bool flee)
    {
        if (voicedHeroIds == null || System.Array.IndexOf(voicedHeroIds, modelId) < 0)
            return;

        var clips = flee ? heroFleeSounds : heroDeathSounds;
        battleAudio.PlayOneShot(clips[Random.Range(0, clips.Length)], reactionVolume);
    }

    /// <summary>Play one response at the damage boundary in the original hit-result priority order.</summary>
    /// <param name="target">Frozen target outcome. A zero delta alone does not imply a miss.</param>
    /// <returns>The clip dispatched to the lane, or null for an ordinary hit.</returns>
    public AudioClip PlayReaction(FightTarget target)
    {
        AudioClip[] clips;
        if (target.blocked == true)
            clips = blockSounds;
        else if (target.evaded || target.missed == true)
            clips = missSounds;
        else if (target.critical == true)
            clips = criticalSounds;
        else
            return null;

        var clip = clips[Random.Range(0, clips.Length)];
        battleAudio.PlayOneShot(clip, reactionVolume);

        return clip;
    }

    /// <summary>Plays a recorded revival on its owner without replacing the outer action's effect selection.</summary>
    /// <param name="play">Detached original revival choreography.</param>
    /// <param name="root">Revived character's original logical root, retained as the particle parent.</param>
    /// <param name="direction">Revived character's original facing.</param>
    public void PlayRevival(Config.FightPlay play, Transform root, int direction)
    {
        int index = System.Array.IndexOf(sourceEffectKeys, play.ID);
        if (index < 0 || !sourceCastEffects[index])
            throw new System.InvalidOperationException("A recorded revival is missing its original effect mapping.");

        var particle = SpawnSourceEffect(sourceCastEffects[index], root.localPosition + new Vector3(
            play.SourceCastX * direction, play.SourceCastY, play.SourceCastZ), direction);
        particle.transform.SetParent(root, true);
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

    /// <summary>Queues original FireTime groups and per-target scattered paths without numerical effects.</summary>
    /// <param name="definition">Frozen original projectile parameters.</param>
    /// <param name="start">Original caster position including source start offset.</param>
    /// <param name="ends">Ordered target mounts including original end offsets.</param>
    /// <param name="direction">Original caster facing.</param>
    /// <param name="fireCount">Original FireTime count bounded by the actual effects.</param>
    public void QueueProjectiles(Config.FightProjectile definition, Vector3 start, Vector3[] ends,
        int direction, int fireCount)
    {
        if (ends.Length == 0)
            return;

        var prefab = sourceProjectileEffects[sourceEffectIndex];
        if (!prefab)
            throw new System.InvalidOperationException("A frozen bullet has no verified original particle.");

        var kind = (BattleProjectileKind)definition.BulletKind;
        if (kind != BattleProjectileKind.Normal && kind != BattleProjectileKind.Curve
            && kind != BattleProjectileKind.Scattered && kind != BattleProjectileKind.Lightning)
            throw new System.InvalidOperationException("Unknown original projectile implementation.");

        for (int shot = 0; shot < fireCount; shot++)
        {
            bool reverse = definition.Reverse2 && shot % 2 == 1;
            int count = kind == BattleProjectileKind.Scattered || kind == BattleProjectileKind.Lightning
                ? ends.Length : 1;
            for (int target = 0; target < count; target++)
            {
                Vector3 end = kind == BattleProjectileKind.Scattered || kind == BattleProjectileKind.Lightning
                    ? ends[target]
                    : ends.Aggregate(Vector3.zero, (sum, value) => sum + value) / ends.Length;
                Vector3 origin = kind == BattleProjectileKind.Lightning && target > 0 ? ends[target - 1] : start;
                if (kind != BattleProjectileKind.Normal && kind != BattleProjectileKind.Lightning)
                    origin.z = end.z = Mathf.Max(origin.z, end.z);
                float horizontal = kind == BattleProjectileKind.Scattered
                    ? Random.Range(definition.PointHMin, definition.PointHMax) : definition.PointHMin;
                float vertical = kind == BattleProjectileKind.Scattered
                    ? Random.Range(definition.PointVMin, definition.PointVMax) : definition.PointVMin;
                frozenProjectiles.Add(new ProjectileVisual {
                    definition = definition,
                    prefab = prefab,
                    start = origin,
                    end = end,
                    control = BattleProjectilePath.Control(origin, end, horizontal, vertical, reverse),
                    direction = direction,
                    delay = definition.FireTimes[shot] + target
                        * (kind == BattleProjectileKind.Lightning ? definition.EjectTime : definition.Interval)
                });
                if (definition.Reverse1)
                    reverse = !reverse;
            }
        }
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

    /// <summary>Consumes one recorded state operation without running any numerical state logic.</summary>
    /// <param name="instanceId">Actual target instance from this lane.</param>
    /// <param name="change">Frozen state operation.</param>
    /// <param name="root">Original logical model root.</param>
    /// <param name="point">Original model-local hit point selected by the frozen presentation.</param>
    public void ChangeBuff(int instanceId, FightBuffChange change, Transform root, Vector3 point)
    {
        var key = (instanceId, change.buffId, change.sourceId);
        buffs.TryGetValue(key, out var visual);
        if (change.operation == FightBuffOperation.Remove)
        {
            if (visual != null && visual.looping && visual.effect)
                Destroy(visual.effect.gameObject);
            buffs.Remove(key);
        }
        else if (change.operation == FightBuffOperation.Add || change.operation == FightBuffOperation.Refresh)
        {
            if (visual == null)
            {
                visual = new BuffVisual {
                    instanceId = instanceId,
                    state = change,
                    root = root,
                    point = point,
                    remainingDelay = change.presentation != null ? change.presentation.delay : 0
                };

                buffs.Add(key, visual);
                if (visual.remainingDelay <= 0)
                    AttachBuff(visual);
            }
            else
                visual.state = change;
        }
        else if (visual != null && visual.animator)
        {
            visual.animator.Play(change.presentation != null && change.presentation.playType == 1
                ? BattleBuffAnimationNames.attack : BattleBuffAnimationNames.trigger);
        }
    }

    /// <summary>Reads only the original freeze appearance, independent of numerical turn restrictions.</summary>
    /// <param name="instanceId">Current lane participant.</param>
    /// <returns>Whether an attached recorded state freezes this actor's animation.</returns>
    public bool IsFrozen(int instanceId)
    {
        return buffs.Values.Any(visual => visual.instanceId == instanceId && visual.remainingDelay <= 0
            && visual.state.presentation != null && visual.state.presentation.playType == 2);
    }

    /// <summary>Releases looping state particles and pending attachments; one-shots finish on the lane clock.</summary>
    /// <param name="instanceId">Actual participant being retired.</param>
    public void ClearBuffs(int instanceId)
    {
        foreach (var key in buffs.Keys.Where(key => key.targetId == instanceId).ToArray())
        {
            var visual = buffs[key];
            if (visual.looping && visual.effect)
                Destroy(visual.effect.gameObject);
            buffs.Remove(key);
        }
    }

    /// <summary>Advances existing particle lifetime using the original unmultiplied frame delta.</summary>
    /// <param name="elapsed">Original frame delta; each particle already owns the current multiplier.</param>
    public void Tick(float elapsed)
    {
        AdvanceFrozenProjectiles(elapsed * playbackSpeed);
        foreach (var visual in buffs.Values)
        {
            if (visual.remainingDelay <= 0)
                continue;

            visual.remainingDelay -= elapsed * playbackSpeed;
            if (visual.remainingDelay <= 0)
                AttachBuff(visual);
        }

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
        if (battleAudio)
            battleAudio.Stop();
        frozenProjectiles.Clear();
        ClearEncounter();
        buffs.Clear();
        foreach (var effect in liveEffects)
            if (effect)
                Destroy(effect.gameObject);
        liveEffects.Clear();
    }

    /// <summary>Samples original bullet lifetimes independently of the parent action's animation.</summary>
    /// <param name="delta">Elapsed battle time after the owner's single speed conversion.</param>
    private void AdvanceFrozenProjectiles(float delta)
    {
        for (int index = 0; index < frozenProjectiles.Count;)
        {
            var visual = frozenProjectiles[index];
            var definition = visual.definition;
            var kind = (BattleProjectileKind)definition.BulletKind;
            visual.elapsed += delta;
            float age = visual.elapsed - visual.delay;
            if (age < 0)
            {
                index++;

                continue;
            }

            if (kind == BattleProjectileKind.Lightning)
            {
                var particle = SpawnSourceEffect(visual.prefab, visual.start, visual.direction, false);
                Vector3 line = (visual.end - visual.start) * visual.direction;
                particle.transform.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
                particle.transform.localScale = new Vector3(
                    new Vector2(line.x, line.y).magnitude / 3f * visual.direction, 1, 1);
                frozenProjectiles.RemoveAt(index);

                continue;
            }

            float lifetime = kind == BattleProjectileKind.Normal
                ? Mathf.Max(definition.MoveTime, definition.TotalTime) : definition.MoveTime;
            if (age >= lifetime)
            {
                if (visual.effect)
                    Destroy(visual.effect.gameObject);
                frozenProjectiles.RemoveAt(index);

                continue;
            }
            if (visual.fired && !visual.effect)
            {
                frozenProjectiles.RemoveAt(index);

                continue;
            }
            if (!visual.fired)
            {
                visual.fired = true;
                visual.effect = SpawnSourceEffect(visual.prefab, visual.start,
                    kind == BattleProjectileKind.Scattered ? 1 : visual.direction);
            }

            float progress = definition.MoveTime <= 0 ? 1 : Mathf.Clamp01(age / definition.MoveTime);
            Vector3 tangent = visual.end - visual.start;
            Vector3 position;
            if (kind == BattleProjectileKind.Normal)
                position = Vector3.Lerp(visual.start, visual.end, 1 - Mathf.Cos(progress * Mathf.PI * .5f));
            else
            {
                position = BattleProjectilePath.Position(visual.start, visual.control, visual.end, progress);
                tangent = BattleProjectilePath.Direction(visual.start, visual.control, visual.end, progress);
            }
            visual.effect.transform.localPosition = position;
            bool rotate = kind == BattleProjectileKind.Normal ? definition.MoveTime > 0 : definition.Rotate;
            tangent *= visual.direction;
            visual.effect.transform.localRotation = rotate
                ? Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg) : Quaternion.identity;
            index++;
        }
    }

    /// <summary>Ports the original delayed state attachment and loop ownership onto the existing effect clock.</summary>
    /// <param name="visual">Current recorded state presentation.</param>
    /// <returns>Whether an original particle was attached for this state.</returns>
    private bool AttachBuff(BuffVisual visual)
    {
        var display = visual.state.presentation;
        if (display == null || string.IsNullOrEmpty(display.particle))
            return false;

        int index = System.Array.IndexOf(buffParticleKeys, display.particle);
        if (index < 0 || index >= buffParticlePrefabs.Length || !buffParticlePrefabs[index])
            throw new System.InvalidOperationException("The recorded state particle is not installed: "
                + display.particle);

        var instance = Instantiate(buffParticlePrefabs[index], visual.root, false);
        instance.transform.localPosition = visual.point
            + new Vector3(display.offsetX, display.offsetY, display.offsetZ);
        instance.transform.rotation = Quaternion.identity;
        instance.transform.localScale = new Vector3(visual.instanceId > 0 ? 1 : -1, 1, 1);
        var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        bool looping = particles.Any(particle => particle.main.loop);
        float lifetime = looping ? 0 : particles.Select(particle => particle.main.duration
            + particle.main.startDelay.constantMax + particle.main.startLifetime.constantMax).DefaultIfEmpty(0).Max();
        var playback = instance.AddComponent<BattleEffectView>();
        playback.Initialize(lifetime, true);
        playback.SetPlaybackSpeed(playbackSpeed);
        liveEffects.Add(playback);
        visual.effect = playback;
        visual.looping = looping;
        visual.animator = instance.GetComponent<Animator>();

        return true;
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
    /// <param name="once">Whether source PlayParticle requested the five-second looping one-shot cap.</param>
    /// <returns>The particle owner whose clock follows the battle speed.</returns>
    private BattleEffectView SpawnSourceEffect(GameObject prefab, Vector3 position, int direction, bool once = true)
    {
        var instance = Instantiate(prefab, transform);
        instance.transform.localPosition = position;
        instance.transform.localScale = new Vector3(direction, 1, 1);
        instance.transform.rotation = Quaternion.identity;
        var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
        bool looping = particles.Any(particle => particle.main.loop);
        float lifetime = looping ? once ? 5f : 0 : particles.Select(particle => particle.main.duration
            + particle.main.startDelay.constantMax + particle.main.startLifetime.constantMax).DefaultIfEmpty(0).Max();
        var playback = instance.AddComponent<BattleEffectView>();
        playback.Initialize(lifetime, true);
        playback.SetPlaybackSpeed(playbackSpeed);
        liveEffects.Add(playback);

        return playback;
    }

}
