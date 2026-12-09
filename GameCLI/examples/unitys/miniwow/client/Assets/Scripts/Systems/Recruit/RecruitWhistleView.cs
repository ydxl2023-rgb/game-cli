using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Original Spine names used by the second story whistle.</summary>
public static class RecruitWhistleAnimationNames
{
    /// <summary>Original waiting animation.</summary>
    public const string idle = "idle";

    /// <summary>Original fracture animation.</summary>
    public const string fracture = "sui";
}

/// <summary>Renders the recovered native whistle hierarchy using the existing isolated UI effect mechanism.</summary>
[RequireComponent(typeof(RawImage))]
public sealed class RecruitWhistleView : MonoBehaviour
{
    /// <summary>Recovered original prefab, including Spine branches and native particles.</summary>
    [SerializeField]
    private GameObject effectPrefab;

    /// <summary>Authored Widget owning this completion notification.</summary>
    [SerializeField]
    private UIRecruitWhistle owner;

    /// <summary>Source remaining-one caption visible before the fracture starts.</summary>
    [SerializeField]
    private GameObject idleCaption;

    /// <summary>Source remaining-zero caption visible during the fracture.</summary>
    [SerializeField]
    private GameObject fractureCaption;

    /// <summary>Source UI framing in native effect units.</summary>
    [SerializeField]
    private float viewSize;

    /// <summary>Second-stage input delay from UIHornAnimationView.</summary>
    [SerializeField]
    private float inputDelay;

    /// <summary>Original PlayStage3 presentation hold, independent of the task reward.</summary>
    [SerializeField]
    private float fractureSeconds;

    /// <summary>Isolated original effect stage owned by this page.</summary>
    private GameObject stage;

    /// <summary>Original effect instance owned by the isolated stage.</summary>
    private GameObject effect;

    /// <summary>Transparent UI render target.</summary>
    private RenderTexture surface;

    /// <summary>Elapsed page or fracture presentation time.</summary>
    private float elapsed;

    /// <summary>Whether the original fracture branch has started.</summary>
    private bool fracturing;

    /// <summary>Whether this instance already delivered its actual completion.</summary>
    private bool completed;

    /// <summary>Starts the original sui branch after the source idle input delay.</summary>
    /// <returns>Whether this click started the fracture.</returns>
    public bool Fracture()
    {
        if (fracturing || completed || elapsed < inputDelay)
            return false;

        elapsed = 0;
        fracturing = true;
        idleCaption.SetActive(false);
        fractureCaption.SetActive(true);
        ShowBranch(true);

        return true;
    }

    /// <summary>Creates the same isolated camera surface used by the existing native opening effects.</summary>
    private void OnEnable()
    {
        elapsed = 0;
        fracturing = false;
        completed = false;
        stage = new GameObject(nameof(RecruitWhistleView));
        stage.transform.position = new Vector3(12000, 12000, 12000);
        effect = Instantiate(effectPrefab, stage.transform);
        effect.transform.localPosition = Vector3.zero;
        foreach (var child in effect.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = 31;

        surface = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32);
        surface.Create();
        var view = new GameObject(nameof(Camera));
        view.transform.SetParent(stage.transform, false);
        view.transform.localPosition = new Vector3(0, 0, -10);
        var camera = view.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = viewSize;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 20;
        camera.cullingMask = 1 << 31;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.targetTexture = surface;
        GetComponent<RawImage>().texture = surface;
        idleCaption.SetActive(true);
        fractureCaption.SetActive(false);
        ShowBranch(false);
    }

    /// <summary>Advances only this page's actual presentation, never its durable economic state.</summary>
    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (!fracturing || completed || elapsed < fractureSeconds)
            return;

        completed = true;
        owner.CompletePresentation();
    }

    /// <summary>Releases the UI surface and original effect when the page closes.</summary>
    private void OnDisable()
    {
        GetComponent<RawImage>().texture = null;
        Destroy(stage);
        if (surface)
        {
            surface.Release();
            Destroy(surface);
        }

        effect = null;
        stage = null;
    }

    /// <summary>Selects recovered branch objects through their authored skeleton animation identity.</summary>
    /// <param name="fracture">Whether the original sui branch is active.</param>
    private void ShowBranch(bool fracture)
    {
        foreach (var skeleton in effect.GetComponentsInChildren<SkeletonAnimation>(true))
        {
            bool selected = skeleton.AnimationName == (fracture
                ? RecruitWhistleAnimationNames.fracture : RecruitWhistleAnimationNames.idle);
            skeleton.gameObject.SetActive(selected);
            if (selected)
            {
                skeleton.Initialize(false);
                skeleton.AnimationState.SetAnimation(0, skeleton.AnimationName, !fracture);
                foreach (var particles in skeleton.GetComponentsInChildren<ParticleSystem>())
                    particles.Play(false);
            }
        }
    }
}
