using System.Collections;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;

/// <summary>Available native components supported by the current recorded report format.</summary>
public enum BattleNumberKind
{
    /// <summary>Normal noncritical damage; caster side does not imply counterattack style.</summary>
    Damage,
    /// <summary>Positive healing value.</summary>
    Heal,
    /// <summary>Common component controller index one.</summary>
    Dodge,
    /// <summary>Original static skill-name component with independent background and title opacity.</summary>
    SkillName,
    /// <summary>Original beneficial buff component for the current local self-skill report.</summary>
    BeneficialBuff,

    /// <summary>Original image-based block controller page.</summary>
    Block,

    /// <summary>Original image-based combo controller page.</summary>
    Combo,

    /// <summary>Original image-based counter controller page.</summary>
    Counter
}

/// <summary>Owns source-style FIFO component pools and asynchronous projection for one fight page.</summary>
public sealed class BattleNumberPresenter : MonoBehaviour
{
    /// <summary>Global source battle text layer.</summary>
    [SerializeField] private RectTransform layer;

    /// <summary>Original damage component template.</summary>
    [SerializeField] private BattleNumberIndicator damage;

    /// <summary>Original healing component template.</summary>
    [SerializeField] private BattleNumberIndicator heal;

    /// <summary>Original image-based dodge component template.</summary>
    [SerializeField] private BattleNumberIndicator dodge;

    /// <summary>Original skill-name title and backing template.</summary>
    [SerializeField] private BattleNumberIndicator skillName;

    /// <summary>Original beneficial buff title and motion template.</summary>
    [SerializeField] private BattleNumberIndicator beneficialBuff;

    /// <summary>Original block component sharing the original common-title motion.</summary>
    [SerializeField]
    private BattleNumberIndicator block;

    /// <summary>Original combo component sharing the original common-title motion.</summary>
    [SerializeField]
    private BattleNumberIndicator combo;

    /// <summary>Original counter component sharing the original common-title motion.</summary>
    [SerializeField]
    private BattleNumberIndicator counter;

    /// <summary>Original page-owned projected character attribute component.</summary>
    [SerializeField] private BattleHealthIndicator healthTemplate;

    /// <summary>Stable original icon paths frozen into state display snapshots.</summary>
    [SerializeField]
    private string[] buffIconPaths;

    /// <summary>Original padded state sprites paired with the stable source paths.</summary>
    [SerializeField]
    private Sprite[] buffIconSprites;

    /// <summary>Original fourth-slot overflow icon from BuffIcon.</summary>
    [SerializeField]
    private Sprite buffOverflowIcon;

    /// <summary>Actual character awaiting the current asynchronous state-detail page load.</summary>
    private BattleHealthIndicator pendingBuffDetails;

    /// <summary>Original attribute component FIFO shared only within this fight page.</summary>
    private readonly Queue<BattleHealthIndicator> idleHealth = new Queue<BattleHealthIndicator>();

    /// <summary>All attribute components owned by this page, including idle checkouts.</summary>
    private readonly List<BattleHealthIndicator> healthInstances = new List<BattleHealthIndicator>();

    /// <summary>Idle component queues by original component identity.</summary>
    private readonly Dictionary<BattleNumberKind, Queue<BattleNumberIndicator>> idle =
        new Dictionary<BattleNumberKind, Queue<BattleNumberIndicator>>();

    /// <summary>Every instantiated indicator owned exclusively by this page.</summary>
    private readonly List<BattleNumberIndicator> instances = new List<BattleNumberIndicator>();

    /// <summary>Time since the source idle-pool collection tick.</summary>
    private float collectionTime;

    /// <summary>Queues a source component without blocking the report's action clock.</summary>
    /// <param name="kind">Actual report-supported native style.</param>
    /// <param name="value">Formatted title.</param>
    /// <param name="camera">Current room camera used after the source load guards.</param>
    /// <param name="surface">Actual room rectangle displayed on this page.</param>
    /// <param name="worldPosition">Birth position snapshot including native jitter.</param>
    public void Show(BattleNumberKind kind, string value, Camera camera, RectTransform surface, Vector3 worldPosition)
    {
        if (isActiveAndEnabled)
            StartCoroutine(ShowComponent(kind, value, camera, surface, worldPosition));
    }

    /// <summary>Queues the original state title component with the frozen source type, color and size.</summary>
    /// <param name="style">Frozen original title presentation.</param>
    /// <param name="camera">Current room camera.</param>
    /// <param name="surface">Actual displayed room rectangle.</param>
    /// <param name="worldPosition">Original target hit-point position.</param>
    public void ShowBuff(FightBuffPresentation style, Camera camera, RectTransform surface, Vector3 worldPosition)
    {
        if (isActiveAndEnabled)
            StartCoroutine(ShowComponent(BattleNumberKind.BeneficialBuff, style.label,
                camera, surface, worldPosition, style));
    }

