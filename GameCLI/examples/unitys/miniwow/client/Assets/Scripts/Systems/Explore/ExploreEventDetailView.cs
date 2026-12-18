using System;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Source event-detail animation names, separate from the three-lane dungeon choreography.</summary>
public static class ExploreEventAnimationNames
{
    /// <summary>Source walking loop.</summary>
    public const string walk = "walk";

    /// <summary>Source hero leap into and out of the hunting smoke.</summary>
    public const string jump = "jump";

    /// <summary>Source hero death feedback.</summary>
    public const string death = "death";

    /// <summary>Source gathering action.</summary>
    public const string collect = "collect";

    /// <summary>Source mining action.</summary>
    public const string mining = "mining";

    /// <summary>Source fishing cast.</summary>
    public const string fishingStart = "fishing_1";

    /// <summary>Source fishing wait loop.</summary>
    public const string fishingLoop = "fishing_2";

    /// <summary>Source fishing catch.</summary>
    public const string fishingEnd = "fishing_3";

    /// <summary>Source stationary model loop.</summary>
    public const string idle = "idle";

    /// <summary>Source monster waiting loop.</summary>
    public const string battleIdle = "battle_idle";

    /// <summary>Source gathering-object hit loop.</summary>
    public const string hit = "hit";

    /// <summary>Source smoke animation.</summary>
    public const string smoke = "animation";
}

/// <summary>Original event-detail choreography phases, independent from durable business phases.</summary>
public enum ExploreDetailMotion
{
    /// <summary>No source hero is currently visible.</summary>
    None,
    /// <summary>Source movement loop.</summary>
    Walk,
    /// <summary>Original leap towards a hunting event.</summary>
    JumpIn,
    /// <summary>Original covered fight while both participants are hidden.</summary>
    Smoke,
    /// <summary>Original victorious leap back to the walking position.</summary>
    JumpOut,
    /// <summary>Original defeated hero feedback.</summary>
    Dead,
    /// <summary>Original herb collection action.</summary>
    Collect,
    /// <summary>Original mining action.</summary>
    Mining,
    /// <summary>Original fishing cast.</summary>
    FishingCast,
    /// <summary>Original fishing wait.</summary>
    FishingWait,
    /// <summary>Original fishing catch.</summary>
    FishingCatch
}

/// <summary>Projects the original ExploreEventDetailCom from detached committed inputs and frozen hunting results.</summary>
public sealed class ExploreEventDetailView : MonoBehaviour
{
    /// <summary>Original event scene camera; never replaces the Home camera.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Native source SceneBG projection.</summary>
    [SerializeField]
    private RawImage sceneSurface;

    /// <summary>Original hero and event presentation mount in source-scaled canvas coordinates.</summary>
    [SerializeField]
    private RectTransform modelRoot;

    /// <summary>Original empty/returned hero feedback group.</summary>
    [SerializeField]
    private GameObject resting;

    /// <summary>Original hero health bar.</summary>
    [SerializeField]
    private Slider heroHealth;

    /// <summary>Original monster health bar.</summary>
    [SerializeField]
    private Slider monsterHealth;

    /// <summary>Original selected hero-level badge label.</summary>
    [SerializeField]
    private Text heroLevel;

    /// <summary>Actual source action-power label.</summary>
    [SerializeField]
    private Text powerText;

    /// <summary>Original region identities paired with their native scene prefabs.</summary>
    [SerializeField]
    private int[] areaIds;

    /// <summary>Native original AreaDetailScene assets, without approximate replacements.</summary>
    [SerializeField]
    private GameObject[] scenes;

    /// <summary>Actual owned hero configuration identities paired with their source skeletons.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Original hero FightModel skeletons.</summary>
    [SerializeField]
    private SkeletonDataAsset[] heroModels;

    /// <summary>Original hunting-monster identities paired with their source skeletons.</summary>
    [SerializeField]
    private int[] monsterIds;

    /// <summary>Original hunting monster skeletons.</summary>
    [SerializeField]
    private SkeletonDataAsset[] monsterModels;

