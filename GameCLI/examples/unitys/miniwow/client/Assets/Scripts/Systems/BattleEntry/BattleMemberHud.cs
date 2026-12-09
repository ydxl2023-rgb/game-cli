using UnityEngine;
using UnityEngine.UI;

/// <summary>Projects one frozen attacker identity and its own playback health into the original HUD item.</summary>
public sealed class BattleMemberHud : MonoBehaviour
{
    /// <summary>Original body artwork inside the source ellipse mask.</summary>
    [SerializeField]
    private Image portrait;

    /// <summary>Original GLoader whose pivot and scale retain the body-icon animation space.</summary>
    [SerializeField]
    private RectTransform portraitLoader;

    /// <summary>Original member name.</summary>
    [SerializeField]
    private Text memberName;

    /// <summary>Original level label.</summary>
    [SerializeField]
    private Text level;

    /// <summary>Original level style icon.</summary>
    [SerializeField]
    private Image levelStyle;

    /// <summary>Original level style pages in their source controller order.</summary>
    [SerializeField]
    private Sprite[] levelStyles;

    /// <summary>Original trimmed sprite offsets and dimensions for each level style page.</summary>
    [SerializeField]
    private Vector4[] levelStyleBounds;

    /// <summary>Original level interval selecting a style page.</summary>
    [SerializeField]
    private int levelStep;

    /// <summary>Original captain marker shown only for the first attacker.</summary>
    [SerializeField]
    private GameObject captain;

    /// <summary>Original HP component hidden by the source dead state.</summary>
    [SerializeField]
    private RectTransform healthRoot;

    /// <summary>Original horizontal HP fill.</summary>
    [SerializeField]
    private Image health;

    /// <summary>Original percentage title.</summary>
    [SerializeField]
    private Text healthTitle;

    /// <summary>Original dead-state caption.</summary>
    [SerializeField]
    private GameObject dead;

    /// <summary>Native item visibility matching the original delayed entrance.</summary>
    [SerializeField]
    private CanvasGroup visibility;

    /// <summary>Original name entrance opacity.</summary>
    [SerializeField]
    private CanvasGroup nameOpacity;

    /// <summary>Original HP entrance opacity.</summary>
    [SerializeField]
    private CanvasGroup healthOpacity;

    /// <summary>Original captain entrance opacity.</summary>
    [SerializeField]
    private CanvasGroup captainOpacity;

    /// <summary>Original level entrance opacity.</summary>
    [SerializeField]
    private CanvasGroup levelOpacity;

    /// <summary>Source pixels converted to the native reference width.</summary>
    [SerializeField]
    private float units;

    /// <summary>Battle-local identity used by the playback's per-target HP dictionary.</summary>
    private int instanceId;

    /// <summary>Owned identity retained independently of the model and visible list position.</summary>
    private int ownedHeroId;

    /// <summary>Frozen model identity used for name and portrait binding.</summary>
    private int modelId;

    /// <summary>Frozen maximum health from this battle rather than later configuration.</summary>
    private int maximum;

    /// <summary>Last authoritative individual HP observation.</summary>
    private int observed;

    /// <summary>Displayed health at the start of the original short HP tween.</summary>
    private float previous;

    /// <summary>Time consumed by the original individual HP tween.</summary>
    private float healthTime;

    /// <summary>Original staggered entrance time, negative before this item is revealed.</summary>
    private float entranceTime;

    /// <summary>Original loader pivot position before its idle motion.</summary>
    private Vector2 portraitOrigin;

    /// <summary>Whether this authored slot owns a real frozen attacker.</summary>
    private bool occupied;