    /// <summary>Acquires the original attribute component after this room's models are ready.</summary>
    /// <param name="camera">Current room camera.</param>
    /// <param name="surface">Current displayed room rectangle.</param>
    /// <param name="root">Current logical model root.</param>
    /// <param name="point">Original Text mount.</param>
    /// <param name="participant">Frozen current participant data.</param>
    /// <param name="maximum">Frozen maximum with an explicit legacy local-rule fallback.</param>
    /// <param name="hero">Whether source displays hero morale.</param>
    /// <param name="elite">Whether source uses elite monster artwork.</param>
    /// <returns>A native attribute component owned exclusively by this page.</returns>
    public BattleHealthIndicator ShowHealth(Camera camera, RectTransform surface, Transform root,
        Vector3 point, FightParticipant participant, int maximum, bool hero, bool elite)
    {
        BattleHealthIndicator component;
        if (idleHealth.Count > 0)
            component = idleHealth.Dequeue();
        else
        {
            component = Instantiate(healthTemplate, layer, false);
            healthInstances.Add(component);
        }
        component.transform.SetAsLastSibling();
        component.Attach(camera, surface, root, point, participant.health, maximum, hero, elite);
        component.BindBuffs(this);

        return component;
    }

    /// <summary>Immediately detaches the old actor before the source deferred FIFO return.</summary>
    /// <param name="component">Current component checkout belonging to this page.</param>
    public void ReleaseHealth(BattleHealthIndicator component)
    {
        if (!component || !healthInstances.Contains(component))
            return;

        component.Detach();
        component.gameObject.SetActive(false);
        if (isActiveAndEnabled)
            StartCoroutine(ReturnHealth(component));
    }