    /// <summary>Original caiji_cao gathering skeleton.</summary>
    [SerializeField]
    private SkeletonDataAsset herbs;

    /// <summary>Original caiji_kuang gathering skeleton.</summary>
    [SerializeField]
    private SkeletonDataAsset ore;

    /// <summary>Original hunting smoke skeleton.</summary>
    [SerializeField]
    private SkeletonDataAsset smoke;

    /// <summary>Original ef_guai_dead feedback prefab rendered by the private scene camera.</summary>
    [SerializeField]
    private GameObject monsterDeath;

    /// <summary>Original water event prefab.</summary>
    [SerializeField]
    private GameObject water;

    /// <summary>Native Spine UI material using the installed Spine rendering path.</summary>
    [SerializeField]
    private Material skeletonMaterial;

    /// <summary>Detached actual selected explorer, never written by presentation.</summary>
    private ExploreMapHeroSnapshot current;

    /// <summary>Current original area scene identity.</summary>
    private int displayedArea;

    /// <summary>Owned live original scene instance.</summary>
    private GameObject scene;

    /// <summary>Original three parallax scene roots.</summary>
    private Transform[] layers;

    /// <summary>Original local positions retained while applying source parallax.</summary>
    private Vector3[] layerOrigins;

    /// <summary>Owned private scene camera target.</summary>
    private RenderTexture target;

    /// <summary>Selected actual hero's source renderer.</summary>
    private SkeletonGraphic hero;

    /// <summary>Approved custom cycle owned only by the current explorer view.</summary>
    private Spine.Animation miningCycle;

    /// <summary>Current original gathering or monster renderer.</summary>
    private SkeletonGraphic eventModel;

    /// <summary>Original battle smoke renderer.</summary>
    private SkeletonGraphic battleSmoke;

    /// <summary>Event identity currently represented by the model.</summary>
    private int displayedEvent;

    /// <summary>Original feedback object retired when its source event finishes.</summary>
    private GameObject deathFeedback;

    /// <summary>Original water event object retired with the current selection.</summary>
    private GameObject waterModel;

    /// <summary>Result identity for which source death feedback has already played.</summary>
    private string displayedResult;

    /// <summary>Current source choreography phase used to restart the two distinct jump actions.</summary>
    private ExploreDetailMotion motion;

    /// <summary>Source accumulated walk offset while this selected explorer remains displayed.</summary>
    private float scrollPixels;

    /// <summary>Original completed gathering model retained for its death animation and exit movement.</summary>
    private SkeletonGraphic retiredModel;

    /// <summary>Original completed fishing water retained until the following walk moves it out of view.</summary>
    private GameObject retiredWater;

    /// <summary>Original completed monster-death feedback kept until the following walk moves it offscreen.</summary>
    private GameObject retiredFeedback;

    /// <summary>Source walk offset at which the completed hunting feedback began leaving.</summary>
    private float retiredFeedbackAtScroll;

    /// <summary>Source walk offset at which the completed model began leaving the detail viewport.</summary>
    private float retiredAtScroll;

