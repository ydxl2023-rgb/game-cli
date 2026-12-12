using DG.Tweening;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects one original character attribute component and animates it on the independent UI clock.</summary>
public sealed class BattleHealthIndicator : MonoBehaviour
{
    /// <summary>Original component opacity shared by every child.</summary>
    [SerializeField]
    private CanvasGroup opacity;

    /// <summary>Native horizontally filled original health artwork.</summary>
    [SerializeField]
    private Image health;

    /// <summary>Native shield artwork drawn beneath the health fill.</summary>
    [SerializeField]
    private Image shield;

    /// <summary>Original hero-only morale component; unavailable local morale has no invented foreground.</summary>
    [SerializeField]
    private GameObject morale;

    /// <summary>Original elite monster backing.</summary>
    [SerializeField]
    private GameObject elite;

    /// <summary>Original shield icon, hidden for the source initial zero shield.</summary>
    [SerializeField]
    private GameObject shieldIcon;

    /// <summary>Original character-attribute click surface used only to inspect current visible states.</summary>
    [SerializeField]
    private Button detailsButton;

    /// <summary>Original four state icon positions; the fourth shows the original overflow icon.</summary>
    [SerializeField]
    private Image[] buffIcons;

    /// <summary>Original Text mount adjustment in world units.</summary>
    [SerializeField]
    private Vector3 followOffset;

    /// <summary>Room camera borrowed from the current lane owner.</summary>
    private Camera roomCamera;

    /// <summary>Actual native rectangle displaying the current room camera.</summary>
    private RectTransform surface;

    /// <summary>Current source ModelRoot borrowed only while this checkout is active.</summary>
    private Transform modelRoot;

    /// <summary>Original model-local Text mount, independent of its renderer scale.</summary>
    private Vector3 textPoint;

    /// <summary>Frozen report maximum, independent of opening current health.</summary>
    private int maximum;

    /// <summary>Current displayed health value, including an interrupted source tween.</summary>
    private float displayedHealth;

    /// <summary>Current combined health and shield fill on the original independent UI clock.</summary>
    private float displayedCombined;

    /// <summary>Original shared bar maximum captured at the latest attribute notification.</summary>
    private float combinedMaximum;

    /// <summary>Source linear attribute transition owned by this component checkout.</summary>
    private Tween healthTween;

    /// <summary>Original combined shield-fill transition, owned by this checkout.</summary>
    private Tween shieldTween;

    /// <summary>Source opacity transition owned by this component checkout.</summary>
    private Tween fadeTween;

    /// <summary>Source UI time of the current health notification.</summary>
    private double healthChangedAtUi;

    /// <summary>Source UI time of the current movement, death or celebration notification.</summary>
    private double fadeChangedAtUi;

    /// <summary>Whether this component still follows its current room owner.</summary>
    private bool attached;

    /// <summary>Page owner supplying original icon assets and the one read-only detail popup.</summary>
    private BattleNumberPresenter presenter;

    /// <summary>Recorded current state instances, independent of the numerical rule state.</summary>
    private readonly Dictionary<(int buffId, int sourceId), FightBuffChange> states =
        new Dictionary<(int buffId, int sourceId), FightBuffChange>();

    /// <summary>Surviving sources in insertion order, including equal-priority icons.</summary>
    private readonly List<(int buffId, int sourceId)> stateOrder = new List<(int buffId, int sourceId)>();

    /// <summary>Attaches original artwork to the current source mount without borrowing battle authority.</summary>
    /// <param name="camera">Current room projection.</param>
    /// <param name="viewport">Current native room rectangle.</param>
    /// <param name="root">Current logical source ModelRoot.</param>
    /// <param name="point">Original Text mount local to the part root.</param>
    /// <param name="current">Frozen opening current health.</param>
    /// <param name="maximumHealth">Frozen maximum health.</param>
    /// <param name="hero">Whether the source displays the morale component.</param>
    /// <param name="isElite">Whether the original monster quality uses elite artwork.</param>
    public void Attach(Camera camera, RectTransform viewport, Transform root, Vector3 point,
        int current, int maximumHealth, bool hero, bool isElite)
    {
        Detach();
        roomCamera = camera;
        surface = viewport;
        modelRoot = root;
        textPoint = point;
        maximum = maximumHealth;
        displayedHealth = current;
        displayedCombined = current;
        combinedMaximum = Mathf.Max(maximumHealth, current);
        attached = true;
        opacity.alpha = 1;
        morale.SetActive(hero);
        elite.SetActive(isElite);
        shieldIcon.SetActive(false);
        SetHealth(current);
        gameObject.SetActive(true);
        Project();
    }

