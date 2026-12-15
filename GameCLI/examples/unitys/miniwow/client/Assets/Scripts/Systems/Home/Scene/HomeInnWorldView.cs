using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Displays original hero speech and stamina feedback from committed inn visits.</summary>
[DefaultExecutionOrder(100)]
public sealed class HomeInnWorldView : MonoBehaviour
{
    /// <summary>Current scene's sale feedback, projected before the inn resolves speech visibility.</summary>
    private HomeEquipmentPurchaseView purchaseFeedback;

    /// <summary>Existing Home camera used by original world mounts.</summary>
    [SerializeField]
    private Camera sceneCamera;

    /// <summary>Existing serialized Home canvas used for projection.</summary>
    [SerializeField]
    private Canvas canvas;

    /// <summary>Original ChatCom artwork and text with its serialized label.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption speechTemplate;

    /// <summary>Original MoneyFloatCom stamina controller page.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption recoveryTemplate;

    /// <summary>Native animation containing all original MoneyFloatCom.in2 tracks.</summary>
    [SerializeField]
    private AnimationClip recoveryAnimation;

    /// <summary>Original gold-controller MoneyFloatCom template.</summary>
    [SerializeField]
    private HomeEquipmentPurchaseCaption moneyTemplate;

    /// <summary>Native original MoneyFloatCom.in animation.</summary>
    [SerializeField]
    private AnimationClip moneyAnimation;

    /// <summary>Original inn building tips mount.</summary>
    [SerializeField]
    private Transform innTitlePoint;

    /// <summary>Actual player model mount supplied by the existing Home scene.</summary>
    [SerializeField]
    private Transform playerPoint;

    /// <summary>Stable actual hero identities bound by native scene authoring.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Existing hero model mounts in matching identity order.</summary>
    [SerializeField]
    private Transform[] heroPoints;

    /// <summary>Independent original feedback, retained across new actions and new visits.</summary>
    private readonly List<FloatVisual> floats = new List<FloatVisual>();

    /// <summary>Actual presentation handles owned by each real hero identity.</summary>
    private readonly Dictionary<int, VisitVisual> visuals = new Dictionary<int, VisitVisual>();

    /// <summary>One scene-local visual with no economic or service authority.</summary>
    private sealed class VisitVisual
    {
        /// <summary>Persistent visit that owns this presentation.</summary>
        public string visitId;

        /// <summary>Last projected phase; existing paid records do not replay the original payment.</summary>
        public InnVisitPhase phase;

        /// <summary>Original world mount before resolving nearby hero silhouettes.</summary>
        public Vector3 speechMount { get; set; }

        /// <summary>Original waiting speech.</summary>
        public HomeEquipmentPurchaseCaption speech;

        /// <summary>Whether the current waiting reason has a line independent of temporary occlusion.</summary>
        public bool waiting;
    }

    /// <summary>One original detached MoneyFloatCom with no authority over the next hero action.</summary>
    private sealed class FloatVisual
    {
        /// <summary>Original native caption instance.</summary>
        public HomeEquipmentPurchaseCaption caption;

        /// <summary>Complete original in or in2 transition.</summary>
        public AnimationClip animation;

        /// <summary>Existing actual hero, player or building tips mount.</summary>
        public Transform mount;

        /// <summary>Original vertical mount offset.</summary>
        public float offset;

        /// <summary>Elapsed presentation time, independent of service deadlines.</summary>
        public float elapsed;
    }

    /// <summary>Shares the existing projection of completed purchases across nearby heroes.</summary>
    /// <param name="view">Scene-owned purchase presentation.</param>
    public void BindPurchaseFeedback(HomeEquipmentPurchaseView view)
    {
        purchaseFeedback = view;
    }

    /// <summary>Projects a detached visit without changing its state, wallet or inventory.</summary>
    /// <param name="visit">Authoritative current visit.</param>
    /// <param name="position">Actual existing hero feet position.</param>
    /// <param name="elapsed">World simulation interval.</param>
    public void Present(InnVisitSave visit, Vector3 position, float elapsed)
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

        int textId = WaitText(visit.waitReason);
        visual.waiting = visit.phase == InnVisitPhase.Waiting && textId != 0;
        if (visual.waiting)
        {
            visual.speech.SetCaption(CommonText.Get(textId));
            visual.speechMount = position + Vector3.up * 2.4f;
        }