    /// <summary>Projects the current selected explorer without resolving or submitting any business outcome.</summary>
    /// <param name="snapshot">Actual selected map explorer, or null for the source returned state.</param>
    /// <param name="areaId">Actually displayed original region.</param>
    /// <param name="level">Current level of the selected owner, or zero when the detail is empty.</param>
    public void Show(ExploreMapHeroSnapshot snapshot, int areaId, int level)
    {
        if (displayedArea != areaId)
            LoadScene(areaId);

        if (snapshot != null && snapshot.phase == ExploreDispatchPhase.LeavingMap)
            snapshot = null;

        bool sameHero = current != null && snapshot != null && current.heroId == snapshot.heroId
            && current.dispatchId == snapshot.dispatchId;
        bool newEvent = sameHero && snapshot.phase == ExploreDispatchPhase.Moving
            && (current.phase != ExploreDispatchPhase.Moving || current.startedTicks != snapshot.startedTicks);
        bool leftMove = sameHero && current.phase == ExploreDispatchPhase.Moving
            && (snapshot.phase != current.phase || snapshot.startedTicks != current.startedTicks);
        if (leftMove)
            scrollPixels += (float)(current.endTicks - current.startedTicks) / TimeSpan.TicksPerSecond * 120;

        if (newEvent && current.phase == ExploreDispatchPhase.Executing && current.hunting == null
            && (eventModel || waterModel))
            RetireGatheringModel();
        if (newEvent && deathFeedback)
        {
            if (retiredFeedback)
                Destroy(retiredFeedback);

            retiredFeedback = deathFeedback;
            deathFeedback = null;
            retiredFeedbackAtScroll = scrollPixels;
        }

        if (!sameHero)
        {
            ClearHero();
            if (snapshot != null)
                hero = Spawn(heroModels[Array.IndexOf(heroIds, snapshot.heroId)], false);
        }
        current = snapshot;
        resting.SetActive(current == null);
        heroHealth.gameObject.SetActive(current != null);
        powerText.gameObject.SetActive(current != null);
        heroLevel.transform.parent.gameObject.SetActive(current != null);
        monsterHealth.gameObject.SetActive(false);
        if (current == null)
            return;

        if (displayedEvent != current.eventId || newEvent
            || current.hunting != null && displayedResult != null && displayedResult != current.hunting.receiptId)
            LoadEvent();

        powerText.text = string.Format(CommonText.Get(Config.Excel.TEXT_EXPLORE_POWER),
            current.stamina, current.staminaCapacity);
        heroLevel.text = level.ToString();
        SampleEvent();
    }

    /// <summary>Reports the actual native source scene initialization, independent from selection intent.</summary>
    /// <param name="areaId">Original region whose resources are expected.</param>
    /// <returns>Whether the source prefab and its private camera target actually exist for this region.</returns>
    public bool IsAreaReady(int areaId)
    {
        return displayedArea == areaId && scene && target;
    }

    /// <summary>Releases all objects and camera resources owned by this actual map instance.</summary>
    private void OnDestroy()
    {
        ClearHero();
        if (scene)
            Destroy(scene);

        if (sceneCamera)
        {
            sceneCamera.targetTexture = null;
            Destroy(sceneCamera.gameObject);
        }
        if (sceneSurface)
            sceneSurface.texture = null;
        if (target)
        {
            target.Release();
            Destroy(target);
        }
    }

    /// <summary>Samples source choreography between entity refreshes using only the durable phase clock.</summary>
    private void Update()
    {
        if (scene)
            ResizeTarget();

        if (current != null)
            SampleEvent();
    }

    /// <summary>Instantiates the configured original scene and its source three-layer parallax.</summary>
    /// <param name="areaId">Actually displayed original region.</param>
    private void LoadScene(int areaId)
    {
        ClearHero();
        if (scene)
            Destroy(scene);

        displayedArea = areaId;
        scene = Instantiate(scenes[Array.IndexOf(areaIds, areaId)]);
        scene.transform.position = new Vector3(12000, 12000, 0);
        layers = scene.transform.Cast<Transform>().ToArray();
        layerOrigins = layers.Select(item => item.localPosition).ToArray();
        sceneCamera.transform.SetParent(null, false);
        ResizeTarget();
    }

    /// <summary>Projects the full source overflow using the actual content rectangle and one uniform pixel scale.</summary>
    private void ResizeTarget()
    {
        const int width = 720;
        const float pixelsPerWorldUnit = 60;
        const float panelX = 24;
        const float panelY = 73;
        const float wrapperY = -130;
        var bounds = sceneSurface.rectTransform.rect;
        int height = Mathf.RoundToInt(bounds.height / (bounds.width / width));
        sceneCamera.transform.position = scene.transform.position
            + new Vector3((width * .5f - panelX) / pixelsPerWorldUnit,
                (panelY - wrapperY - height * .5f) / pixelsPerWorldUnit, -20);
        sceneCamera.orthographicSize = height / (2 * pixelsPerWorldUnit);
        if (target && target.width == width && target.height == height)
            return;

        if (target)
        {
            target.Release();
            Destroy(target);
        }
        target = new RenderTexture(width, height, 24);
        target.Create();
        sceneCamera.targetTexture = target;
        sceneSurface.texture = target;
    }

