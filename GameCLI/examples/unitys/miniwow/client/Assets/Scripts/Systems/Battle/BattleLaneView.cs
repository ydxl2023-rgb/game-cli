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
    /// <summary>Original HitPoint values indexing model-authored hit_1 through hit_3 mounts.</summary>
    private enum HitMount
    {
        /// <summary>Original hit_1 ground mount.</summary>
        Down,

        /// <summary>Original hit_2 center mount.</summary>
        Center,

        /// <summary>Original hit_3 upper mount.</summary>
        Up
    }

    /// <summary>Effects owned by this lane without report or actor ownership.</summary>
    [SerializeField]
    private BattleLaneEffects effects;

    /// <summary>Whether this frozen action selected an original source effect entry.</summary>
    private bool useSourceEffects;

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

    /// <summary>Original hit_3 positions in the same stable model order as the other authored mounts.</summary>
    [SerializeField]
    private Vector3[] upPoints;






    /// <summary>Whether this action's source FireTime has already fired its real projectiles.</summary>
    private bool sourceProjectilePlayed;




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

    /// <summary>Recorded deaths already presented, retained until revival or the next enemy room.</summary>
    private readonly HashSet<int> deadInstances = new HashSet<int>();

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

    /// <summary>Next original animation-array callback on the current action clock.</summary>
    private int nextAnimation;

    /// <summary>Cumulative start time of that next original animation.</summary>
    private float nextAnimationTime;

    /// <summary>Whether the original animation array has returned its living owner to idle.</summary>
    private bool animationTimelineComplete;

    /// <summary>Next original particle-array entry on the current action clock.</summary>
    private int nextCastParticle;

    /// <summary>Next original sound-array callback on the current action clock.</summary>
    private int nextSound;

    /// <summary>Renderer borrowed by the current original HideModel interval.</summary>
    private MeshRenderer hiddenRenderer;

    /// <summary>Renderer visibility before the current HideModel interval.</summary>
    private bool hiddenRendererEnabled;

    /// <summary>Whether the current original HideModel start callback has run.</summary>
    private bool hidePlayed;

    /// <summary>Spine track awaited by the current action.</summary>
    private Spine.TrackEntry activeAttack;

    /// <summary>Remaining hold between room transitions.</summary>
    private float roomPause;

    /// <summary>Model identity by combat instance.</summary>
    private readonly Dictionary<int, int> modelKeys = new Dictionary<int, int>();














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

    /// <summary>Lane presentation multiplier, independent of any one actor's recorded frozen animation.</summary>
    private float playbackSpeed = 1;

    /// <summary>Present only on a single-encounter arena camera owned by the duel page.</summary>
    private ArenaBattlePlayback arena;

    /// <summary>Receives campaign round and death updates only during campaign playback.</summary>
    private ManorCampaignPlayback campaign;

    /// <summary>Whether the source exit has reached its route-result notification.</summary>
    private bool outcomeReady;

    /// <summary>Whether this room has retired before its scene objects are destroyed.</summary>
    private bool closed;

    /// <summary>Source completion and exit sequence owned exclusively by this room.</summary>
    private Sequence roomSequence;

    /// <summary>Source parallel movement, derived Boss birth and hold owned by this room.</summary>
    private Sequence entranceSequence;

    /// <summary>Original optional revival timeline at the current ordered effect boundary.</summary>
    private Sequence revivalSequence;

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
        encounterChanged?.Invoke(EncounterIndex());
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
            alliedActors.Add(member.instanceId, Spawn(models[slot],
                positions[slot] - Vector3.right * (arena && arena.tower ? 1.5f : 5f),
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
    public void Tick(float elapsed, float speed)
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
        if (dyingBoss)
        {
            bossDeathTime -= dt;
            if (bossDeathTime <= 0)
            {
                dyingBoss.GetComponent<MeshRenderer>().enabled = false;
                effects.PlayDebris(Root(dyingBoss).localPosition
                    - Vector3.right * Mathf.Sign(Root(dyingBoss).right.x));
                dyingBoss = null;
            }
        }
        effects.Tick(elapsed);
        if (finished)
            return;

        if (roomSequence != null || entranceSequence != null || revivalSequence != null)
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
        if (arena && (cursor == 0 || actions[cursor - 1].round != action.round))
            arena.BeginRound(action.round);
        if (campaign && (cursor == 0 || actions[cursor - 1].round != action.round))
            campaign.BeginRound(action.round);
        if (closed)
            return;

        playing = action;
        striker = actors[action.casterId];
        choreography = action.playback;
        if (choreography == null)
            throw new System.InvalidOperationException("Battle action requires frozen playback data.");

        useSourceEffects = effects.Select(choreography, formation.members != null && formation.members.Count > 0);
        if (action.kind == FightActionKind.Combo || action.kind == FightActionKind.Counter)
            ShowNumber(action.casterId, action.kind == FightActionKind.Combo
                ? BattleNumberKind.Combo : BattleNumberKind.Counter, string.Empty);
        if (action.kind != FightActionKind.Buff && choreography.NameTextID != 0)
            ShowNumber(action.casterId, BattleNumberKind.SkillName,
                string.Format(CommonText.Get(Config.Excel.TEXT_FIGHT_SKILL_NAME_FORMAT),
                    CommonText.Get(choreography.NameTextID)));
        var clip = striker.Skeleton.Data.FindAnimation(choreography.Clip);
        if (clip != null && action.kind != FightActionKind.Buff
            && (!useSourceEffects || choreography.AnimationClips == null || choreography.AnimationClips.Count == 0))
        {
            activeAttack = striker.AnimationState.SetAnimation(0, choreography.Clip, false);
            activeAttack.Complete += OnAttackComplete;
        }
        actionTime = 0;
        nextImpact = 0;
        nextDamage = 0;
        castPlayed = false;
        nextAnimation = 0;
        nextAnimationTime = 0;
        animationTimelineComplete = false;
        nextCastParticle = 0;
        nextSound = 0;
        hidePlayed = false;
        sourceProjectilePlayed = false;
        if (action.projectile != null && action.kind != FightActionKind.Buff)
            QueueFrozenProjectiles();
        AdvanceAction(0);
    }

    /// <summary>Binds arena-only playback and health updates before spawning either team.</summary>
    /// <param name="owner">Page owning this presentation, without settlement authority.</param>
    internal void BindArena(ArenaBattlePlayback owner)
    {
        arena = owner;
    }

    /// <summary>Mount the stage's exploration scenery behind the same live actor camera.</summary>
    /// <param name="owner">Observer for this viewing only.</param>
    /// <param name="background">Native map selected by the original room key.</param>
    internal void BindCampaign(ManorCampaignPlayback owner, GameObject background)
    {
        campaign = owner;
        rooms.gameObject.SetActive(false);
        var scenery = Instantiate(background, transform, false);
        var layers = scenery.GetComponentsInChildren<Renderer>();
        var bounds = layers[0].bounds;
        foreach (var layer in layers)
        {
            bounds.Encapsulate(layer.bounds);
            if (layer.sortingOrder == 0)
                layer.sortingOrder = -100;
        }

        scenery.transform.position += Vector3.right * (laneCamera.transform.position.x - bounds.center.x);
    }

    /// <summary>Maintains the original arena camera's horizontal field over portrait aspect changes.</summary>
    /// <param name="aspect">Current width divided by height.</param>
    internal void ResizeArena(float aspect)
    {
        laneCamera.orthographicSize = 4.4f / aspect;

        ResizeViewport(aspect);
    }

    /// <summary>Propagates the source speed notification before any later skeleton or tween update.</summary>
    /// <param name="speed">Current local battle multiplier.</param>
    /// <returns>Whether this current owner accepted the synchronous speed notification.</returns>
    internal bool SetPlaybackSpeed(float speed)
    {
        if (closed)
            return false;

        playbackSpeed = speed;
        foreach (var actor in actors)
            if (actor.Value)
                actor.Value.timeScale = effects.IsFrozen(actor.Key) ? 0 : speed;
        if (entranceSequence != null)
            entranceSequence.timeScale = speed;
        if (roomSequence != null)
            roomSequence.timeScale = speed;
        if (revivalSequence != null)
            revivalSequence.timeScale = speed;
        effects.SetPlaybackSpeed(speed);

        return true;
    }

    /// <summary>Retires native callbacks synchronously before the scene unload begins.</summary>
    internal void Close()
    {
        closed = true;
        arena = null;
        campaign = null;
        encounterChanged = null;
        outcomeAvailable = null;
        bossHealthChanged = null;
        entranceSequence?.Kill(false);
        roomSequence?.Kill(false);
        revivalSequence?.Kill(false);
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
        RestoreHiddenModel();
        effects.Close();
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
        AdvanceAnimationTimeline();
        AdvanceCastTimeline();
        AdvanceSoundTimeline();
        if (useSourceEffects && playing.kind != FightActionKind.Buff && choreography.HideDuration > 0)
        {
            if (!hidePlayed && actionTime >= choreography.HideDelay)
            {
                hidePlayed = true;
                hiddenRenderer = striker.GetComponent<MeshRenderer>();
                hiddenRendererEnabled = hiddenRenderer.enabled;
                hiddenRenderer.enabled = false;
            }
            if (hiddenRenderer && actionTime >= choreography.HideDelay + choreography.HideDuration)
                RestoreHiddenModel();
        }
        float castDelay = useSourceEffects ? choreography.SourceCastDelay : choreography.CastDelay;
        if (!castPlayed && actionTime >= castDelay)
        {
            castPlayed = true;
            var firstTarget = playing.effects.SelectMany(effect => effect.targets).FirstOrDefault();
            var targetActor = firstTarget != null ? actors[firstTarget.instanceId] : striker;
            Vector3 from = Root(striker).localPosition;
            Vector3 to = Root(targetActor).localPosition;
            if (striker == targetActor && firstTarget != null && firstTarget.delta == 0
                && firstTarget.buffs == null && !firstTarget.shield.HasValue
                && choreography.ID == 2002901)
            {
                ShowNumber(playing.casterId, BattleNumberKind.BeneficialBuff,
                    CommonText.Get(Config.Excel.TEXT_FIGHT_COMBO_BUFF));
                effects.ShowCombo(striker.transform);
            }
            if (playing.kind != FightActionKind.Buff
                && (!useSourceEffects || choreography.CastParticleKeys == null
                    || choreography.CastParticleKeys.Count == 0))
                effects.PlayCast(choreography, useSourceEffects, from, to, playing.casterId > 0 ? 1 : -1);
        }
        if (useSourceEffects && playing.kind != FightActionKind.Buff && playing.projectile == null)
            AdvanceSourceProjectiles();
        effects.AdvanceProjectiles(actionTime, choreography);

        bool recordedDirectHits = playing.effects.Any(effect => effect.directHit.HasValue);
        while (nextImpact < playing.effects.Count && actionTime >= ImpactTime(nextImpact))
        {
            if (playing.effects[nextImpact].revival != null)
                break;

            foreach (var change in playing.effects[nextImpact].targets)
            {
                if (change.evaded || change.missed == true || playing.kind == FightActionKind.Buff
                    || recordedDirectHits && playing.effects[nextImpact].directHit != true
                    || change.instanceId == playing.casterId && change.delta == 0
                        && !change.shield.HasValue && change.buffs == null)
                    continue;
                var point = useSourceEffects ? SourceHitPoint(change.instanceId)
                    : Root(actors[change.instanceId]).localPosition;
                effects.PlayHit(choreography, useSourceEffects, point,
                    change.instanceId > 0 ? 1 : -1, nextImpact);

            }
            nextImpact++;
        }
        while (nextDamage < playing.effects.Count && actionTime >= ImpactTime(nextDamage) + choreography.DamageDelay)
        {
            if (playing.effects[nextDamage].revival != null)
            {
                var effect = playing.effects[nextDamage];
                nextDamage++;
                nextImpact = Mathf.Max(nextImpact, nextDamage);
                PlayRevival(effect);

                return;
            }

            foreach (var change in playing.effects[nextDamage].targets)
                Apply(change, playing.effects[nextDamage]);
            nextDamage++;
        }
        if (activeAttack != null && effects.IsFrozen(playing.casterId))
        {
            activeAttack.Complete -= OnAttackComplete;
            activeAttack = null;
        }
        if (nextDamage < playing.effects.Count || activeAttack != null
            || playing.kind != FightActionKind.Buff
                && actionTime < ActionDuration())
            return;
        bool targetDied = playing.effects.Any(effect => effect.targets.Any(target => target.health == 0
            && (!playing.kind.HasValue || target.delta < 0)));
        roomPause = bossPresent ? formation.bossActionGap : formation.actionGap;
        if (targetDied)
            roomPause += .5f;
        RestoreHiddenModel();
        effects.EndAction();
        playing = null;
        cursor++;
        if (cursor == actions.Length || actions[cursor].waveId != wave)
        {
            roomPause = 0;
            if (arena && arena.tower)
                CompleteEncounter(false);
            else if (arena)
                finished = true;
            else
                CompleteEncounter(targetDied);
        }
    }

    /// <summary>Advances original animation callbacks by their configured cumulative durations.</summary>
    /// <returns>Whether a source animation array belongs to the current non-Buff action.</returns>
    private bool AdvanceAnimationTimeline()
    {
        if (!useSourceEffects || playing.kind == FightActionKind.Buff || choreography.AnimationClips == null
            || choreography.AnimationClips.Count == 0)
            return false;

        if (choreography.AnimationClips.Count != choreography.AnimationDurations.Count)
            throw new System.InvalidOperationException("Original animation names and durations must be paired.");

        while (nextAnimation < choreography.AnimationClips.Count && actionTime >= nextAnimationTime)
        {
            if (!deadInstances.Contains(playing.casterId))
                striker.AnimationState.SetAnimation(0, choreography.AnimationClips[nextAnimation], false);
            nextAnimationTime += choreography.AnimationDurations[nextAnimation];
            nextAnimation++;
        }
        if (!animationTimelineComplete && nextAnimation == choreography.AnimationClips.Count
            && actionTime >= nextAnimationTime)
        {
            animationTimelineComplete = true;
            if (!deadInstances.Contains(playing.casterId))
                striker.AnimationState.SetAnimation(0, BattleLaneAnimationNames.idle, true);
        }

        return true;
    }

    /// <summary>Consumes original particle entries at their individual action-relative delays.</summary>
    /// <returns>Whether the action has an original particle array.</returns>
    private bool AdvanceCastTimeline()
    {
        if (!useSourceEffects || playing.kind == FightActionKind.Buff || choreography.CastParticleKeys == null
            || choreography.CastParticleKeys.Count == 0)
            return false;

        int count = choreography.CastParticleKeys.Count;
        if (choreography.CastDelays.Count != count || choreography.CastX.Count != count
            || choreography.CastY.Count != count || choreography.CastZ.Count != count)
            throw new System.InvalidOperationException("Original cast-particle arrays must retain matching lengths.");

        while (nextCastParticle < count && actionTime >= choreography.CastDelays[nextCastParticle])
        {
            effects.PlayCastParticle(choreography.CastParticleKeys[nextCastParticle], Root(striker),
                new Vector3(choreography.CastX[nextCastParticle], choreography.CastY[nextCastParticle],
                    choreography.CastZ[nextCastParticle]), playing.casterId > 0 ? 1 : -1);
            nextCastParticle++;
        }

        return true;
    }

    /// <summary>Reads the joined source animation, hide, particle and hit timeline plus its final tail.</summary>
    /// <returns>Minimum action lifetime in battle seconds.</returns>
    private float ActionDuration()
    {
        if (!useSourceEffects)
            return choreography.Duration + choreography.AdditionalTime;

        float duration = choreography.AnimationDurations != null && choreography.AnimationDurations.Count > 0
            ? choreography.AnimationDurations.Sum() : choreography.Duration;
        duration = Mathf.Max(duration, choreography.HideDelay + choreography.HideDuration);
        if (choreography.CastDelays != null && choreography.CastDelays.Count > 0)
            duration = Mathf.Max(duration, choreography.CastDelays.Max());
        if (choreography.SoundDelays != null && choreography.SoundDelays.Count > 0)
            duration = Mathf.Max(duration, choreography.SoundDelays.Max());
        if (useSourceEffects && choreography.AnimationClips != null && choreography.AnimationClips.Count > 0
            && playing.effects.Count > 0)
            duration = Mathf.Max(duration, Enumerable.Range(0, playing.effects.Count).Max(ImpactTime)
                + choreography.DamageDelay);

        return duration + choreography.AdditionalTime;
    }

    /// <summary>Schedules original one-shot sounds on the same single-conversion action clock.</summary>
    /// <returns>Whether this action contains an original sound array.</returns>
    private bool AdvanceSoundTimeline()
    {
        if (!useSourceEffects || playing.kind == FightActionKind.Buff || choreography.SoundKeys == null
            || choreography.SoundKeys.Count == 0)
            return false;

        int count = choreography.SoundKeys.Count;
        if (choreography.SoundVolumes.Count != count || choreography.SoundDelays.Count != count)
            throw new System.InvalidOperationException("Original sound keys, volumes and delays must be paired.");

        while (nextSound < count && actionTime >= choreography.SoundDelays[nextSound])
        {
            effects.PlaySound(choreography.SoundKeys[nextSound], choreography.SoundVolumes[nextSound]);
            nextSound++;
        }

        return true;
    }

    /// <summary>Releases only the renderer visibility borrowed by the current HideModel interval.</summary>
    private void RestoreHiddenModel()
    {
        if (hiddenRenderer)
            hiddenRenderer.enabled = hiddenRendererEnabled
                && !(playing != null && playing.casterId < 0 && deadInstances.Contains(playing.casterId));
        hiddenRenderer = null;
    }

    /// <summary>Consumes the optional original revival play before later recorded effects advance.</summary>
    /// <param name="effect">Actual heal outcome and detached presentation belonging to its revived instance.</param>
    private void PlayRevival(FightEffect effect)
    {
        var revival = effect.revival;
        var play = revival.playback;
        var actor = actors[revival.instanceId];
        Play(actor, play.Clip, false);
        var sequence = DOTween.Sequence().SetTarget(this);
        sequence.timeScale = playbackSpeed;
        revivalSequence = sequence;

        sequence.OnKill(() =>
        {
            if (ReferenceEquals(revivalSequence, sequence))
                revivalSequence = null;
        });

        sequence.InsertCallback(play.SourceCastDelay, () => effects.PlayRevival(play,
            Root(actor), revival.instanceId > 0 ? 1 : -1));

        sequence.InsertCallback(play.HitTimes.Last() + play.DamageDelay, () =>
        {
            foreach (var target in effect.targets)
                Apply(target, effect);
        });

        sequence.InsertCallback(play.Duration, () => Play(actor, BattleLaneAnimationNames.idle, true));
        sequence.AppendInterval(play.AdditionalTime);
    }

    /// <summary>Ports the source clear, celebration, coin interval and final departure sequence.</summary>
    /// <param name="targetDied">Whether the local report supplies a post-action death boundary.</param>
    private void CompleteEncounter(bool targetDied)
    {
        var sequence = DOTween.Sequence().SetTarget(this);
        sequence.timeScale = playbackSpeed;
        roomSequence = sequence;

        sequence.OnKill(() =>
        {
            if (ReferenceEquals(roomSequence, sequence))
                roomSequence = null;
        });

        if (campaign)
        {
            if (cursor < actions.Length || Survived())
                sequence.AppendInterval(.2f);

            if (cursor < actions.Length)
                sequence.AppendCallback(() => StartWave(actions[cursor].waveId));
            else
            {
                sequence.AppendInterval(.4f);
                sequence.AppendCallback(() => outcomeReady = true);
                sequence.AppendInterval(1f);
                sequence.AppendCallback(() => finished = true);
            }

            return;
        }

        if (targetDied)
            sequence.AppendInterval(.5f);
        bool wonEncounter = cursor == actions.Length ? Survived() : alliedHealth.Values.Any(value => value > 0);
        if (arena && arena.tower)
        {
            if (wonEncounter)
            {
                effects.PlaySound("ChestOpen or room clear", 1f);
                PlayAllies(BattleLaneAnimationNames.jump, false);
                float duration = 0;
                foreach (var member in alliedActors)
                {
                    if (alliedHealth[member.Key] <= 0)
                        continue;

                    var animation = member.Value.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.jump);
                    if (animation != null)
                        duration = Mathf.Max(duration, animation.Duration);
                }

                sequence.AppendInterval(duration);
            }

            sequence.AppendInterval(1f);
            sequence.AppendCallback(() => finished = true);

            return;
        }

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
        foreach (var member in alliedBars)
            if (member.Value && (alpha <= 0 || alliedHealth[member.Key] > 0))
                member.Value.Fade(alpha, duration);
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

        return playing.kind == FightActionKind.Buff || times.Count == 0 ? 0
            : times[Mathf.Min(originalHit, times.Count - 1)];
    }


    /// <summary>Uses original selectors and Character or Team groups before independent bullet clocks start.</summary>
    private void QueueFrozenProjectiles()
    {
        if (!useSourceEffects)
            throw new System.InvalidOperationException("Frozen projectile playback requires original source assets.");

        var definition = playing.projectile;
        if (playing.selectorIds == null)
            throw new System.InvalidOperationException("Frozen projectile playback requires its original selectors.");

        int direction = playing.casterId > 0 ? 1 : -1;
        Vector3 start = Root(striker).localPosition
            + new Vector3(definition.StartX * direction, definition.StartY, definition.StartZ);
        var ends = playing.selectorIds.Select(id => SourceHitPoint(id, definition.HitPoint)
            + new Vector3(definition.EndX * (id > 0 ? 1 : -1), definition.EndY, definition.EndZ)).ToArray();
        int count = Mathf.Min(definition.FireTimes.Count, playing.effects.Count);
        if (definition.HitPosition == 0)
        {
            foreach (var end in ends)
                effects.QueueProjectiles(definition, start, new[] { end }, direction, count);
        }
        else if (definition.HitPosition == 1)
            effects.QueueProjectiles(definition, start, ends, direction, count);
        else
            throw new System.InvalidOperationException("Unknown original projectile target position.");
    }

    /// <summary>Reuses the legacy recorded single-bullet presentation unchanged.</summary>
    private void AdvanceSourceProjectiles()
    {
        if (choreography.Projectile == 0)
            return;

        if (!sourceProjectilePlayed && actionTime >= choreography.BulletDelay)
        {
            sourceProjectilePlayed = true;
            int direction = playing.casterId > 0 ? 1 : -1;
            var start = Root(striker).localPosition + new Vector3(choreography.BulletStartX * direction,
                choreography.BulletStartY, choreography.BulletStartZ);
            var selected = playing.effects.FirstOrDefault(effect => effect.targets.Count > 0);
            foreach (var target in selected != null ? selected.targets : new List<FightTarget>())
            {
                var end = SourceHitPoint(target.instanceId) + new Vector3(
                    choreography.BulletEndX * (target.instanceId > 0 ? 1 : -1),
                    choreography.BulletEndY, choreography.BulletEndZ);
                effects.FireSourceProjectile(start, end, direction);
            }
        }
    }

    /// <summary>Reads the exact original hit_1 or hit_2 mount used by the frozen skill play.</summary>
    /// <param name="instanceId">Actual recorded target.</param>
    /// <returns>The source mount converted into this room's local coordinates.</returns>
    private Vector3 SourceHitPoint(int instanceId)
    {
        return SourceHitPoint(instanceId, choreography.HitAtFeet ? 0 : 1);
    }

    /// <summary>Reads the original Down, Center or Up mount selected by a frozen bullet.</summary>
    /// <param name="instanceId">Actual recorded target.</param>
    /// <param name="point">Original source hit-point enum.</param>
    /// <returns>The original mount converted into lane coordinates.</returns>
    private Vector3 SourceHitPoint(int instanceId, int point)
    {
        int index = System.Array.IndexOf(textModelIds, modelKeys[instanceId]);
        if (index < 0)
            throw new System.InvalidOperationException("Missing original target hit point.");

        Vector3 mount;
        switch ((HitMount)point)
        {
            case HitMount.Down:
                mount = footPoints[index];
                break;
            case HitMount.Center:
                mount = buffPoints[index];
                break;
            case HitMount.Up:
                mount = upPoints[index];
                break;
            default:
                throw new System.InvalidOperationException("Unknown original projectile hit mount.");
        }

        return transform.InverseTransformPoint(Root(actors[instanceId]).TransformPoint(mount));
    }


    /// <summary>Releases the cursor once the Spine track finishes at the selected speed.</summary>
    /// <param name="entry">Completed Spine track.</param>
    private void OnAttackComplete(Spine.TrackEntry entry)
    {
        entry.Complete -= OnAttackComplete;
        if (!ReferenceEquals(activeAttack, entry))
            return;

        activeAttack = null;
        if (striker && striker.Skeleton.Data.FindAnimation(BattleLaneAnimationNames.idle) != null)
            striker.AnimationState.AddAnimation(0, BattleLaneAnimationNames.idle, true, 0);
    }

    /// <summary>Applies one recorded outcome to its battle instance.</summary>
    /// <param name="change">Recorded target outcome.</param>
    /// <param name="impact">Recorded direct or state effect owning this outcome.</param>
    private void Apply(FightTarget change, FightEffect impact)
    {
        var victim = actors[change.instanceId];
        bool heroTarget = alliedActors.ContainsKey(change.instanceId) || (arena && !arena.tower);
        if (heroTarget && change.flee == true && change.health > 0 && impact.revival == null)
            effects.PlayHeroExit(modelKeys[change.instanceId], true);
        if (!impact.kind.HasValue || impact.kind == FightEffectKind.Damage)
            effects.PlayReaction(change);
        if (change.missed == true && change.blocked != true && !change.evaded)
            return;

        if (change.evaded)
        {
            Play(victim, BattleLaneAnimationNames.evade, false);
            ShowNumber(change.instanceId, BattleNumberKind.Dodge, string.Empty);

            return;
        }
        if (change.instanceId == playing.casterId && change.delta == 0
            && !change.shield.HasValue && change.buffs == null)
            return;

        victim.gameObject.SetActive(true);
        bool allied = alliedActors.ContainsKey(change.instanceId);
        bool wasFrozen = effects.IsFrozen(change.instanceId);
        bool direct = impact.directHit ?? (playing.kind != FightActionKind.Buff
            && !playing.effects.Any(item => item.directHit.HasValue));
        int number = change.delta + (!impact.kind.HasValue || impact.kind == FightEffectKind.Damage
            ? Mathf.Min(0, change.shieldDelta ?? 0) : 0);
        bool died = change.health == 0 && deadInstances.Add(change.instanceId);
        if (heroTarget && died && !playing.effects.Skip(nextDamage + 1)
            .Any(effect => effect.revival?.instanceId == change.instanceId))
            effects.PlayHeroExit(modelKeys[change.instanceId], false);

        if (campaign && died && !allied)
            campaign.RecordKill();

        bool revived = change.health > 0 && deadInstances.Remove(change.instanceId);
        if (revived)
        {
            victim.GetComponent<MeshRenderer>().enabled = true;
            if (impact.revival == null)
                Play(victim, BattleLaneAnimationNames.idle, true);
        }
        if (died && (allied || arena))
            Play(victim, death, false);
        else if (direct && number < 0 && change.blocked != true && victim != striker && change.health > 0)
            Play(victim, BattleLaneAnimationNames.hit, false);
        var bar = bars[change.instanceId];
        if (bar)
        {
            if (change.shield.HasValue)
                bar.ChangeAttributes(change.health, change.shield.Value);
            else
                bar.ChangeHealth(change.health);
            if (change.health == 0)
                bar.Fade(0, .5f);
            else if (revived)
                bar.Fade(1, .1f);
        }
        if (allied)
            alliedHealth[change.instanceId] = change.health;
        if (arena && change.delta != 0)
            arena.ApplyHealth(allied, change.delta);
        if (victim == hero)
            heroHealth = change.health;
        if (change.buffs != null)
        {
            int modelIndex = System.Array.IndexOf(textModelIds, modelKeys[change.instanceId]);
            foreach (var state in change.buffs)
            {
                var point = BuffPoint(modelIndex, state.presentation);
                effects.ChangeBuff(change.instanceId, state, Root(victim), point);
                if (bar)
                    bar.ChangeBuff(state);
                if (state.operation == FightBuffOperation.Add && state.showId > 0
                    && state.presentation != null && indicators)
                {
                    Vector3 world = Root(victim).TransformPoint(buffPoints[modelIndex]);
                    indicators.ShowBuff(state.presentation, laneCamera, surface, world);
                }
            }
        }
        if (died)
            effects.ClearBuffs(change.instanceId);
        bool thawed = wasFrozen && !effects.IsFrozen(change.instanceId) && change.health > 0;
        if (victim == striker && activeAttack != null && (died || revived || thawed))
        {
            activeAttack.Complete -= OnAttackComplete;
            activeAttack = null;
        }
        if (thawed)
        {
            Play(victim, BattleLaneAnimationNames.idle, true);
            victim.timeScale = playbackSpeed;
        }
        if (died && !allied && !arena)
        {
            if (bossInstances.Contains(change.instanceId))
            {
                Play(victim, death, false);
                dyingBoss = victim;
                bossDeathTime = victim.Skeleton.Data.FindAnimation(death).Duration + .2f;
            }
            else
            {
                effects.PlayDebris(Root(victim).localPosition);
                victim.GetComponent<MeshRenderer>().enabled = false;
            }
        }
        if (bossInstances.Contains(change.instanceId))
        {
            bossHealth = (float)change.health / maxima[change.instanceId];
            bossHealthChanged?.Invoke(change.health, maxima[change.instanceId], false);
        }
        if (change.blocked == true)
            ShowNumber(change.instanceId, BattleNumberKind.Block, string.Empty);
        else if (number != 0)
            ShowNumber(change.instanceId, number > 0 ? BattleNumberKind.Heal : BattleNumberKind.Damage,
                number.ToString("+0;-0;0"));
    }

    /// <summary>Selects the original model-authored state mount without substituting another point.</summary>
    /// <param name="modelIndex">Index shared by the authored model mount arrays.</param>
    /// <param name="display">Frozen original attachment description.</param>
    /// <returns>The exact original model-local hit mount.</returns>
    private Vector3 BuffPoint(int modelIndex, FightBuffPresentation display)
    {
        var point = display != null ? (HitMount)display.point : HitMount.Center;
        switch (point)
        {
            case HitMount.Down:
                return footPoints[modelIndex];
            case HitMount.Center:
                return buffPoints[modelIndex];
            case HitMount.Up:
                return upPoints[modelIndex];
            default:
                throw new System.InvalidOperationException("Invalid recorded state attachment point.");
        }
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
            MaximumHealth(participant, isHero), isHero && !arena, elite);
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
        effects.ClearEncounter();
        foreach (int instanceId in actors.Keys.Where(instanceId => !alliedActors.ContainsKey(instanceId)).ToArray())
            effects.ClearBuffs(instanceId);
        foreach (var actor in enemies)
        {
            var root = Root(actor);
            modelRoots.Remove(actor);
            Destroy(root.gameObject);
        }
        foreach (var bar in enemyBars)
            if (bar)
                indicators.ReleaseHealth(bar);
        enemies.Clear();
        enemyBars.Clear();
        deadInstances.RemoveWhere(instanceId => !alliedActors.ContainsKey(instanceId));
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
            var position = enemyStandingPositions[i] + Vector3.right * (arena && arena.tower ? 1.5f : 5f);
            var actor = Spawn(monsterModels[model], position, definition.enemies[i].modelId, facingRight: false);
            actor.timeScale = playbackSpeed;
            enemies.Add(actor);
            var participant = definition.enemies[i];
            modelKeys.Add(participant.instanceId, participant.modelId);
            actors.Add(participant.instanceId, actor);
            maxima.Add(participant.instanceId, MaximumHealth(participant, false));
            Play(actor, cursor == 0 || campaign ? run : BattleLaneAnimationNames.idle, true);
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
        if (!campaign || cursor == 0)
        {
            PlayAllies(run, true);
            FadeHeroHealth(0, .3f);
        }

        BeginEntrance(bossBirthLength);

        striker = null;
    }

    /// <summary>Ports source first-team travel or parallel next-room parallax and derived birth.</summary>
    /// <param name="bossBirthLength">Recovered native length supplied to the source duration wait.</param>
    private void BeginEntrance(float bossBirthLength)
    {
        bool first = cursor == 0;
        movementDuration = arena && arena.tower ? Config.Excel.towerSettingConfig[1].WalkSeconds
            : arena ? Config.Excel.arenaSettingConfig[1].WalkSeconds : first ? 2f : 1.5f;
        enterTime = movementDuration;
        var sequence = DOTween.Sequence().SetTarget(this);
        sequence.timeScale = playbackSpeed;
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
        else if (!campaign)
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
            if (first || campaign)
                foreach (var enemy in enemies)
                    Play(enemy, BattleLaneAnimationNames.idle, true);
        });

        sequence.AppendInterval(arena && arena.tower ? Config.Excel.towerSettingConfig[1].WaitSeconds
            : arena ? Config.Excel.arenaSettingConfig[1].WaitSeconds : first ? 1f : .5f);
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
