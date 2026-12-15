using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Displays original hospital speech, income and independent health recovery feedback.</summary>
[DefaultExecutionOrder(110)]
public sealed class HomeHospitalWorldView : MonoBehaviour
{
    /// <summary>Shared overlay geometry after sale and inn feedback have been projected.</summary>
    private HomeEquipmentPurchaseView purchaseFeedback;

    /// <summary>Existing world camera used by the original hero mounts.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Existing Home input canvas, with its established responsive scale.</summary>
    [SerializeField]
    private Canvas canvas;

    /// <summary>Original ChatCom with its serialized caption reference.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption speechTemplate;

    /// <summary>Original MoneyFloatCom health controller page, distinct from stamina.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption recoveryTemplate;

    /// <summary>Complete native original MoneyFloatCom.in2 tracks.</summary>
    [SerializeField]
    private AnimationClip recoveryAnimation;

    /// <summary>Original gold controller page.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption moneyTemplate;

    /// <summary>Complete native original MoneyFloatCom.in tracks.</summary>
    [SerializeField]
    private AnimationClip moneyAnimation;

    /// <summary>Original hospital Bubble mount for actual service income.</summary>
    [SerializeField]
    private Transform hospitalTitlePoint;

    /// <summary>Existing player model mount for actual collected income.</summary>
    [SerializeField]
    private Transform playerPoint;

    /// <summary>Supported real hero identities in the same order as their model mounts.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Existing hero model mounts, never duplicated patient actors.</summary>
    [SerializeField]
    private Transform[] heroPoints;

    /// <summary>Original waiting captions owned by their exact visit identities.</summary>
    private readonly Dictionary<int, VisitVisual> visuals = new Dictionary<int, VisitVisual>();

    /// <summary>Detached feedback retained independently of new actions and visits.</summary>
    private readonly List<FloatVisual> floats = new List<FloatVisual>();

    /// <summary>One hospital visit's transient original waiting speech.</summary>
    private sealed class VisitVisual
    {
        /// <summary>Exact persistent visit controlling this caption.</summary>
        public string visitId
        { get; set; }

        /// <summary>Previously presented phase, avoiding payment replay after restoration.</summary>
        public HospitalVisitPhase phase
        { get; set; }

        /// <summary>Original world mount before resolving nearby hero silhouettes.</summary>
        public Vector3 speechMount { get; set; }

        /// <summary>Native caption instance with an explicitly bound Text.</summary>
        public HomeEquipmentPurchaseCaption speech
        { get; set; }

        /// <summary>Whether the visit still needs speech when its mount becomes clear.</summary>
        public bool waiting
        { get; set; }
    }

    /// <summary>One native original floating amount without service authority.</summary>
    private sealed class FloatVisual
    {
        /// <summary>Native original caption instance.</summary>
        public HomeEquipmentPurchaseCaption caption
        { get; set; }

        /// <summary>Complete original in or in2 transition.</summary>
        public AnimationClip animation
        { get; set; }

        /// <summary>Existing hero, player or building world mount.</summary>
        public Transform mount
        { get; set; }

        /// <summary>Original vertical mount offset.</summary>
        public float offset
        { get; set; }

        /// <summary>Elapsed feedback time, independent of the treatment deadline.</summary>
        public float elapsed
        { get; set; }
    }

    /// <summary>Shares the scene's existing projection with sales and inn visits.</summary>
    /// <param name="view">Scene-owned purchase presentation.</param>
    public void BindPurchaseFeedback(HomeEquipmentPurchaseView view)
    {
        purchaseFeedback = view;
    }

    /// <summary>Projects the current visit and original waiting statement without touching business state.</summary>
    /// <param name="visit">Detached authoritative visit.</param>
    /// <param name="position">Existing hero's actual feet position.</param>
    public void Present(HospitalVisitSave visit, Vector3 position)
    {
        if (!visuals.TryGetValue(visit.heroId, out var visual) || visual.visitId != visit.visitId)
        {
            Remove(visit.heroId);
            visual = new VisitVisual
            {
                visitId = visit.visitId,
                phase = visit.phase,
                speech = Instantiate(speechTemplate, transform, false)
            };

            visuals.Add(visit.heroId, visual);
        }

        visual.waiting = visit.phase == HospitalVisitPhase.Waiting && visit.waitReason != HospitalWaitReason.None;
        if (visual.waiting)
        {
            visual.speech.SetCaption(CommonText.Get(WaitText(visit.waitReason)));
            visual.speechMount = position + Vector3.up * 2.4f;
        }

        if (visual.phase == HospitalVisitPhase.GoingToHealing
            && (visit.phase == HospitalVisitPhase.Healing || visit.phase == HospitalVisitPhase.Leaving)
            && visit.paidGold > 0)
            StartFloat(moneyTemplate, moneyAnimation, hospitalTitlePoint, .5f, "+" + visit.paidGold);

        visual.phase = visit.phase;
    }