    /// <summary>Retires all presentation work without changing report data or battle state.</summary>
    public void Clear()
    {
        if (pendingBuffDetails)
            CloseBuffDetails(pendingBuffDetails);

        StopAllCoroutines();
        foreach (var item in instances)
            if (item)
            {
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
        instances.Clear();
        idle.Clear();
        foreach (var item in healthInstances)
            if (item)
            {
                item.Detach();
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
        healthInstances.Clear();
        idleHealth.Clear();
        collectionTime = 0;
    }

    /// <summary>Resolves a frozen original state icon using the explicitly installed page catalog.</summary>
    /// <param name="path">Stable original resource path captured with this report.</param>
    /// <returns>The native source sprite for that exact identity.</returns>
    internal Sprite FindBuffIcon(string path)
    {
        int index = System.Array.IndexOf(buffIconPaths, path);
        if (index < 0 || index >= buffIconSprites.Length || !buffIconSprites[index])
            throw new System.InvalidOperationException("The recorded state icon is not installed: " + path);

        return buffIconSprites[index];
    }

    /// <summary>Reads the source fourth-slot overflow artwork.</summary>
    /// <returns>The explicitly installed original overflow icon.</returns>
    internal Sprite BuffOverflowIcon()
    {
        if (!buffOverflowIcon)
            throw new System.InvalidOperationException("The original state overflow icon is not installed.");

        return buffOverflowIcon;
    }

    /// <summary>Opens the source read-only popup for a currently visible character component.</summary>
    /// <param name="owner">Actual clicked health component.</param>
    /// <returns>Whether the page request or current-page refresh was accepted.</returns>
    internal bool OpenBuffDetails(BattleHealthIndicator owner)
    {
        if (!isActiveAndEnabled || !owner.CanInspectBuffs())
            return false;

        if (UISystem.GetSingleton().TryGetWidget<UIBattleBuffDetails>(out var current))
        {
            current.Invalidate(owner, owner.CaptureBuffs());
            current.Place(owner.transform.TransformPoint(new Vector3(90, 90, 0)));

            return true;
        }

        if (pendingBuffDetails)
            CloseBuffDetails(pendingBuffDetails);
        pendingBuffDetails = owner;

        UISystem.GetSingleton().OpenWidget<UIBattleBuffDetails>(OnOpened);

        return true;

        /// <summary>Consumes the current real component intent after the shared loader completes.</summary>
        /// <param name="widget">Loaded source detail page.</param>
        void OnOpened(UIBattleBuffDetails widget)
        {
            if (widget)
            {
                if (ReferenceEquals(pendingBuffDetails, owner) && owner && owner.CanInspectBuffs())
                {
                    pendingBuffDetails = null;
                    widget.Invalidate(owner, owner.CaptureBuffs());
                    widget.Place(owner.transform.TransformPoint(new Vector3(90, 90, 0)));
                }
            }
        }
    }

    /// <summary>Refreshes only the detail page belonging to the changed current component.</summary>
    /// <param name="owner">Actual changed component.</param>
    /// <param name="states">Source-visible states after the recorded operation.</param>
    internal void RefreshBuffDetails(BattleHealthIndicator owner, FightBuffChange[] states)
    {
        if (UISystem.GetSingleton().TryGetWidget<UIBattleBuffDetails>(out var widget) && widget.IsFor(owner))
            widget.Invalidate(owner, states);
    }

    /// <summary>Closes the source detail page on movement, death, release or pending-load cancellation.</summary>
    /// <param name="owner">Actual component relinquishing its detail presentation.</param>
    /// <returns>Whether this owner had a pending or visible detail page to close.</returns>
    internal bool CloseBuffDetails(BattleHealthIndicator owner)
    {
        bool pending = ReferenceEquals(pendingBuffDetails, owner);
        bool visible = UISystem.GetSingleton().TryGetWidget<UIBattleBuffDetails>(out var widget)
            && widget.IsFor(owner);
        if (!pending && !visible)
            return false;

        if (pending)
            pendingBuffDetails = null;

        System.Type[] widgets = new System.Type[] {
            typeof(UIBattleBuffDetails)
        };

        UISystem.GetSingleton().CloseWidget(widgets, immediate: true);

        return true;
    }

    /// <summary>Collects one excess idle component per source pool every two UI seconds.</summary>
    private void Update()
    {
        collectionTime += Time.unscaledDeltaTime;
        if (collectionTime < 2)
            return;
        collectionTime = 0;
        foreach (var queue in idle.Values)
            if (queue.Count > 3)
            {
                var item = queue.Dequeue();
                instances.Remove(item);
                Destroy(item.gameObject);
            }
        if (idleHealth.Count > 3)
        {
            var item = idleHealth.Dequeue();
            healthInstances.Remove(item);
            Destroy(item.gameObject);
        }
    }

    /// <summary>Releases pending guards, active callbacks and idle objects with the owning page.</summary>
    private void OnDisable()
    {
        Clear();
    }

    /// <summary>Mirrors package-mutex and conditional cached-package frame continuations.</summary>
    /// <param name="kind">Original component identity.</param>
    /// <param name="value">Recorded formatted title.</param>
    /// <param name="camera">Current room projection camera.</param>
    /// <param name="surface">Current room display rectangle.</param>
    /// <param name="worldPosition">Frozen birth position.</param>
    /// <param name="style">Optional original state title overrides, absent for legacy title use.</param>
    /// <returns>Source component-acquisition continuations.</returns>
    private IEnumerator ShowComponent(BattleNumberKind kind, string value, Camera camera,
        RectTransform surface, Vector3 worldPosition, FightBuffPresentation style = null)
    {
        yield return null;
        if (!camera || !surface)
            yield break;
        if (!idle.TryGetValue(kind, out var queue))
        {
            queue = new Queue<BattleNumberIndicator>();
            idle.Add(kind, queue);
        }
        BattleNumberIndicator indicator;
        if (queue.Count > 0)
            indicator = queue.Dequeue();
        else
        {
            yield return null;
            if (!camera || !surface)
                yield break;
            var template = Template(kind);
            indicator = Instantiate(template, layer, false);
            instances.Add(indicator);
        }
        Vector3 viewport = camera.WorldToViewportPoint(worldPosition);
        Rect rectangle = surface.rect;
        indicator.transform.position = surface.TransformPoint(new Vector3(
            rectangle.xMin + viewport.x * rectangle.width, rectangle.yMin + viewport.y * rectangle.height));
        indicator.transform.SetAsLastSibling();

        indicator.Begin(value, item =>
        {
            if (this && isActiveAndEnabled && instances.Contains(item))
                StartCoroutine(ReturnComponent(queue, item));
        }, style);
    }

    /// <summary>Hides immediately but defers FIFO availability like the source MTimers removal.</summary>
    /// <param name="queue">Matching original component FIFO.</param>
    /// <param name="indicator">Completed checkout owned by this page.</param>
    /// <returns>Deferred source removal continuation.</returns>
    private IEnumerator ReturnComponent(Queue<BattleNumberIndicator> queue, BattleNumberIndicator indicator)
    {
        indicator.gameObject.SetActive(false);
        yield return null;
        queue.Enqueue(indicator);
    }

    /// <summary>Defers attribute FIFO reuse until the source removal continuation.</summary>
    /// <param name="component">Retired native component whose actor references are already cleared.</param>
    /// <returns>Single source removal frame.</returns>
    private IEnumerator ReturnHealth(BattleHealthIndicator component)
    {
        yield return null;
        if (component && healthInstances.Contains(component))
            idleHealth.Enqueue(component);
    }

    /// <summary>Requires an explicitly supported original source component.</summary>
    /// <param name="kind">Actual source presentation style.</param>
    /// <returns>Serialized native template for this page.</returns>
    private BattleNumberIndicator Template(BattleNumberKind kind)
    {
        switch (kind)
        {
            case BattleNumberKind.Damage: return damage;
            case BattleNumberKind.Heal: return heal;
            case BattleNumberKind.Dodge: return dodge;
            case BattleNumberKind.SkillName: return skillName;
            case BattleNumberKind.BeneficialBuff: return beneficialBuff;
            case BattleNumberKind.Block: return block;
            case BattleNumberKind.Combo: return combo;
            case BattleNumberKind.Counter: return counter;
            default: throw new System.ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