    /// <summary>Binds one attacker without using list position as its health identity.</summary>
    /// <param name="member">Frozen real participant.</param>
    /// <param name="body">Exact original BodyIcon sprite.</param>
    /// <param name="bodySize">Original untrimmed body-icon dimensions.</param>
    /// <param name="name">Localized actual member name.</param>
    /// <param name="isCaptain">Whether this is the first attacker in this lane.</param>
    internal void Bind(FightParticipant member, Sprite body, Vector2 bodySize, string name, bool isCaptain)
    {
        instanceId = member.instanceId;
        ownedHeroId = member.ownedHeroId;
        modelId = member.modelId;
        maximum = member.maxHealth ?? 100;
        observed = member.health;
        previous = observed;
        healthTime = .2f;
        occupied = true;
        portrait.sprite = body;
        portrait.rectTransform.sizeDelta = bodySize * units;
        memberName.text = name;
        level.text = member.level.ToString();
        int style = Mathf.Min(member.level / levelStep, levelStyles.Length - 1);
        levelStyle.sprite = levelStyles[style];
        Vector4 styleBounds = levelStyleBounds[style];
        levelStyle.rectTransform.anchoredPosition = new Vector2(styleBounds.x, -styleBounds.y) * units;
        levelStyle.rectTransform.sizeDelta = new Vector2(styleBounds.z, styleBounds.w) * units;
        captain.SetActive(isCaptain);
        portraitOrigin = portraitLoader.anchoredPosition;
        health.fillAmount = Mathf.Clamp01((float)observed / maximum);
        healthTitle.text = Mathf.RoundToInt(health.fillAmount * 100f) + "%";
        healthRoot.gameObject.SetActive(observed > 0);
        dead.SetActive(observed <= 0);
        gameObject.SetActive(true);
    }

    /// <summary>Starts the original one-second lead-in and per-attacker stagger.</summary>
    /// <param name="slot">Zero-based attacker order within this lane.</param>
    internal void Begin(int slot)
    {
        entranceTime = -1f - slot * .2f;
        visibility.alpha = 0;
    }

    /// <summary>Samples only this attacker's consumed HP and the independent UI presentation clock.</summary>
    /// <param name="room">Owning lane's actual playback dictionary.</param>
    /// <param name="elapsed">UI elapsed seconds, independent of combat playback multiplier.</param>
    /// <returns>Whether a real member owns this item.</returns>
    internal bool Tick(BattleLaneView room, float elapsed)
    {
        if (!occupied)
            return false;

        int current = room.HeroHealth(instanceId);
        if (current != observed)
        {
            previous = health.fillAmount * maximum;
            observed = current;
            healthTime = 0;
        }
        healthTime += elapsed;
        float progress = Mathf.Clamp01(healthTime / .2f);
        float displayed = Mathf.Lerp(previous, observed, progress);
        health.fillAmount = Mathf.Clamp01(displayed / maximum);
        healthTitle.text = Mathf.RoundToInt(health.fillAmount * 100f) + "%";
        healthRoot.gameObject.SetActive(observed > 0);
        dead.SetActive(observed <= 0);
        entranceTime += elapsed;
        visibility.alpha = entranceTime < 0 ? 0 : 1;
        if (entranceTime >= 0)
            SampleEntrance();

        return true;
    }

    /// <summary>Retires an unoccupied authored slot without retaining an old battle identity.</summary>
    internal void Clear()
    {
        occupied = false;
        instanceId = 0;
        ownedHeroId = 0;
        modelId = 0;
        gameObject.SetActive(false);
    }

    /// <summary>Samples the decoded original item entrance and body-icon idle translation.</summary>
    private void SampleEntrance()
    {
        float first = Mathf.Clamp01(entranceTime / (1f / 3f));
        float second = Mathf.Clamp01((entranceTime - 1f / 3f) / .25f);
        float x = entranceTime < 1f / 3f
            ? Mathf.Lerp(-57, 84, 1f - (1f - first) * (1f - first))
            : Mathf.Lerp(84, 66, 1f - (1f - second) * (1f - second));
        healthRoot.anchoredPosition = new Vector2(x * units, healthRoot.anchoredPosition.y);
        memberName.rectTransform.anchoredPosition = new Vector2(
            (entranceTime >= 1f / 3f ? x - second : x) * units, memberName.rectTransform.anchoredPosition.y);
        nameOpacity.alpha = healthOpacity.alpha = first;
        captainOpacity.alpha = levelOpacity.alpha = second;
        float back = 1f + 2.70158f * Mathf.Pow(second - 1f, 3f) + 1.70158f * Mathf.Pow(second - 1f, 2f);
        captain.transform.localScale = Vector3.one * (.7f * back);
        levelOpacity.transform.localScale = Vector3.one * (.4f * back);
        portraitLoader.anchoredPosition = portraitOrigin
            + Vector2.down * (Mathf.PingPong(entranceTime / .3f, 1f) * 5f * units);
    }
}
