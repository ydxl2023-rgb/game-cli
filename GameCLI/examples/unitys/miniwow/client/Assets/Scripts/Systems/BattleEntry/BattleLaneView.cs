using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Spine.Unity;
using UnityEngine;

/// <summary>Additional native reaction names used by the lane presentation.</summary>
public static class BattleLaneAnimationNames
{
    /// <summary>Original combat resting loop, distinct from town idle.</summary>
    public const string idle = "battle_idle";

    /// <summary>Original per-slot hit reaction, including its authored color timelines.</summary>
    public const string hit = "hit";

    /// <summary>Original dodge reaction.</summary>
    public const string evade = "evade";

    /// <summary>Original derived Boss entrance animation.</summary>
    public const string birth = "birth";

    /// <summary>Original hero celebration and leap animation.</summary>
    public const string jump = "jump";
}

/// <summary>Runs one orthographic room, its actors and its independent report cursor.</summary>
public sealed class BattleLaneView : MonoBehaviour
{
    /// <summary>Original CharacterTeam row state used while traversing columns.</summary>
    private enum FormationRow
    {
        /// <summary>Upper member of a multi-member column.</summary>
        Top,

        /// <summary>Lower member of a multi-member column.</summary>
        Bottom,

        /// <summary>Only member of a column.</summary>
        Middle
    }

    /// <summary>Orthographic room camera.</summary>
    [SerializeField]
    private Camera laneCamera;

    /// <summary>Scrolling map geometry.</summary>
    [SerializeField]
    private Transform rooms;

    /// <summary>Original room groups whose relative movement supplies source parallax.</summary>
    [SerializeField]
    private Transform[] parallax;

    /// <summary>Recovered enemy skeletons.</summary>
    [SerializeField]
    private SkeletonDataAsset[] monsterModels;

    /// <summary>Configuration IDs paired with the skeletons.</summary>
    [SerializeField]
    private int[] monsterIds;

    /// <summary>Model configuration identities paired with original Text mount points.</summary>
    [SerializeField]
    private int[] textModelIds;

    /// <summary>Original Text offsets independent of the skeletal mesh normalization.</summary>
    [SerializeField]
    private Vector3[] textPoints;

    /// <summary>Original hit_2 mounts paired with the same model identities.</summary>
    [SerializeField]
    private Vector3[] buffPoints;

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

    /// <summary>Whether this action's source FireTime has already fired its real projectiles.</summary>
    private bool sourceProjectilePlayed;

    /// <summary>Native projectiles owned by the current source action.</summary>
    private readonly List<Transform> sourceProjectiles = new List<Transform>();

    /// <summary>Original bullet starts corresponding to the current native projectiles.</summary>
    private readonly List<Vector3> sourceProjectileStarts = new List<Vector3>();

    /// <summary>Original bullet destinations corresponding to the current native projectiles.</summary>
    private readonly List<Vector3> sourceProjectileEnds = new List<Vector3>();

    /// <summary>Original hit_1 foot points sharing the explicit text model-key ordering.</summary>
    [SerializeField]
    private Vector3[] footPoints;

    /// <summary>Model identities paired with original mesh transforms and legacy layout input.</summary>
    [SerializeField]
    private int[] nativeModelIds;

    /// <summary>Original renderer local offsets, without height normalization.</summary>
    [SerializeField]
    private Vector3[] nativeMeshPositions;

    /// <summary>Original renderer local scales.</summary>
    [SerializeField]
    private Vector3[] nativeMeshScales;

    /// <summary>Original renderer local rotations.</summary>
    [SerializeField]
    private Quaternion[] nativeMeshRotations;

    /// <summary>Original renderer sorting orders.</summary>
    [SerializeField]
    private int[] nativeMeshOrders;

    /// <summary>Original immutable source columns used only for older reports without layout metadata.</summary>
    [SerializeField]
    private int[] legacyColumns;

    /// <summary>Original immutable elite classifications for reports without presentation metadata.</summary>
    [SerializeField]
    private bool[] legacyElites;

    /// <summary>Original immutable Boss classifications for reports without presentation metadata.</summary>
    [SerializeField]
    private bool[] legacyBosses;

    /// <summary>Original allied team root relative to its source room.</summary>
    [SerializeField]
    private Vector3 heroTeamPosition;

    /// <summary>Original opposing team root relative to its source room.</summary>
    [SerializeField]
    private Vector3 enemyTeamPosition;

    /// <summary>Original individual and column gap values in source order.</summary>
    [SerializeField]
    private Vector3 formationSpacing;

    /// <summary>Original single-member row range.</summary>
    [SerializeField]
    private Vector2 singleRowRange;

    /// <summary>Original upper-row range.</summary>
    [SerializeField]
    private Vector2 upperRowRange;

    /// <summary>Source room view width divided by its scene-strip height.</summary>
    [SerializeField]
    private float sourceCameraAspect;

    /// <summary>Logical ModelRoot objects, separate from each prefab renderer's local transform.</summary>
    private readonly Dictionary<SkeletonAnimation, Transform> modelRoots =
        new Dictionary<SkeletonAnimation, Transform>();

    /// <summary>Final source positions for the current enemy creation order.</summary>
    private Vector3[] enemyStandingPositions;

    /// <summary>Owning page's native component presenter.</summary>
    private BattleNumberPresenter indicators;

    /// <summary>Actual page rectangle displaying this camera.</summary>
    private RectTransform surface;

    /// <summary>Same-owner notification that selects the encounter before its first movement frame.</summary>
    private System.Action<int> encounterChanged;

    /// <summary>Same-owner route result notification emitted by the source exit callback.</summary>
    private System.Action<bool> outcomeAvailable;

    /// <summary>Same-owner Boss attachment or attribute change delivered before later frame polling.</summary>
    private System.Action<int, int, bool> bossHealthChanged;

    /// <summary>Live enemy formation.</summary>
    private readonly List<SkeletonAnimation> enemies = new List<SkeletonAnimation>();

    /// <summary>Health fills in formation order.</summary>
    private readonly List<BattleHealthIndicator> enemyBars = new List<BattleHealthIndicator>();

