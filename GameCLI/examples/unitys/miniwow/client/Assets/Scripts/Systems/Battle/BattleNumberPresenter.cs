using System.Collections;
using System.Collections.Generic;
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
    BeneficialBuff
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

    /// <summary>Original page-owned projected character attribute component.</summary>
    [SerializeField] private BattleHealthIndicator healthTemplate;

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
    /// <returns>Source component-acquisition continuations.</returns>
    private IEnumerator ShowComponent(BattleNumberKind kind, string value, Camera camera,
        RectTransform surface, Vector3 worldPosition)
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
        });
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
            default: throw new System.ArgumentOutOfRangeException(nameof(kind));
        }
    }
}