    /// <summary>Retains the current interrupted value before starting the source linear UI transition.</summary>
    /// <param name="current">Authoritative health already consumed from the frozen report.</param>
    public void ChangeHealth(int current)
    {
        ChangeAttributes(current, 0);
    }

    /// <summary>Consumes frozen health and shield together using the source shared maximum and two linear fills.</summary>
    /// <param name="current">Authoritative current health from this report effect.</param>
    /// <param name="currentShield">Authoritative remaining shield from this same report effect.</param>
    public void ChangeAttributes(int current, int currentShield)
    {
        Sample(healthTween, healthChangedAtUi);
        Sample(shieldTween, healthChangedAtUi);
        healthTween?.Kill(false);
        shieldTween?.Kill(false);
        float combined = (float)current + currentShield;
        combinedMaximum = Mathf.Max(maximum, combined);
        shieldIcon.SetActive(currentShield > 0);
        healthChangedAtUi = Time.unscaledTimeAsDouble;
        healthTween = DOTween.To(() => displayedHealth, SetHealth, current, .1f)
            .SetEase(Ease.Linear).SetUpdate(UpdateType.Manual).SetTarget(this);
        shieldTween = DOTween.To(() => displayedCombined, SetCombined, combined, .1f)
            .SetEase(Ease.Linear).SetUpdate(UpdateType.Manual).SetTarget(this);
    }

    /// <summary>Attaches the actual page owner after native health checkout without adding gameplay authority.</summary>
    /// <param name="owner">Page that owns icons, pooling and state details.</param>
    public void BindBuffs(BattleNumberPresenter owner)
    {
        presenter = owner;
        if (detailsButton)
            detailsButton.onClick.AddListener(OnDetailsClicked);
    }

    /// <summary>Consumes one frozen add, refresh, trigger or removal in report order.</summary>
    /// <param name="change">Recorded state operation.</param>
    public void ChangeBuff(FightBuffChange change)
    {
        var key = (change.buffId, change.sourceId);
        if (change.operation == FightBuffOperation.Remove)
        {
            if (states.Remove(key))
                stateOrder.Remove(key);
        }
        else if (states.ContainsKey(key))
        {
            states[key] = change;
        }
        else if (change.operation != FightBuffOperation.Trigger)
        {
            states.Add(key, change);
            stateOrder.Add(key);
        }

        var visible = CaptureBuffs();
        for (int index = 0; index < buffIcons.Length; index++)
        {
            bool show = index < visible.Length;
            buffIcons[index].gameObject.SetActive(show);
            if (show)
                buffIcons[index].sprite = index == 3 ? presenter.BuffOverflowIcon()
                    : presenter.FindBuffIcon(visible[index].presentation.iconPath);
        }

        presenter.RefreshBuffDetails(this, visible);
    }

    /// <summary>Reads source ShowId-deduplicated states in their original first-visible order.</summary>
    /// <returns>Detached ordered state references, never a mutable rule-state collection.</returns>
    public FightBuffChange[] CaptureBuffs()
    {
        return stateOrder.Select(key => states[key]).Where(state => state.showId > 0 && state.presentation != null)
            .GroupBy(state => state.showId).Select(group => group.First()).ToArray();
    }

    /// <summary>Checks the original attribute opacity and lifetime before opening state details.</summary>
    /// <returns>Whether a real visible state can be inspected.</returns>
    public bool CanInspectBuffs()
    {
        return attached && opacity.alpha >= .5f && CaptureBuffs().Length > 0;
    }