    /// <summary>Active lane hero.</summary>
    private SkeletonAnimation hero;

    /// <summary>Persistent allied renderers keyed by the frozen battle identity.</summary>
    private readonly Dictionary<int, SkeletonAnimation> alliedActors = new Dictionary<int, SkeletonAnimation>();

    /// <summary>Actual allied health consumed exclusively from ordered report effects.</summary>
    private readonly Dictionary<int, int> alliedHealth = new Dictionary<int, int>();

    /// <summary>Each allied member owns an independent original health indicator.</summary>
    private readonly Dictionary<int, BattleHealthIndicator> alliedBars = new Dictionary<int, BattleHealthIndicator>();

    /// <summary>Original per-member standing positions retained across encounters.</summary>
    private readonly Dictionary<int, Vector3> alliedPositions = new Dictionary<int, Vector3>();

    /// <summary>Hero health fill.</summary>
    private BattleHealthIndicator heroBar;

    /// <summary>Current hero health consumed from the report, independent of animated UI geometry.</summary>
    private int heroHealth;

    /// <summary>Owned camera texture.</summary>
    private RenderTexture target;

    /// <summary>Recorded actions for this lane.</summary>
    private FightAction[] actions;

    /// <summary>Next recorded attack.</summary>
    private int cursor;

    /// <summary>Current wave configuration ID.</summary>
    private int wave;

    /// <summary>Time since the previous action.</summary>
    private FightLane formation;

    /// <summary>Active skeletons keyed by battle instance.</summary>
    private readonly Dictionary<int, SkeletonAnimation> actors = new Dictionary<int, SkeletonAnimation>();

    /// <summary>Health fills keyed by battle instance.</summary>
    private readonly Dictionary<int, BattleHealthIndicator> bars = new Dictionary<int, BattleHealthIndicator>();

    /// <summary>Frozen maximum health by instance.</summary>
    private readonly Dictionary<int, int> maxima = new Dictionary<int, int>();

    /// <summary>Recorded boss instances whose health is shown exclusively by the room HUD.</summary>
    private readonly HashSet<int> bossInstances = new HashSet<int>();

    /// <summary>Boss whose derived death presentation is still playing on this room's clock.</summary>
    private SkeletonAnimation dyingBoss;

    /// <summary>Remaining native death length and source post-animation hold.</summary>
    private float bossDeathTime;

    /// <summary>Boss waiting for its source entrance renderer reveal.</summary>
    private SkeletonAnimation enteringBoss;

    /// <summary>Remaining hidden interval on the owning room's battle clock.</summary>
    private float bossBirthDelay;

    /// <summary>Original attack playback record and cursor within it.</summary>
    private Config.FightPlay choreography;

    /// <summary>Action currently being played.</summary>
    private FightAction playing;

    /// <summary>Elapsed time since the active cast began.</summary>
    private float actionTime;

    /// <summary>Index of the next impact effect.</summary>
    private int nextImpact;

    /// <summary>Index of the next attribute update.</summary>
    private int nextDamage;

    /// <summary>Whether the current cast effect has fired.</summary>
    private bool castPlayed;

    /// <summary>Spine track awaited by the current action.</summary>
    private Spine.TrackEntry activeAttack;

    /// <summary>Remaining hold between room transitions.</summary>
    private float roomPause;

    /// <summary>Model identity by combat instance.</summary>
    private readonly Dictionary<int, int> modelKeys = new Dictionary<int, int>();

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

    /// <summary>Current boss health for the room overlay.</summary>
    public float bossHealth { get; private set; }

    /// <summary>Whether the room contains the stage boss.</summary>
    public bool bossPresent { get; private set; }

    /// <summary>Actor moving for the current hit.</summary>
    private SkeletonAnimation striker;

    /// <summary>Hero position retained while subsequent rooms move past the team.</summary>
    private Vector3 heroStandingPosition;

    /// <summary>Source movement duration used only for passive phase observations.</summary>
    private float movementDuration;

    /// <summary>Remaining entrance time.</summary>
    private float enterTime;


    /// <summary>Whether the lane is settled.</summary>
    private bool finished;

    /// <summary>Whether the source exit has reached its route-result notification.</summary>
    private bool outcomeReady;

    /// <summary>Whether this room has retired before its scene objects are destroyed.</summary>
    private bool closed;

    /// <summary>Source completion and exit sequence owned exclusively by this room.</summary>
    private Sequence roomSequence;

    /// <summary>Source parallel movement, derived Boss birth and hold owned by this room.</summary>
    private Sequence entranceSequence;

    /// <summary>Travel animation.</summary>
    private const string run = "run";

    /// <summary>Attack animation.</summary>
    private const string attack = "attack";

    /// <summary>Defeat animation.</summary>
    private const string death = "death";

    /// <summary>Returns the fraction of actions played.</summary>
    /// <returns>The fraction played.</returns>
    public float Progress()
    {
        if (cursor == actions.Length)
            return 1;

        int encounter = formation.encounters.FindIndex(room => room.waveId == wave);
        int complete = formation.encounters.Take(encounter)
            .Sum(room => room.rounds.Sum(round => round.actions.Count));
        int count = formation.encounters[encounter].rounds.Sum(round => round.actions.Count);

        return (encounter + (float)(cursor - complete) / count) / formation.encounters.Count;
    }

    /// <summary>Reads the final hero health.</summary>
    /// <returns>Whether the hero survived.</returns>
    public bool Survived() {
        return formation.won ?? actions[actions.Length - 1].heroHp > 0;
    }

    /// <summary>Reports whether playback has ended.</summary>
    /// <returns>Whether playback has finished.</returns>
    public bool IsFinished() {
        return finished;
    }

    /// <summary>Reads the source route notification separately from the final exit completion.</summary>
    /// <returns>Whether the route result can appear while its hero is still leaving.</returns>
    public bool OutcomeReady()
    {
        return outcomeReady;
    }

    /// <summary>Reads the selected encounter without converting action progress into UI fill.</summary>
    /// <returns>Zero-based current encounter in this frozen formation.</returns>
    public int EncounterIndex()
    {
        return formation.encounters.FindIndex(encounter => encounter.waveId == wave);
    }