    /// <summary>Creates only the source models for the frozen next event.</summary>
    private void LoadEvent()
    {
        if (eventModel)
            Destroy(eventModel.gameObject);
        if (battleSmoke)
            Destroy(battleSmoke.gameObject);
        if (deathFeedback)
            Destroy(deathFeedback);
        if (waterModel)
            Destroy(waterModel);

        eventModel = null;
        battleSmoke = null;
        deathFeedback = null;
        waterModel = null;
        displayedEvent = current.eventId;
        displayedResult = null;
        if (displayedEvent == 0)
            return;

        var definition = Config.Excel.exploreDispatchEventConfig[displayedEvent];
        var state = (ExploreEventKind)definition.EventType;
        if (current.hunting != null)
        {
            eventModel = Spawn(monsterModels[Array.IndexOf(monsterIds, current.hunting.monsterId)], true);
            battleSmoke = Spawn(smoke, false);
            battleSmoke.rectTransform.localScale = new Vector3(.9f, .9f, 1);
        }
        else if (state == ExploreEventKind.HerbPicking)
            eventModel = Spawn(herbs, false);
        else if (state == ExploreEventKind.Mining)
            eventModel = Spawn(ore, false);
        else if (state == ExploreEventKind.Fishing)
        {
            waterModel = Instantiate(water, scene.transform);
            waterModel.transform.localScale *= 75f / 60f;
        }
    }