    /// <summary>Ports movement, death and celebration alpha transitions independently of battle speed.</summary>
    /// <param name="alpha">Source target opacity.</param>
    /// <param name="duration">Source UI seconds.</param>
    public void Fade(float alpha, float duration)
    {
        if (alpha < .5f && presenter)
            presenter.CloseBuffDetails(this);

        Sample(fadeTween, fadeChangedAtUi);
        fadeTween?.Kill(false);
        fadeChangedAtUi = Time.unscaledTimeAsDouble;
        fadeTween = opacity.DOFade(alpha, duration).SetEase(Ease.OutQuad)
            .SetUpdate(UpdateType.Manual).SetTarget(this);
    }

    /// <summary>Releases all borrowed owner references and native callbacks before removal or reuse.</summary>
    public void Detach()
    {
        if (presenter)
            presenter.CloseBuffDetails(this);
        if (detailsButton)
            detailsButton.onClick.RemoveListener(OnDetailsClicked);

        states.Clear();
        stateOrder.Clear();
        if (buffIcons != null)
            foreach (var icon in buffIcons)
                icon.gameObject.SetActive(false);
        presenter = null;
        attached = false;
        healthTween?.Kill(false);
        shieldTween?.Kill(false);
        fadeTween?.Kill(false);
        healthTween = null;
        shieldTween = null;
        fadeTween = null;
        roomCamera = null;
        surface = null;
        modelRoot = null;
    }

    /// <summary>Samples original native attribute transitions on the existing independent UI frame clock.</summary>
    private void Update()
    {
        Sample(healthTween, healthChangedAtUi);
        Sample(shieldTween, healthChangedAtUi);
        Sample(fadeTween, fadeChangedAtUi);
    }

    /// <summary>Follows the final current model pose after source room movement on every rendered frame.</summary>
    private void LateUpdate()
    {
        if (attached)
            Project();
    }

    /// <summary>Cancels native UI animation when the owning page or component is hidden.</summary>
    private void OnDisable()
    {
        Detach();
    }

    /// <summary>Samples only the current owned native tween with the original UI-frame elapsed time.</summary>
    /// <param name="tween">Current health or opacity transition.</param>
    /// <param name="born">UI time of its original notification.</param>
    private static void Sample(Tween tween, double born)
    {
        if (tween != null && tween.IsActive())
            tween.Goto((float)(Time.unscaledTimeAsDouble - born), false);
    }

    /// <summary>Updates source horizontal fills, preserving their full original geometry.</summary>
    /// <param name="value">Current independently tweened local health value.</param>
    private void SetHealth(float value)
    {
        displayedHealth = value;
        health.fillAmount = combinedMaximum > 0 ? Mathf.Clamp01(value / combinedMaximum) : 0;
        SetCombined(displayedCombined);
    }

    /// <summary>Updates the original lower fill with health plus shield, without changing the health foreground.</summary>
    /// <param name="value">Interpolated combined value on the UI clock.</param>
    private void SetCombined(float value)
    {
        displayedCombined = value;
        shield.fillAmount = combinedMaximum > 0 ? Mathf.Clamp01(value / combinedMaximum) : 0;
    }

    /// <summary>Routes the original attribute click to its page-owned read-only popup.</summary>
    private void OnDetailsClicked()
    {
        if (CanInspectBuffs())
            presenter.OpenBuffDetails(this);
    }

    /// <summary>Converts the original world mount into the owning page's displayed room rectangle.</summary>
    private void Project()
    {
        if (!modelRoot || !roomCamera || !surface)
            return;

        Vector3 world = modelRoot.TransformPoint(textPoint) + followOffset;
        Vector3 viewport = roomCamera.WorldToViewportPoint(world);
        Rect rectangle = surface.rect;
        transform.position = surface.TransformPoint(new Vector3(rectangle.xMin + viewport.x * rectangle.width,
            rectangle.yMin + viewport.y * rectangle.height));
    }
}