    /// <summary>Connects page-owned projected indicators to this instantiated room.</summary>
    /// <param name="presenter">Page-owned source component presenter.</param>
    /// <param name="viewport">Authored rectangle displaying this room.</param>
    /// <param name="onEncounterChanged">Owning page's synchronous selected-encounter update.</param>
    /// <param name="onOutcomeAvailable">Owning page's synchronous route-result transition.</param>
    /// <param name="onBossHealthChanged">Owning page's synchronous Boss attachment or health transition.</param>
    public void AttachIndicators(BattleNumberPresenter presenter, RectTransform viewport,
        System.Action<int> onEncounterChanged, System.Action<bool> onOutcomeAvailable,
        System.Action<int, int, bool> onBossHealthChanged)
    {
        indicators = presenter;
        surface = viewport;
        foreach (var member in formation.GetMembers())
        {
            var bar = AttachHealth(member, alliedActors[member.instanceId], true);
            alliedBars[member.instanceId] = bar;
            bars[member.instanceId] = bar;
            bar.Fade(0, .3f);
        }
        heroBar = alliedBars[formation.GetMembers()[0].instanceId];
        AttachEnemyHealth();
        encounterChanged = onEncounterChanged;
        outcomeAvailable = onOutcomeAvailable;
        bossHealthChanged = onBossHealthChanged;
        if (bossPresent)
            foreach (var participant in formation.encounters.First(room => room.waveId == wave).enemies)
                if (bossInstances.Contains(participant.instanceId))
                    bossHealthChanged(participant.health, MaximumHealth(participant, false), true);
        encounterChanged(EncounterIndex());
    }

    /// <summary>Connects the camera and initializes combatants.</summary>
    /// <param name="model">Hero skeleton.</param>
    /// <param name="sequence">Lane actions in playback order.</param>
    /// <param name="index">Lane index.</param>
    /// <returns>Camera output for the HUD.</returns>
    /// <param name="path">Frozen lane formation.</param>
    public RenderTexture Open(SkeletonDataAsset model, FightLane path, int index)
    {
        return Open(new[] { model }, path, index);
    }

    /// <summary>Creates each recorded member from the corresponding source-identified skeleton.</summary>
    /// <param name="models">Skeletons in exactly the frozen member order.</param>
    /// <param name="path">Frozen lane identity and actions.</param>
    /// <param name="index">Visible lane position.</param>
    /// <returns>The actual room camera output.</returns>
    public RenderTexture Open(SkeletonDataAsset[] models, FightLane path, int index)
    {
        target = new RenderTexture(1080, 570, 16);
        target.Create();
        laneCamera.targetTexture = target;
        laneCamera.aspect = sourceCameraAspect;
        formation = path;
        actions = path.encounters.SelectMany(room => room.rounds).SelectMany(turn => turn.actions).ToArray();
        rooms.localPosition += Vector3.left * index * 2.3f;
        var members = path.GetMembers();
        if (models.Length != members.Length)
            throw new System.InvalidOperationException("Every member requires its actual source skeleton.");

        var positions = Arrange(members, heroTeamPosition, true);
        for (int slot = 0; slot < members.Length; slot++)
        {
            var member = members[slot];
            alliedPositions.Add(member.instanceId, positions[slot]);
            alliedActors.Add(member.instanceId, Spawn(models[slot], positions[slot] - Vector3.right * 5f,
                member.modelId, facingRight: true));
            alliedHealth.Add(member.instanceId, member.health);
        }
        heroStandingPosition = positions[0];
        hero = alliedActors[members[0].instanceId];
        heroHealth = members[0].health;
        StartWave(actions[0].waveId);

        return target;
    }

    /// <summary>Matches this room's projection and render target to its current UI strip.</summary>
    /// <param name="aspect">Actual width divided by height of the displayed strip.</param>
    public void ResizeViewport(float aspect)
    {
        laneCamera.aspect = aspect;
        int height = Mathf.Max(1, Mathf.RoundToInt(1080 / aspect));
        if (target.height != height)
        {
            laneCamera.targetTexture = null;
            target.Release();
            target.height = height;
            target.Create();
            laneCamera.targetTexture = target;
        }
    }