    /// <summary>Samples the original move/gather/fishing/smoke sequence; no action writes persistent HP or rewards.</summary>
    private void SampleEvent()
    {
        if (!hero)
            return;

        long now = DateTime.UtcNow.Ticks;
        float elapsed = Mathf.Max(0, (float)((now - current.startedTicks) / (float)TimeSpan.TicksPerSecond));
        float remaining = Mathf.Max(0, (float)((current.endTicks - now) / (float)TimeSpan.TicksPerSecond));
        bool moving = current.phase == ExploreDispatchPhase.Moving
            || current.phase == ExploreDispatchPhase.LeavingMap;
        bool hunting = current.hunting != null;
        var nextMotion = ExploreDetailMotion.Walk;
        float approach = 252 + (moving ? remaining * 120 : 0);
        float heroX = 0;
        bool hidden = false;
        long health = current.health;
        if (!moving && hunting)
        {
            nextMotion = ExploreDetailMotion.JumpIn;
            heroX = elapsed < .46f ? Mathf.Clamp01((elapsed - .06f) / .4f) * 252 : 252;
            hidden = elapsed >= .46f && elapsed < 2.393f;
            if (hidden)
                nextMotion = ExploreDetailMotion.Smoke;
            if (elapsed >= 2.393f)
            {
                health = current.hunting.healthAfter;
                if (current.hunting.report.won)
                {
                    heroX = 252 * (1 - Mathf.Clamp01((elapsed - 2.453f) / .4f));
                    nextMotion = ExploreDetailMotion.JumpOut;
                    if (elapsed >= 2.853f)
                        nextMotion = ExploreDetailMotion.Walk;
                    ShowMonsterDeath();
                }
                else
                    nextMotion = ExploreDetailMotion.Dead;
            }
        }
        else if (!moving && displayedEvent != 0)
        {
            var type = (ExploreEventKind)Config.Excel.exploreDispatchEventConfig[displayedEvent].EventType;
            if (type == ExploreEventKind.HerbPicking)
                nextMotion = ExploreDetailMotion.Collect;
            else if (type == ExploreEventKind.Mining)
                nextMotion = ExploreDetailMotion.Mining;
            else if (type == ExploreEventKind.Fishing)
                nextMotion = elapsed < .867f ? ExploreDetailMotion.FishingCast
                    : remaining <= 1.2f ? ExploreDetailMotion.FishingCatch : ExploreDetailMotion.FishingWait;
        }

        hero.gameObject.SetActive(!hidden);
        SetHeroMotion(nextMotion);
        hero.rectTransform.anchoredPosition = new Vector2(197 + heroX, -200) * 1.5f;
        if (eventModel)
        {
            bool won = hunting && current.hunting.report.won && !moving && elapsed >= 2.393f;
            eventModel.gameObject.SetActive(!hidden && !won);
            float offset = hunting ? 173 : -47;
            eventModel.rectTransform.anchoredPosition = new Vector2(approach + offset + 65, -200) * 1.5f;
            SetAnimation(eventModel, hunting ? ExploreEventAnimationNames.battleIdle
                : moving ? ExploreEventAnimationNames.idle : ExploreEventAnimationNames.hit, true);
        }
        if (battleSmoke)
        {
            battleSmoke.gameObject.SetActive(hidden);
            battleSmoke.rectTransform.anchoredPosition = new Vector2(493, -190) * 1.5f;
            SetAnimation(battleSmoke, ExploreEventAnimationNames.smoke, true);
        }
        if (waterModel)
            waterModel.transform.localPosition = new Vector3((approach + 65) / 60f, -70f / 60f, 0);

        heroHealth.maxValue = current.maxHealth;
        heroHealth.value = health;
        monsterHealth.gameObject.SetActive(hunting && !moving
            && !(current.hunting.report.won && elapsed >= 2.393f));
        if (hunting)
        {
            var enemy = current.hunting.report.formation[0].encounters[0].enemies[0];
            monsterHealth.maxValue = enemy.health;
            var final = current.hunting.report.formation[0].encounters.SelectMany(room => room.rounds)
                .SelectMany(round => round.actions).SelectMany(action => action.effects)
                .SelectMany(effect => effect.targets).LastOrDefault(value => value.instanceId == enemy.instanceId);
            monsterHealth.value = elapsed >= 2.393f && final != null ? final.health : enemy.health;
        }
        float distance = scrollPixels + (moving ? elapsed * 120 : 0);
        for (int index = 0; index < layers.Length; index++)
            layers[index].localPosition = layerOrigins[index] - Vector3.right * distance / 60f
                * (index == 0 ? .2f : index == 1 ? .6f : 1f);

        if (retiredModel)
        {
            float x = 270 - (distance - retiredAtScroll);
            retiredModel.rectTransform.anchoredPosition = new Vector2(x, -200) * 1.5f;
            if (x < -90)
            {
                Destroy(retiredModel.gameObject);
                retiredModel = null;
            }
        }
        if (retiredWater)
        {
            float x = 317 - (distance - retiredAtScroll);
            retiredWater.transform.localPosition = new Vector3(x / 60f, -70f / 60f, 0);
            if (x < -90)
            {
                Destroy(retiredWater);
                retiredWater = null;
            }
        }
        if (retiredFeedback)
        {
            float x = 493 - (distance - retiredFeedbackAtScroll);
            retiredFeedback.transform.localPosition = new Vector3(x / 60f, -90f / 60f, 0);
            if (x < -90)
            {
                Destroy(retiredFeedback);
                retiredFeedback = null;
            }
        }
    }

    /// <summary>Restarts distinct original source actions even when both hunting leaps use the same animation.</summary>
    /// <param name="next">Actual source choreography phase.</param>
    private void SetHeroMotion(ExploreDetailMotion next)
    {
        if (motion == next)
            return;

        motion = next;
        string animation = ExploreEventAnimationNames.walk;
        bool loop = true;
        switch (next)
        {
            case ExploreDetailMotion.JumpIn:
            case ExploreDetailMotion.JumpOut:
                animation = ExploreEventAnimationNames.jump;
                loop = false;
                break;
            case ExploreDetailMotion.Dead:
                animation = ExploreEventAnimationNames.death;
                loop = false;
                break;
            case ExploreDetailMotion.Collect:
                animation = ExploreEventAnimationNames.collect;
                break;
            case ExploreDetailMotion.Mining:
                animation = ExploreEventAnimationNames.mining;
                if (current.heroId == 158 && hero.Skeleton.Data.FindAnimation(animation) == null)
                {
                    if (miningCycle == null)
                        miningCycle = ExploreMiningAnimation.Create(hero.Skeleton.Data);
                    hero.AnimationState.SetAnimation(0, miningCycle, true);

                    return;
                }
                break;
            case ExploreDetailMotion.FishingCast:
                animation = ExploreEventAnimationNames.fishingStart;
                loop = false;
                break;
            case ExploreDetailMotion.FishingWait:
                animation = ExploreEventAnimationNames.fishingLoop;
                break;
            case ExploreDetailMotion.FishingCatch:
                animation = ExploreEventAnimationNames.fishingEnd;
                loop = false;
                break;
        }
        hero.AnimationState.SetAnimation(0, animation, loop);
    }

