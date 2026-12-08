using DG.Tweening;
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

    /// <summary>Source linear attribute transition owned by this component checkout.</summary>
    private Tween healthTween;

    /// <summary>Source opacity transition owned by this component checkout.</summary>
    private Tween fadeTween;

    /// <summary>Source UI time of the current health notification.</summary>
    private double healthChangedAtUi;

    /// <summary>Source UI time of the current movement, death or celebration notification.</summary>
    private double fadeChangedAtUi;

    /// <summary>Whether this component still follows its current room owner.</summary>
    private bool attached;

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
        Sample(healthTween, healthChangedAtUi);
        healthTween?.Kill(false);
        healthChangedAtUi = Time.unscaledTimeAsDouble;
        healthTween = DOTween.To(() => displayedHealth, SetHealth, current, .1f)
            .SetEase(Ease.Linear).SetUpdate(UpdateType.Manual).SetTarget(this);
    }

    /// <summary>Ports movement, death and celebration alpha transitions independently of battle speed.</summary>
    /// <param name="alpha">Source target opacity.</param>
    /// <param name="duration">Source UI seconds.</param>
    public void Fade(float alpha, float duration)
    {
        Sample(fadeTween, fadeChangedAtUi);
        fadeTween?.Kill(false);
        fadeChangedAtUi = Time.unscaledTimeAsDouble;
        fadeTween = opacity.DOFade(alpha, duration).SetEase(Ease.OutQuad)
            .SetUpdate(UpdateType.Manual).SetTarget(this);
    }

    /// <summary>Releases all borrowed owner references and native callbacks before removal or reuse.</summary>
    public void Detach()
    {
        attached = false;
        healthTween?.Kill(false);
        fadeTween?.Kill(false);
        healthTween = null;
        fadeTween = null;
        roomCamera = null;
        surface = null;
        modelRoot = null;
    }

    /// <summary>Samples original native attribute transitions on the existing independent UI frame clock.</summary>
    private void Update()
    {
        Sample(healthTween, healthChangedAtUi);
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
        float denominator = Mathf.Max(maximum, value);
        float fraction = denominator > 0 ? Mathf.Clamp01(value / denominator) : 0;
        health.fillAmount = fraction;
        // BattleUtility initializes shield to zero; its combined fill remains beneath HP.
        shield.fillAmount = fraction;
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