    /// <summary>Advances detached original feedback even after the patient selects its next action.</summary>
    /// <param name="elapsed">Current world simulation interval.</param>
    public void Tick(float elapsed)
    {
        for (int index = floats.Count - 1; index >= 0; index--)
        {
            var visual = floats[index];
            visual.elapsed += elapsed;
            if (visual.elapsed >= visual.animation.length)
            {
                Destroy(visual.caption.gameObject);
                floats.RemoveAt(index);

                continue;
            }

            Place((RectTransform)visual.caption.transform, visual.mount.position + Vector3.up * visual.offset);
            visual.animation.SampleAnimation(visual.caption.gameObject, visual.elapsed);
        }
    }

    /// <summary>Starts original health feedback without delaying the next exploration or service action.</summary>
    /// <param name="visit">Actual completed treatment with its frozen current or legacy feedback unit.</param>
    public void BeginRecovery(HospitalVisitSave visit)
    {
        int index = System.Array.IndexOf(heroIds, visit.heroId);
        StartFloat(recoveryTemplate, recoveryAnimation, heroPoints[index], 2.5f,
            "+" + visit.recoveredHealth
                + (visit.recoveredHealthUnit == HospitalRecoveryUnit.LegacyPercent ? "%" : string.Empty));
    }

    /// <summary>Displays original player feedback only after a real hospital-income collection.</summary>
    /// <param name="amount">Actual credited player gold.</param>
    public void ShowCollection(long amount)
    {
        StartFloat(moneyTemplate, moneyAnimation, playerPoint, 2.5f, "+" + amount);
    }

    /// <summary>Releases only the retired visit caption, preserving already-started independent floats.</summary>
    /// <param name="heroId">Actual patient identity.</param>
    public void Remove(int heroId)
    {
        if (!visuals.TryGetValue(heroId, out var visual))
            return;

        visual.speech.gameObject.SetActive(false);
        Destroy(visual.speech.gameObject);
        visuals.Remove(heroId);
    }

    /// <summary>Releases captions absent from the current authoritative patient snapshot.</summary>
    /// <param name="currentHeroes">Current live visit identities.</param>
    public void Retain(int[] currentHeroes)
    {
        foreach (int heroId in visuals.Keys.ToArray())
            if (!currentHeroes.Contains(heroId))
                Remove(heroId);
    }

    /// <summary>Releases every world feedback instance before the scene destroys its model mounts.</summary>
    public void Clear()
    {
        foreach (int heroId in visuals.Keys.ToArray())
            Remove(heroId);

        foreach (var visual in floats)
            Destroy(visual.caption.gameObject);

        floats.Clear();
    }

    /// <summary>Restores waiting speech as soon as higher priority feedback clears the original mount.</summary>
    private void LateUpdate()
    {
        foreach (var visit in visuals.Values)
        {
            if (visit.waiting)
                Place((RectTransform)visit.speech.transform, visit.speechMount);

            bool visible = visit.waiting && (!purchaseFeedback || purchaseFeedback.TryReserveSpeech(visit.speech));
            if (visit.speech.gameObject.activeSelf != visible)
                visit.speech.gameObject.SetActive(visible);
        }
    }

    /// <summary>Releases scene-local feedback when the original world canvas is disabled.</summary>
    private void OnDisable()
    {
        Clear();
    }

    /// <summary>Starts one original native floating amount using its existing caption binding.</summary>
    /// <param name="template">Original controller-page template.</param>
    /// <param name="animation">Complete original transition.</param>
    /// <param name="mount">Existing world mount.</param>
    /// <param name="offset">Original vertical offset.</param>
    /// <param name="amount">Truthful formatted committed amount.</param>
    private void StartFloat(HomeEquipmentPurchaseCaption template, AnimationClip animation,
        Transform mount, float offset, string amount)
    {
        var caption = Instantiate(template, transform, false);
        caption.SetCaption(amount);
        caption.gameObject.SetActive(true);

        var visual = new FloatVisual
        {
            caption = caption,
            animation = animation,
            mount = mount,
            offset = offset
        };

        floats.Add(visual);
        Place((RectTransform)caption.transform, mount.position + Vector3.up * offset);
        animation.SampleAnimation(caption.gameObject, 0);
    }

    /// <summary>Projects an original world mount into the existing canvas without discovering UI paths.</summary>
    /// <param name="target">Scene-owned original caption.</param>
    /// <param name="point">Actual world mount.</param>
    private void Place(RectTransform target, Vector3 point)
    {
        Vector3 screen = sceneCamera.WorldToScreenPoint(point);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
        target.anchoredPosition = local;
    }

    /// <summary>Maps actual wait reasons to the original hospital statements in CommonText.</summary>
    /// <param name="reason">Entity-owned reason for the current wait.</param>
    /// <returns>Formally exported stable language identity.</returns>
    private static int WaitText(HospitalWaitReason reason)
    {
        switch (reason)
        {
            case HospitalWaitReason.Locked:
                return Config.Excel.TEXT_HOSPITAL_WAIT_LOCKED;
            case HospitalWaitReason.Full:
                return Config.Excel.TEXT_HOSPITAL_WAIT_FULL;
            case HospitalWaitReason.NoMedicine:
                return Config.Excel.TEXT_HOSPITAL_WAIT_MEDICINE;
            case HospitalWaitReason.NoGold:
                return Config.Excel.TEXT_HOSPITAL_WAIT_GOLD;
            default:
                return Config.Excel.TEXT_HOSPITAL_WAIT_BUSY;
        }
    }
}