    /// <summary>Retains the completed source gathering model for its death animation and scrolling exit.</summary>
    private void RetireGatheringModel()
    {
        if (retiredModel)
            Destroy(retiredModel.gameObject);
        if (retiredWater)
            Destroy(retiredWater);

        retiredModel = eventModel;
        retiredWater = waterModel;
        eventModel = null;
        waterModel = null;
        retiredAtScroll = scrollPixels;
        if (retiredModel)
            SetAnimation(retiredModel, ExploreEventAnimationNames.death, false);
    }

    /// <summary>Plays the source monster-death feedback once for this frozen outcome.</summary>
    private void ShowMonsterDeath()
    {
        if (displayedResult == current.hunting.receiptId)
            return;

        displayedResult = current.hunting.receiptId;
        deathFeedback = Instantiate(monsterDeath, scene.transform);
        deathFeedback.transform.localPosition = new Vector3(493f / 60f, -90f / 60f, 0);
        foreach (var part in deathFeedback.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = 28;
    }

    /// <summary>Creates one source skeleton using the installed native Spine UI renderer.</summary>
    /// <param name="asset">Original native skeleton.</param>
    /// <param name="flipped">Whether the original monster faces the hero.</param>
    /// <returns>Owned renderer retired with its actual selection.</returns>
    private SkeletonGraphic Spawn(SkeletonDataAsset asset, bool flipped)
    {
        var graphic = SkeletonGraphic.NewSkeletonGraphicGameObject(asset, modelRoot, skeletonMaterial);
        graphic.raycastTarget = false;
        graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = new Vector2(0, 1);
        graphic.rectTransform.pivot = new Vector2(.5f, .5f);
        graphic.rectTransform.localScale = new Vector3(flipped ? -1.125f : 1.125f, 1.125f, 1);
        graphic.Initialize(true);

        return graphic;
    }

    /// <summary>Changes an actual source animation only when its state changes.</summary>
    /// <param name="graphic">Owned source renderer.</param>
    /// <param name="name">Declared source animation name.</param>
    /// <param name="loop">Source loop behavior.</param>
    private static void SetAnimation(SkeletonGraphic graphic, string name, bool loop)
    {
        var track = graphic.AnimationState.GetCurrent(0);
        if (track == null || track.Animation.Name != name)
            graphic.AnimationState.SetAnimation(0, name, loop);
    }

    /// <summary>Clears this selection's owned renderers without touching any durable exploration record.</summary>
    private void ClearHero()
    {
        if (hero)
            Destroy(hero.gameObject);
        if (eventModel)
            Destroy(eventModel.gameObject);
        if (battleSmoke)
            Destroy(battleSmoke.gameObject);
        if (deathFeedback)
            Destroy(deathFeedback);
        if (waterModel)
            Destroy(waterModel);
        if (retiredModel)
            Destroy(retiredModel.gameObject);
        if (retiredWater)
            Destroy(retiredWater);
        if (retiredFeedback)
            Destroy(retiredFeedback);

        current = null;
        miningCycle = null;
        hero = null;
        eventModel = null;
        battleSmoke = null;
        deathFeedback = null;
        waterModel = null;
        displayedEvent = 0;
        displayedResult = null;
        scrollPixels = 0;
        motion = ExploreDetailMotion.None;
        retiredModel = null;
        retiredWater = null;
        retiredFeedback = null;
    }
}