    /// <summary>Advances movement and recorded attacks.</summary>
    /// <param name="dt">Elapsed playback time.</param>
    /// <param name="elapsed">Frame time in seconds.</param>
    /// <param name="speed">Playback multiplier.</param>
    public void Tick(float elapsed, int speed)
    {
        if (closed)
            return;

        float dt = elapsed * speed;
        SetPlaybackSpeed(speed);
        if (entranceSequence != null)
        {
            float progress = entranceSequence.Elapsed(false);
            enterTime = Mathf.Max(0, movementDuration - progress);
            roomPause = Mathf.Max(0, entranceSequence.Duration(false) - Mathf.Max(progress, movementDuration));
            if (enteringBoss)
                bossBirthDelay = Mathf.Max(0, 1f - progress);
        }
        foreach (var retired in modelRoots.Keys.Where(actor => !actor).ToArray())
            modelRoots.Remove(retired);
        if (dyingBoss)
        {
            bossDeathTime -= dt;
            if (bossDeathTime <= 0)
            {
                dyingBoss.GetComponent<MeshRenderer>().enabled = false;
                SpawnEffect(defeatDebris, Root(dyingBoss).localPosition
                    - Vector3.right * Mathf.Sign(Root(dyingBoss).right.x), 1);
                dyingBoss = null;
            }
        }
        for (int i = liveEffects.Count - 1; i >= 0; i--)
        {
            if (liveEffects[i])
                liveEffects[i].Tick(elapsed);
            else
                liveEffects.RemoveAt(i);
        }
        if (finished)
            return;

        if (roomSequence != null || entranceSequence != null)
            return;
        if (roomPause > 0)
        {
            roomPause -= dt;

            return;
        }
        if (playing != null)
        {
            AdvanceAction(dt);

            return;
        }
        if (cursor == actions.Length)
            return;
        var action=actions[cursor];
        if (wave!=action.waveId)
        {
            StartWave(action.waveId);

            return;
        }
        playing = action;
        striker = actors[action.casterId];
        choreography = action.playback;
        if (choreography == null)
            throw new System.InvalidOperationException("Battle action requires frozen playback data.");

        int id = choreography.ID;
        effectIndex = System.Array.IndexOf(effectKeys, id);
        sourceEffectIndex = formation.members != null && formation.members.Count > 0
            ? System.Array.IndexOf(sourceEffectKeys, id) : -1;
        if (choreography.NameTextID != 0)
            ShowNumber(action.casterId, BattleNumberKind.SkillName,
                string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_SKILL_NAME_FORMAT),
                    CommonText.Get(choreography.NameTextID)));
        var clip = striker.Skeleton.Data.FindAnimation(choreography.Clip);
        if (clip != null)
        {
            activeAttack = striker.AnimationState.SetAnimation(0, choreography.Clip, false);
            activeAttack.Complete += OnAttackComplete;
        }
        actionTime = 0;
        nextImpact = 0;
        nextDamage = 0;
        castPlayed = false;
        sourceProjectilePlayed = false;
        AdvanceAction(0);
    }

    /// <summary>Propagates the source speed notification before any later skeleton or tween update.</summary>
    /// <param name="speed">Current local battle multiplier.</param>
    /// <returns>Whether this current owner accepted the synchronous speed notification.</returns>
    internal bool SetPlaybackSpeed(int speed)
    {
        if (closed)
            return false;

        hero.timeScale = speed;
        foreach (var actor in modelRoots.Keys)
            if (actor)
                actor.timeScale = speed;
        if (entranceSequence != null)
            entranceSequence.timeScale = speed;
        if (roomSequence != null)
            roomSequence.timeScale = speed;
        foreach (var effect in liveEffects)
            if (effect)
                effect.SetPlaybackSpeed(speed);

        return true;
    }

    /// <summary>Retires native callbacks synchronously before the scene unload begins.</summary>
    internal void Close()
    {
        closed = true;
        encounterChanged = null;
        outcomeAvailable = null;
        bossHealthChanged = null;
        entranceSequence?.Kill(false);
        roomSequence?.Kill(false);
        foreach (var bar in alliedBars.Values)
            if (bar)
                indicators.ReleaseHealth(bar);
        alliedBars.Clear();
        foreach (var bar in enemyBars)
            if (bar)
                indicators.ReleaseHealth(bar);
        heroBar = null;
        enemyBars.Clear();
        bars.Clear();
        enteringBoss = null;
        dyingBoss = null;
        if (activeAttack != null)
            activeAttack.Complete -= OnAttackComplete;
        activeAttack = null;
    }

    /// <summary>Reads one actual attacker's health already consumed by this lane.</summary>
    /// <param name="instanceId">Battle-local attacker identity bound to the visible member item.</param>
    /// <returns>The individual current health from playback, without aggregating another member.</returns>
    internal int HeroHealth(int instanceId)
    {
        return alliedHealth[instanceId];
    }

    /// <summary>Fires cast, impact and damage independently at the original playback times.</summary>
    /// <param name="delta">Elapsed playback seconds.</param>
    private void AdvanceAction(float delta)
    {
        actionTime += delta;
        bool cleave = choreography.ID == 8000001;
        float castDelay = sourceEffectIndex >= 0 ? choreography.SourceCastDelay : choreography.CastDelay;
        if (!castPlayed && actionTime >= castDelay)
        {
            castPlayed = true;
            var targetActor = actors[playing.effects[0].targets[0].instanceId];
            Vector3 from = Root(striker).localPosition;
            Vector3 to = Root(targetActor).localPosition;
            if (striker == targetActor && playing.effects[0].targets[0].delta == 0
                && choreography.ID == 2002901)
            {
                ShowNumber(playing.casterId, BattleNumberKind.BeneficialBuff,
                    CommonText.Get(Config.Excel.TEXT_FIGHT_COMBO_BUFF));
                if (comboStatus)
                    Destroy(comboStatus.gameObject);
                var icon = new GameObject("ComboRateUp").AddComponent<SpriteRenderer>();
                comboStatus = icon;
                icon.transform.SetParent(striker.transform, false);
                icon.transform.localPosition = new Vector3(0, 1.35f / striker.transform.localScale.y, 0);
                icon.transform.localScale = Vector3.one * (.19f / striker.transform.localScale.y);
                icon.sprite = comboIcon;
                icon.sortingOrder = 85;
            }
            if (sourceEffectIndex >= 0)
            {
                if (sourceCastEffects[sourceEffectIndex])
                    SpawnSourceEffect(sourceCastEffects[sourceEffectIndex], from + new Vector3(
                        choreography.SourceCastX * (playing.casterId > 0 ? 1 : -1),
                        choreography.SourceCastY, choreography.SourceCastZ), playing.casterId > 0 ? 1 : -1);
            }
            else if (effectIndex >= 0 && castEffects[effectIndex])
            {
                var effect = SpawnEffect(castEffects[effectIndex], cleave ? to + Vector3.right * .5f : from, 1);
            }
            if (sourceEffectIndex < 0 && choreography.Projectile != 0)
            {
                projectile = SpawnEffect(projectilePrefab, from + Vector3.up * .55f, 1).transform;
                projectileStart = from + Vector3.up * .55f;
                projectileEnd = to + Vector3.up * .45f;
            }
        }
        if (sourceEffectIndex >= 0)
            AdvanceSourceProjectiles();
        if (projectile)
            projectile.localPosition = Vector3.Lerp(projectileStart, projectileEnd,
                Mathf.Clamp01((actionTime - choreography.CastDelay)
                    / Mathf.Max(.01f, choreography.HitTimes[0] - choreography.CastDelay)));

        while (nextImpact < playing.effects.Count && actionTime >= ImpactTime(nextImpact))
        {
            foreach (var change in playing.effects[nextImpact].targets)
            {
                if (change.evaded || change.instanceId == playing.casterId && change.delta == 0)
                    continue;
                var point = Root(actors[change.instanceId]).localPosition;
                if (sourceEffectIndex >= 0)
                {
                    if (sourceHitEffects[sourceEffectIndex])
                        SpawnSourceEffect(sourceHitEffects[sourceEffectIndex], SourceHitPoint(change.instanceId)
                            + new Vector3(choreography.HitX * (change.instanceId > 0 ? 1 : -1),
                                choreography.HitY, choreography.HitZ), change.instanceId > 0 ? 1 : -1);
                }
                else if (effectIndex >= 0 && hitEffects[effectIndex])
                    SpawnEffect(cleave && nextImpact == 2 ? bossFinish : hitEffects[effectIndex],
                        point + (cleave ? Vector3.right * .55f : Vector3.up * .4f), 1);

            }
            nextImpact++;
        }
        while (nextDamage < playing.effects.Count && actionTime >= ImpactTime(nextDamage) + choreography.DamageDelay)
        {
            foreach (var change in playing.effects[nextDamage].targets)
                Apply(change);
            nextDamage++;
        }
        if (nextDamage < playing.effects.Count || activeAttack != null
            || actionTime < choreography.Duration + choreography.AdditionalTime)
            return;
        bool targetDied = playing.effects.Any(effect => effect.targets.Any(target => target.health == 0));
        roomPause = bossPresent ? formation.bossActionGap : formation.actionGap;
        if (targetDied)
            roomPause += .5f;
        if (projectile)
            Destroy(projectile.gameObject);
        projectile = null;
        foreach (var source in sourceProjectiles)
            if (source)
                Destroy(source.gameObject);
        sourceProjectiles.Clear();
        sourceProjectileStarts.Clear();
        sourceProjectileEnds.Clear();
        playing = null;
        cursor++;
        if (cursor == actions.Length || actions[cursor].waveId != wave)
        {
            roomPause = 0;
            CompleteEncounter(targetDied);
        }
    }

    /// <summary>Ports the source clear, celebration, coin interval and final departure sequence.</summary>
    /// <param name="targetDied">Whether the local report supplies a post-action death boundary.</param>
    private void CompleteEncounter(bool targetDied)
    {
        var sequence = DOTween.Sequence().SetTarget(this);
        sequence.timeScale = hero.timeScale;
        roomSequence = sequence;

        sequence.OnKill(() =>
        {
            if (ReferenceEquals(roomSequence, sequence))
                roomSequence = null;
        });

        if (targetDied)
            sequence.AppendInterval(.5f);
        bool wonEncounter = cursor == actions.Length ? Survived() : alliedHealth.Values.Any(value => value > 0);
        if (wonEncounter)
        {
            sequence.AppendCallback(() => FadeHeroHealth(0, .5f));
            sequence.AppendInterval(bossPresent ? 1.5f : .2f);
            sequence.AppendCallback(() => PlayAllies(BattleLaneAnimationNames.jump, false));
            sequence.AppendInterval(hero.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.jump).Duration);
            sequence.AppendInterval(1.4f);
        }
        if (cursor < actions.Length)
        {
            sequence.AppendCallback(() => StartWave(actions[cursor].waveId));

            return;
        }

        var exitSequence = DOTween.Sequence();

        exitSequence.InsertCallback(.4f, () =>
        {
            outcomeReady = true;
            outcomeAvailable?.Invoke(wonEncounter);
        });

        if (wonEncounter)
        {
            exitSequence.AppendCallback(() =>
            {
                PlayAllies(run, true);
                FadeHeroHealth(0, .3f);
            });

            foreach (var member in alliedActors)
                if (alliedHealth[member.Key] > 0)
                    exitSequence.Join(Root(member.Value).DOLocalMoveX(
                        Root(member.Value).localPosition.x + 12f, 3f).SetEase(Ease.Linear));
            exitSequence.AppendCallback(() => PlayAllies(BattleLaneAnimationNames.idle, true));
        }
        else
            exitSequence.AppendInterval(1f);
        sequence.Append(exitSequence);
        sequence.AppendCallback(() => finished = true);
    }

    /// <summary>Ports source movement and celebration health fades on the independent UI clock.</summary>
    /// <param name="alpha">Requested source opacity.</param>
    /// <param name="duration">Source UI duration.</param>
    private void FadeHeroHealth(float alpha, float duration)
    {
        foreach (var bar in alliedBars.Values)
            if (bar)
                bar.Fade(alpha, duration);
    }

    /// <summary>Changes only living allied appearances while preserving dead members and their identity.</summary>
    /// <param name="clip">Original authored animation name.</param>
    /// <param name="loop">Whether the original clip loops.</param>
    private void PlayAllies(string clip, bool loop)
    {
        foreach (var member in alliedActors)
            if (alliedHealth[member.Key] > 0)
                Play(member.Value, clip, loop);
    }

    /// <summary>Reads the configured hit point with last-point fallback.</summary>
    /// <param name="index">Zero-based effect index.</param>
    /// <returns>Playback time in seconds.</returns>
    private float ImpactTime(int index)
    {
        var times = choreography.HitTimes;

        int originalHit = playing.effects[index].hitIndex ?? index;

        return times[Mathf.Min(originalHit, times.Count - 1)];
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
        playback.SetPlaybackSpeed(hero.timeScale);
        liveEffects.Add(playback);

        return playback;
    }

    /// <summary>Reuses BattleCharacterEntity.FireBullets and NormalBullet's per-target starts and source ease.</summary>
    private void AdvanceSourceProjectiles()
    {
        if (choreography.Projectile == 0)
            return;

        if (!sourceProjectilePlayed && actionTime >= choreography.BulletDelay)
        {
            sourceProjectilePlayed = true;
            var prefab = sourceProjectileEffects[sourceEffectIndex];
            if (!prefab)
                throw new System.InvalidOperationException(
                    "A source projectile is missing its verified particle asset.");

            int direction = playing.casterId > 0 ? 1 : -1;
            var start = Root(striker).localPosition + new Vector3(choreography.BulletStartX * direction,
                choreography.BulletStartY, choreography.BulletStartZ);
            foreach (var target in playing.effects[0].targets)
            {
                var end = SourceHitPoint(target.instanceId) + new Vector3(
                    choreography.BulletEndX * (target.instanceId > 0 ? 1 : -1),
                    choreography.BulletEndY, choreography.BulletEndZ);
                var bullet = SpawnSourceEffect(prefab, start, direction).transform;
                var facing = (end - start) * direction;
                bullet.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg);
                sourceProjectiles.Add(bullet);
                sourceProjectileStarts.Add(start);
                sourceProjectileEnds.Add(end);
            }
        }
        float progress = choreography.BulletMoveTime <= 0 ? 1
            : Mathf.Clamp01((actionTime - choreography.BulletDelay) / choreography.BulletMoveTime);
        float eased = 1 - Mathf.Cos(progress * Mathf.PI * .5f);
        for (int index = 0; index < sourceProjectiles.Count; index++)
            if (sourceProjectiles[index])
                sourceProjectiles[index].localPosition = Vector3.Lerp(
                    sourceProjectileStarts[index], sourceProjectileEnds[index], eased);
    }

    /// <summary>Reads the exact original hit_1 or hit_2 mount used by the frozen skill play.</summary>
    /// <param name="instanceId">Actual recorded target.</param>
    /// <returns>The source mount converted into this room's local coordinates.</returns>
    private Vector3 SourceHitPoint(int instanceId)
    {
        int index = System.Array.IndexOf(textModelIds, modelKeys[instanceId]);
        if (index < 0)
            throw new System.InvalidOperationException("Missing original target hit point.");

        var point = choreography.HitAtFeet ? footPoints[index] : buffPoints[index];

        return transform.InverseTransformPoint(Root(actors[instanceId]).TransformPoint(point));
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
        playback.SetPlaybackSpeed(hero.timeScale);
        liveEffects.Add(playback);

        return playback;
    }

    /// <summary>Releases the cursor once the Spine track finishes at the selected speed.</summary>
    /// <param name="entry">Completed Spine track.</param>
    private void OnAttackComplete(Spine.TrackEntry entry)
    {
        entry.Complete -= OnAttackComplete;
        activeAttack = null;
        if (striker && striker.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.idle) != null)
            striker.AnimationState.AddAnimation(0, BattleLaneAnimationNames.idle, true, 0);
    }

    /// <summary>Applies one recorded outcome to its battle instance.</summary>
    /// <param name="change">Recorded target outcome.</param>
    private void Apply(FightTarget change)
    {
        var victim = actors[change.instanceId];
        if (change.evaded)
        {
            Play(victim, BattleLaneAnimationNames.evade, false);
            ShowNumber(change.instanceId, BattleNumberKind.Dodge, string.Empty);

            return;
        }
        if (change.instanceId == playing.casterId && change.delta == 0)
            return;

        victim.gameObject.SetActive(true);
        bool allied = alliedActors.ContainsKey(change.instanceId);
        if (change.health == 0 && allied)
            Play(victim, death, false);
        else if (change.delta < 0 && victim != striker && change.health > 0)
            Play(victim, BattleLaneAnimationNames.hit, false);
        var bar = bars[change.instanceId];
        if (bar)
        {
            bar.ChangeHealth(change.health);
            if (change.health == 0)
                bar.Fade(0, .5f);
        }
        if (allied)
            alliedHealth[change.instanceId] = change.health;
        if (victim == hero)
            heroHealth = change.health;
        if (change.health == 0 && !allied)
        {
            if (bossInstances.Contains(change.instanceId))
            {
                Play(victim, death, false);
                dyingBoss = victim;
                bossDeathTime = victim.Skeleton.Data.FindAnimation(death).Duration + .2f;
            }
            else
            {
                SpawnEffect(defeatDebris, Root(victim).localPosition, 1);
                victim.GetComponent<MeshRenderer>().enabled = false;
            }
        }
        if (bossInstances.Contains(change.instanceId))
        {
            bossHealth = (float)change.health / maxima[change.instanceId];
            bossHealthChanged?.Invoke(change.health, maxima[change.instanceId], false);
        }
        if (change.delta != 0)
            ShowNumber(change.instanceId, change.delta > 0 ? BattleNumberKind.Heal : BattleNumberKind.Damage,
                change.delta.ToString("+0;-0;0"));
    }

    /// <summary>Captures the original mount position and jitter before any asynchronous UI guard.</summary>
    /// <param name="instanceId">Recorded target battle identity.</param>
    /// <param name="kind">Actual report-supported original style.</param>
    /// <param name="value">Formatted source title.</param>
    private void ShowNumber(int instanceId, BattleNumberKind kind, string value)
    {
        if (!indicators)
            return;
        int index = System.Array.IndexOf(textModelIds, modelKeys[instanceId]);
        if (index < 0)
            throw new System.InvalidOperationException(
                "Missing original battle Text point for model " + modelKeys[instanceId]);
        Vector3 offset = kind == BattleNumberKind.BeneficialBuff ? buffPoints[index] : textPoints[index];
        if (kind == BattleNumberKind.SkillName)
            offset.y += .2f;
        else if (kind != BattleNumberKind.BeneficialBuff)
        {
            offset.x += Random.Range(-.25f, .25f);
            offset.y += Random.Range(0, .3f);
        }
        Vector3 position = Root(actors[instanceId]).TransformPoint(offset);
        indicators.Show(kind, value, laneCamera, surface, position);
    }

    /// <summary>Instantiates the source ModelRoot, identity part and renderer with original local TRS.</summary>
    /// <param name="asset">Original skeleton.</param>
    /// <param name="position">Source logical model-root position.</param>
    /// <param name="modelId">Frozen model identity selecting original renderer input.</param>
    /// <param name="facingRight">Source world-facing direction of this team.</param>
    /// <returns>The actual renderer's Spine component.</returns>
    private SkeletonAnimation Spawn(SkeletonDataAsset asset, Vector3 position, int modelId, bool facingRight)
    {
        int index = System.Array.IndexOf(nativeModelIds, modelId);
        if (index < 0)
            throw new System.InvalidOperationException("Missing original model layout " + modelId);

        var root = new GameObject("ModelRoot").transform;
        root.SetParent(transform, false);
        root.localPosition = position;
        root.localRotation = facingRight ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        var part = new GameObject("Part" + modelId).transform;
        part.SetParent(root, false);
        var actor = SkeletonAnimation.NewSkeletonAnimationGameObject(asset);
        actor.transform.SetParent(part, false);
        actor.transform.localPosition = nativeMeshPositions[index];
        actor.transform.localRotation = nativeMeshRotations[index];
        actor.transform.localScale = nativeMeshScales[index];
        actor.AnimationState.Data = new Spine.AnimationStateData(actor.Skeleton.Data);
        actor.AnimationState.Data.DefaultMix = 0;
        if (facingRight)
        {
            actor.AnimationState.Data.SetMix(run, BattleLaneAnimationNames.idle, .2f);
            actor.AnimationState.Data.SetMix(BattleLaneAnimationNames.jump, BattleLaneAnimationNames.idle, .2f);
            actor.AnimationState.Data.SetMix(death, BattleLaneAnimationNames.idle, .3f);
            actor.AnimationState.Data.SetMix(BattleLaneAnimationNames.idle, BattleLaneAnimationNames.jump, .2f);
        }
        actor.GetComponent<MeshRenderer>().sortingOrder = nativeMeshOrders[index];
        modelRoots.Add(actor, root);

        return actor;
    }

    /// <summary>Reads the model's owned logical root rather than its offset renderer child.</summary>
    /// <param name="actor">Current or retiring renderer owned by this room.</param>
    /// <returns>The source ModelRoot used by movement and world mounts.</returns>
    private Transform Root(SkeletonAnimation actor)
    {
        return modelRoots[actor];
    }

    /// <summary>Ports CharacterTeam.Enter and SortCharacter, including each immediate prefix re-layout.</summary>
    /// <param name="participants">Frozen creation order.</param>
    /// <param name="teamPosition">Original room-local team root.</param>
    /// <param name="facingRight">Source team orientation.</param>
    /// <returns>Room-local logical positions with the original row ranges and column spacing.</returns>
    private Vector3[] Arrange(FightParticipant[] participants, Vector3 teamPosition, bool facingRight)
    {
        var columns = new[] { new List<int>(), new List<int>(), new List<int>() };
        var positions = new Vector3[participants.Length];
        for (int entered = 0; entered < participants.Length; entered++)
        {
            var participant = participants[entered];
            int index = System.Array.IndexOf(nativeModelIds, participant.modelId);
            int column = participant.column ?? legacyColumns[index];
            if (column < 0 || column >= columns.Length)
                throw new System.InvalidOperationException("Invalid original formation column " + column);
            columns[column].Add(entered);
            float x = formationSpacing.x;
            FormationRow previousRow = FormationRow.Top;
            foreach (var members in columns)
                for (int slot = 0; slot < members.Count; slot++)
                {
                    float y;
                    float localX;
                    FormationRow row;
                    if (entered == 0)
                    {
                        y = Random.Range(singleRowRange.x, singleRowRange.y);
                        localX = -2 * formationSpacing.x;
                        row = FormationRow.Middle;
                    }
                    else
                    {
                        y = (slot + 1) % 2 * Random.Range(upperRowRange.x, upperRowRange.y);
                        row = (slot + 1) % 2 == 1 ? FormationRow.Top : FormationRow.Bottom;
                        if (members.Count == 1)
                        {
                            y = Random.Range(singleRowRange.x, singleRowRange.y);
                            row = FormationRow.Middle;
                        }
                        localX = x - formationSpacing.x;
                        if (slot == 0)
                            localX -= row != previousRow ? formationSpacing.y : formationSpacing.z;
                        previousRow = row;
                        x = localX;
                    }
                    positions[members[slot]] = teamPosition
                        + new Vector3(localX * (facingRight ? 1 : -1), y, y);
                }
        }

        return positions;
    }

    /// <summary>Acquires original projected artwork for an actual current actor.</summary>
    /// <param name="participant">Frozen participant identity and attributes.</param>
    /// <param name="actor">Current actor renderer with an owned logical root.</param>
    /// <param name="isHero">Whether this actor uses the local normalized health convention.</param>
    /// <returns>The page-owned native attribute component.</returns>
    private BattleHealthIndicator AttachHealth(FightParticipant participant, SkeletonAnimation actor, bool isHero)
    {
        int index = System.Array.IndexOf(textModelIds, participant.modelId);
        int modelIndex = System.Array.IndexOf(nativeModelIds, participant.modelId);
        bool elite = !isHero && (participant.isElite ?? legacyElites[modelIndex]);

        return indicators.ShowHealth(laneCamera, surface, Root(actor), textPoints[index], participant,
            MaximumHealth(participant, isHero), isHero, elite);
    }

    /// <summary>Attaches only ordinary and elite enemy components; Boss uses its large HUD exclusively.</summary>
    private void AttachEnemyHealth()
    {
        var definition = formation.encounters.First(room => room.waveId == wave);
        for (int index = 0; index < definition.enemies.Length; index++)
        {
            var participant = definition.enemies[index];
            var bar = bossInstances.Contains(participant.instanceId)
                ? null : AttachHealth(participant, enemies[index], false);
            enemyBars.Add(bar);
            bars[participant.instanceId] = bar;
            if (bar)
                bar.Fade(0, .3f);
        }
    }

    /// <summary>Reads frozen maxima and the immutable numerical convention of older local rule reports.</summary>
    /// <param name="participant">Current frozen participant.</param>
    /// <param name="isHero">Whether the old report stores normalized health percent.</param>
    /// <returns>Maximum health without querying later mutable configuration.</returns>
    private static int MaximumHealth(FightParticipant participant, bool isHero)
    {
        // Rule2 hero HP is normalized percent; original enemy wave HP already denotes its opening maximum.
        return participant.maxHealth ?? (isHero ? 100 : participant.health);
    }

    /// <summary>Plays an available animation and queues idle.</summary>
    /// <param name="actor">Spine actor.</param>
    /// <param name="clip">Animation name.</param>
    /// <param name="loop">Whether playback repeats.</param>
    private static void Play(SkeletonAnimation actor, string clip, bool loop)
    {
        if (actor.Skeleton.Data.FindAnimation(clip) != null)
            actor.AnimationState.SetAnimation(0,clip,loop);
        if (!loop && clip != death && actor.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.idle) != null)
            actor.AnimationState.AddAnimation(0,BattleLaneAnimationNames.idle,true,0);
    }

    /// <summary>Installs the next enemy formation.</summary>
    /// <param name="id">Wave configuration ID.</param>
    private void StartWave(int id)
    {
        enteringBoss = null;
        dyingBoss = null;
        if (comboStatus)
            Destroy(comboStatus.gameObject);
        foreach (var actor in enemies)
            Destroy(Root(actor).gameObject);
        foreach (var bar in enemyBars)
            if (bar)
                indicators.ReleaseHealth(bar);
        enemies.Clear();
        enemyBars.Clear();
        wave = id;
        var definition = formation.encounters.First(room => room.waveId == id);
        enemyStandingPositions = Arrange(definition.enemies, enemyTeamPosition, false);
        bossInstances.Clear();
        foreach (var enemy in definition.enemies)
            if (enemy.isBoss ?? legacyBosses[System.Array.IndexOf(nativeModelIds, enemy.modelId)])
                bossInstances.Add(enemy.instanceId);
        bossPresent = bossInstances.Count > 0;
        bossHealth = bossPresent ? 1 : 0;
        modelKeys.Clear();
        foreach (var member in formation.GetMembers())
            modelKeys.Add(member.instanceId, member.modelId);
        actors.Clear();
        bars.Clear();
        maxima.Clear();
        foreach (var member in formation.GetMembers())
        {
            actors.Add(member.instanceId, alliedActors[member.instanceId]);
            bars.Add(member.instanceId, alliedBars.TryGetValue(member.instanceId, out var allyBar) ? allyBar : null);
            maxima.Add(member.instanceId, MaximumHealth(member, true));
        }
        float bossBirthLength = 0;
        for (int i = 0; i < definition.enemies.Length; i++)
        {
            int model = System.Array.IndexOf(monsterIds,definition.enemies[i].modelId);
            var position = enemyStandingPositions[i] + Vector3.right * 5f;
            var actor = Spawn(monsterModels[model], position, definition.enemies[i].modelId, facingRight: false);
            actor.timeScale = hero.timeScale;
            enemies.Add(actor);
            var participant = definition.enemies[i];
            modelKeys.Add(participant.instanceId, participant.modelId);
            actors.Add(participant.instanceId, actor);
            maxima.Add(participant.instanceId, MaximumHealth(participant, false));
            Play(actor, cursor == 0 ? run : BattleLaneAnimationNames.idle, true);
            if (bossInstances.Contains(participant.instanceId))
            {
                bossHealthChanged?.Invoke(participant.health, MaximumHealth(participant, false), true);
                bossBirthLength = actor.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.birth).Duration;
                actor.AnimationState.Data.SetMix(BattleLaneAnimationNames.birth, BattleLaneAnimationNames.idle, .1f);
                actor.GetComponent<MeshRenderer>().enabled = false;
                enteringBoss = actor;
                bossBirthDelay = 1f;
            }
        }
        if (indicators)
            AttachEnemyHealth();
        encounterChanged?.Invoke(EncounterIndex());
        PlayAllies(run, true);
        FadeHeroHealth(0, .3f);
        BeginEntrance(bossBirthLength);

        striker = null;
    }

    /// <summary>Ports source first-team travel or parallel next-room parallax and derived birth.</summary>
    /// <param name="bossBirthLength">Recovered native length supplied to the source duration wait.</param>
    private void BeginEntrance(float bossBirthLength)
    {
        bool first = cursor == 0;
        movementDuration = first ? 2f : 1.5f;
        enterTime = movementDuration;
        var sequence = DOTween.Sequence().SetTarget(this);
        sequence.timeScale = hero.timeScale;
        entranceSequence = sequence;

        sequence.OnKill(() =>
        {
            if (!ReferenceEquals(entranceSequence, sequence))
                return;
            entranceSequence = null;
            enterTime = 0;
            roomPause = 0;
        });

        if (first)
        {
            foreach (var member in alliedActors)
                sequence.Join(Root(member.Value).DOLocalMoveX(alliedPositions[member.Key].x, movementDuration)
                    .SetEase(Ease.Linear));
        }
        else
        {
            sequence.Join(rooms.DOLocalMoveX(rooms.localPosition.x - 5f, movementDuration).SetEase(Ease.Linear));
            for (int index = 1; index < parallax.Length; index++)
                sequence.Join(parallax[index].DOLocalMoveX(parallax[index].localPosition.x + index,
                    movementDuration).SetEase(Ease.Linear));
        }
        for (int index = 0; index < enemies.Count; index++)
            sequence.Join(Root(enemies[index]).DOLocalMoveX(enemyStandingPositions[index].x, movementDuration)
                .SetEase(Ease.Linear));
        if (enteringBoss)
        {
            var boss = enteringBoss;
            var birthSequence = DOTween.Sequence();
            birthSequence.AppendInterval(1f);

            birthSequence.AppendCallback(() =>
            {
                boss.GetComponent<MeshRenderer>().enabled = true;
                Play(boss, BattleLaneAnimationNames.birth, false);
                enteringBoss = null;
                bossBirthDelay = 0;
            });

            birthSequence.AppendInterval(bossBirthLength);
            sequence.Join(birthSequence);
        }

        sequence.InsertCallback(movementDuration, () =>
        {
            PlayAllies(BattleLaneAnimationNames.idle, true);
            FadeHeroHealth(1, .3f);
            foreach (var bar in enemyBars)
                if (bar)
                    bar.Fade(1, .3f);
            if (first)
                foreach (var enemy in enemies)
                    Play(enemy, BattleLaneAnimationNames.idle, true);
        });

        sequence.AppendInterval(first ? 1f : .5f);
        roomPause = sequence.Duration(false) - movementDuration;
    }

    /// <summary>Releases the camera target even when the report is interrupted.</summary>
    private void OnDestroy()
    {
        Close();
        if(laneCamera)
            laneCamera.targetTexture=null;
        if(target)
        {
            target.Release();
            Destroy(target);
        }
    }
}