        if (visual.phase == InnVisitPhase.GoingToRest && visit.phase == InnVisitPhase.Dining
            && visit.paidGold > 0)
            StartFloat(moneyTemplate, moneyAnimation, innTitlePoint, .5f, visit.paidGold);

        visual.phase = visit.phase;
    }

    /// <summary>Starts independent original recovery feedback without delaying the next hero action.</summary>
    /// <param name="visit">Actual completed meal and recovered units.</param>
    public void BeginRecovery(InnVisitSave visit)
    {
        int index = System.Array.IndexOf(heroIds, visit.heroId);
        StartFloat(recoveryTemplate, recoveryAnimation, heroPoints[index], 2.5f, visit.recoveredPower);
    }

    /// <summary>Displays original player gold feedback only for a real completed collection.</summary>
    /// <param name="amount">Actual credited gold.</param>
    public void ShowCollection(long amount)
    {
        StartFloat(moneyTemplate, moneyAnimation, playerPoint, 2.5f, amount);
    }

    /// <summary>Releases a retired hero's scene-local presentation.</summary>
    /// <param name="heroId">Hero whose presentation is no longer owned.</param>
    public void Remove(int heroId)
    {
        if (!visuals.TryGetValue(heroId, out var visual))
            return;

        visual.speech.gameObject.SetActive(false);
        Destroy(visual.speech.gameObject);
        visuals.Remove(heroId);
    }

    /// <summary>Releases visual owners absent from the current authoritative visit snapshot.</summary>
    /// <param name="heroIds">Current visit identities.</param>
    public void Retain(int[] heroIds)
    {
        foreach (int heroId in visuals.Keys.ToArray())
            if (!heroIds.Contains(heroId))
                Remove(heroId);
    }

    /// <summary>Releases all world feedback before Home actors are destroyed.</summary>
    public void Clear()
    {
        foreach (int heroId in visuals.Keys.ToArray())
            Remove(heroId);

        foreach (var visual in floats)
            Destroy(visual.caption.gameObject);

        floats.Clear();
    }

    /// <summary>Resolves speech after sale projection and advances independent detached floats.</summary>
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

        for (int index = floats.Count - 1; index >= 0; index--)
        {
            var visual = floats[index];
            visual.elapsed += Time.deltaTime;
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

    /// <summary>Releases world mounts if their scene is externally disabled.</summary>
    private void OnDisable()
    {
        Clear();
    }

    /// <summary>Creates an original MoneyFloatCom owned only by this Home presentation.</summary>
    /// <param name="template">Original controller-page template.</param>
    /// <param name="animation">Complete original transition.</param>
    /// <param name="mount">Existing world mount.</param>
    /// <param name="offset">Original vertical mount offset.</param>
    /// <param name="amount">Actual committed amount or recovered native units.</param>
    private void StartFloat(HomeEquipmentPurchaseCaption template, AnimationClip animation,
        Transform mount, float offset, long amount)
    {
        var caption = Instantiate(template, transform, false);
        caption.SetCaption("+" + amount);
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

    /// <summary>Projects original world mounts into the existing Home canvas.</summary>
    /// <param name="target">Scene-owned visual root.</param>
    /// <param name="point">Original world mount.</param>
    private void Place(RectTransform target, Vector3 point)
    {
        Vector3 screen = sceneCamera.WorldToScreenPoint(point);
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var local);
        target.anchoredPosition = local;
    }

    /// <summary>Chooses the original waiting statement corresponding to the actual rejected input.</summary>
    /// <param name="reason">Entity-owned reason.</param>
    /// <returns>Original line, or zero when another action owns the hero or no line applies.</returns>
    private static int WaitText(InnWaitReason reason)
    {
        switch (reason)
        {
            case InnWaitReason.Locked:
                return Config.Excel.TEXT_INN_WAIT_OPEN;
            case InnWaitReason.Full:
                return Config.Excel.TEXT_INN_WAIT_CAPACITY;
            case InnWaitReason.NoFood:
                return Config.Excel.TEXT_INN_WAIT_STOCK;
            case InnWaitReason.NoGold:
                return Config.Excel.TEXT_INN_WAIT_GOLD;
            default:
                return 0;
        }
    }
}
