using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Replays the original candidate-light sequence after its result has already been committed.</summary>
public sealed class RecruitCallingView : MonoBehaviour
{
    /// <summary>Widget that reveals its already saved result.</summary>
    [SerializeField]
    private UIRecruitCall owner;

    /// <summary>Original ordered three-card pool.</summary>
    [SerializeField]
    private int[] heroIds;

    /// <summary>Original illustrations controlled by the candidate gray state.</summary>
    [SerializeField]
    private Image[] illustrations;

    /// <summary>Original card backings controlled by the candidate gray state.</summary>
    [SerializeField]
    private Image[] backings;

    /// <summary>Original candidate pivots used by the moving light.</summary>
    [SerializeField]
    private RectTransform[] pivots;

    /// <summary>Original quality-effect graph mounts.</summary>
    [SerializeField]
    private RectTransform[] qualities;

    /// <summary>Original bottom-ring graph mounts.</summary>
    [SerializeField]
    private RectTransform[] bottoms;

    /// <summary>Original count-controller offsets for the two remaining candidate slots.</summary>
    [SerializeField]
    private Vector2[] shortPoolOffsets;

    /// <summary>Transparent surface above the native card images.</summary>
    [SerializeField]
    private RawImage screen;

    /// <summary>Original quality graph surface drawn behind the candidate illustrations.</summary>
    [SerializeField]
    private RawImage backScreen;

    /// <summary>Original six effect prefabs in light, cycle, burst, ring, quality, selected order.</summary>
    [SerializeField]
    private GameObject[] prefabs;

    /// <summary>Original back-light effects indexed by actual hero quality.</summary>
    [SerializeField]
    private GameObject[] qualityPrefabs;

    /// <summary>Original selected-result effects indexed by actual hero quality.</summary>
    [SerializeField]
    private GameObject[] selectedPrefabs;

    /// <summary>Original main-card back-light surface below the actual hero models.</summary>
    [SerializeField]
    private RawImage mainQualityScreen;

    /// <summary>Original main-card quality mounts, matching their actual hero feet.</summary>
    [SerializeField]
    private RectTransform[] mainQualityMounts;

    /// <summary>Original UI camera conversion after the product's 1.5 design scale.</summary>
    [SerializeField]
    private float pixelsPerUnit;

    /// <summary>Five original recruitment-experience icons reused for every successful call.</summary>
    [SerializeField]
    private Image[] experienceParticles = Array.Empty<Image>();

    /// <summary>Actual first-call and continuation button mounts.</summary>
    [SerializeField]
    private RectTransform[] experienceSources;

    /// <summary>Original recruitment-level label receiving the experience icons.</summary>
    [SerializeField]
    private RectTransform experienceTarget;

    /// <summary>Owned source sequence, never a business transaction.</summary>
    private Coroutine sequence;

    /// <summary>Owned experience-flight presentation independent of business experience.</summary>
    private Coroutine experienceFlight;

    /// <summary>Original level-label scale restored after cancellation.</summary>
    private Vector3 experienceScale;

    /// <summary>Authored three-candidate card positions retained for count-controller changes.</summary>
    private Vector3[] cardPositions;

    /// <summary>Authored bottom centers, independent of each first-pool image's height.</summary>
    private Vector3[] portraitPositions;

    /// <summary>Isolated effect stage using the existing transparent UI camera mechanism.</summary>
    private GameObject stage;

    /// <summary>Transparent render target owned by this visible page.</summary>
    private RenderTexture surface;

    /// <summary>Transparent quality surface owned by the same visible page.</summary>
    private RenderTexture backSurface;

    /// <summary>Owned original main-card quality-effect stage.</summary>
    private GameObject mainQualityStage;

    /// <summary>Owned main-card quality render target.</summary>
    private RenderTexture mainQualitySurface;

    /// <summary>Candidate identities whose main-card quality effects are currently installed.</summary>
    private int[] mainQualityIdentities = Array.Empty<int>();

    /// <summary>Current effect at the moving original light graph.</summary>
    private GameObject light;

    /// <summary>Effects at each original quality graph.</summary>
    private readonly List<GameObject> qualityEffects = new List<GameObject>();

    /// <summary>Whether a committed result is currently being revealed.</summary>
    /// <returns>Whether the source presentation still owns the page.</returns>
    public bool IsPlaying()
    {
        return sequence != null;
    }

    /// <summary>Uses only the identities frozen by the actual current pool or paid result.</summary>
    /// <param name="candidates">Available source identities in their frozen order.</param>
    /// <param name="portraitIds">Hero keys for the original untrimmed body images.</param>
    /// <param name="revealSizes">Matching image dimensions at the source loader scale.</param>
    public void SetCandidates(int[] candidates, int[] portraitIds, Vector2[] revealSizes)
    {
        if (sequence != null)
            return;

        heroIds = (int[])candidates.Clone();
        if (cardPositions == null)
        {
            cardPositions = pivots.Select(pivot => pivot.parent.localPosition).ToArray();
            portraitPositions = illustrations.Select(portrait => portrait.transform.localPosition
                - Vector3.up * (portrait.rectTransform.sizeDelta.y * .5f)).ToArray();
        }

        for (int index = 0; index < illustrations.Length; index++)
        {
            bool visible = index < heroIds.Length;
            pivots[index].parent.gameObject.SetActive(visible);
            illustrations[index].gameObject.SetActive(visible);
            Vector3 offset = heroIds.Length == 3 || index >= shortPoolOffsets.Length
                ? Vector3.zero : (Vector3)shortPoolOffsets[index];
            pivots[index].parent.localPosition = cardPositions[index] + offset;
            var picture = illustrations[index].rectTransform;
            picture.localPosition = portraitPositions[index] + offset;
            if (visible)
            {
                var size = revealSizes[Array.IndexOf(portraitIds, heroIds[index])];
                picture.sizeDelta = size;
                picture.localPosition += Vector3.up * (size.y * .5f);
            }
        }

        if (!mainQualityIdentities.SequenceEqual(candidates))
            RefreshMainQuality(candidates);

        mainQualityScreen.enabled = mainQualitySurface && mainQualityStage;
    }

    /// <summary>Starts one source sequence for a previously saved result.</summary>
    /// <param name="heroId">Actual committed hero identity.</param>
    /// <param name="useDiamond">Whether the actual continuation button was used.</param>
    public void Play(int heroId, bool useDiamond)
    {
        if (sequence != null)
            return;

        int target = Array.IndexOf(heroIds, heroId);
        if (target < 0)
            throw new InvalidOperationException("Saved recruitment result is absent from the original candidate pool.");

        CreateStage();
        mainQualityScreen.enabled = false;
        experienceScale = experienceTarget.localScale;
        experienceFlight = StartCoroutine(FlyExperience(useDiamond));
        sequence = StartCoroutine(Reveal(target));
    }

    /// <summary>Skips presentation only, preserving the paid result and its acknowledgement.</summary>
    public void Skip()
    {
        if (sequence == null)
            return;

        StopCoroutine(sequence);
        sequence = null;
        ReleaseExperience();
        ReleaseStage();
        owner.CompleteCalling();
    }

    /// <summary>Releases presentation if the page is closed or the session ends.</summary>
    private void OnDisable()
    {
        if (sequence != null)
            StopCoroutine(sequence);

        sequence = null;
        ReleaseExperience();
        ReleaseStage();
        ReleaseMainQuality();
    }

    /// <summary>Retains the original effect proportions across actual GameView size changes.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (!mainQualityStage || !mainQualitySurface)
            return;

        var rectangle = mainQualityScreen.rectTransform.rect;
        int height = Mathf.RoundToInt(1080 * rectangle.height / rectangle.width);
        if (mainQualitySurface.height != height)
            RefreshMainQuality(mainQualityIdentities);
    }

    /// <summary>Rebuilds only the original quality presentation after actual candidate identities change.</summary>
    /// <param name="candidates">Actual stable candidate identities.</param>
    private void RefreshMainQuality(int[] candidates)
    {
        ReleaseMainQuality();
        mainQualityIdentities = (int[])candidates.Clone();
        Canvas.ForceUpdateCanvases();
        var rectangle = mainQualityScreen.rectTransform.rect;
        mainQualityStage = new GameObject("RecruitmentQualityStage");
        mainQualityStage.transform.position = new Vector3(15000, 15000, 15000);
        mainQualitySurface = new RenderTexture(1080,
            Mathf.RoundToInt(1080 * rectangle.height / rectangle.width), 24, RenderTextureFormat.ARGB32);
        mainQualitySurface.Create();
        CreateCamera(mainQualitySurface, rectangle.height, 30, mainQualityStage);
        mainQualityScreen.texture = mainQualitySurface;
        for (int index = 0; index < candidates.Length; index++)
        {
            int quality = Config.Excel.heroGrowthConfig[candidates[index]].Quality;
            PlacePrefab(qualityPrefabs[quality], mainQualityMounts[index], mainQualityStage,
                mainQualityScreen, 30);
        }

        mainQualityScreen.enabled = sequence == null;
    }

    /// <summary>Releases all main-card quality resources with the actual page owner.</summary>
    private void ReleaseMainQuality()
    {
        mainQualityScreen.enabled = false;
        mainQualityScreen.texture = null;
        ReleaseCameraStage(mainQualityStage);
        if (mainQualitySurface)
        {
            mainQualitySurface.Release();
            Destroy(mainQualitySurface);
        }

        mainQualityStage = null;
        mainQualitySurface = null;
        mainQualityIdentities = Array.Empty<int>();
    }

    /// <summary>Replays the original five-icon scatter, flight and level-label pulse.</summary>
    /// <param name="useDiamond">Actual accepted button source.</param>
    /// <returns>The visible-page owned flight.</returns>
    private IEnumerator FlyExperience(bool useDiamond)
    {
        Vector3 origin = experienceSources[useDiamond ? 1 : 0].position;
        Vector3 destination = experienceTarget.position;
        var scattered = new Vector3[experienceParticles.Length];
        for (int index = 0; index < experienceParticles.Length; index++)
        {
            var particle = experienceParticles[index];
            particle.gameObject.SetActive(true);
            particle.rectTransform.position = origin;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 150;
            scattered[index] = origin + particle.canvas.transform.TransformVector(offset);
        }

        float elapsed = 0;
        while (elapsed < .8f)
        {
            elapsed += Time.unscaledDeltaTime;
            for (int index = 0; index < experienceParticles.Length; index++)
            {
                float progress = elapsed < .3f ? Mathf.Clamp01(elapsed / .3f)
                    : Mathf.Clamp01((elapsed - .3f) / .5f);
                experienceParticles[index].rectTransform.position = elapsed < .3f
                    ? Vector3.Lerp(origin, scattered[index], 1 - (1 - progress) * (1 - progress))
                    : Vector3.Lerp(scattered[index], destination, progress * progress);
            }

            yield return null;
        }

        foreach (var particle in experienceParticles)
            particle.gameObject.SetActive(false);

        elapsed = 0;
        while (elapsed < .16f)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = elapsed < .08f ? elapsed / .08f : 1 - (elapsed - .08f) / .08f;
            experienceTarget.localScale = experienceScale * (1 + .2f * Mathf.Clamp01(amount));

            yield return null;
        }

        experienceTarget.localScale = experienceScale;
        experienceFlight = null;
    }

    /// <summary>Clears only the owned experience presentation when hidden, skipped or interrupted.</summary>
    private void ReleaseExperience()
    {
        if (experienceFlight != null)
            StopCoroutine(experienceFlight);

        experienceFlight = null;
        if (experienceTarget && experienceScale != Vector3.zero)
            experienceTarget.localScale = experienceScale;

        foreach (var particle in experienceParticles)
            particle.gameObject.SetActive(false);
    }

    /// <summary>Replays original acceleration, deceleration and result-light holds.</summary>
    /// <param name="target">Actual source pool index of the saved result.</param>
    /// <returns>The page-owned presentation sequence.</returns>
    private IEnumerator Reveal(int target)
    {
        for (int index = 0; index < heroIds.Length; index++)
            qualityEffects.Add(PlacePrefab(qualityPrefabs[Config.Excel.heroGrowthConfig[heroIds[index]].Quality],
                qualities[index], stage, screen, 30));

        light = Place(0, null);

        yield return new WaitForSecondsRealtime(2);

        ReplaceLight(1, null);
        int fastSteps = 6 * heroIds.Length;
        for (int step = 0; step < fastSteps; step++)
        {
            float progress = 1 - Mathf.Pow(1 - (float)step / fastSteps, 5);
            float duration = .6f * Mathf.Lerp(1, .12f, progress);
            if (step > 0)
                yield return new WaitForSecondsRealtime(duration);

            Select(step % heroIds.Length);
        }

        int slowSteps = heroIds.Length + target;
        for (int step = 0; step <= slowSteps; step++)
        {
            float progress = (float)step / slowSteps;

            yield return new WaitForSecondsRealtime(Mathf.Lerp(.6f * .12f, .6f * 1.8f, progress * progress));

            Select(step % heroIds.Length);
        }

        yield return new WaitForSecondsRealtime(1);

        ReplaceLight(2, pivots[target]);

        yield return new WaitForSecondsRealtime(1);

        Destroy(qualityEffects[target]);
        PlacePrefab(selectedPrefabs[Config.Excel.heroGrowthConfig[heroIds[target]].Quality],
            qualities[target], stage, screen, 30);
        Place(3, bottoms[target]);

        yield return new WaitForSecondsRealtime(3);

        sequence = null;
        ReleaseStage();
        owner.CompleteCalling();
    }

    /// <summary>Applies the original gray controller and moves only its selected light.</summary>
    /// <param name="index">Original ordered candidate index.</param>
    private void Select(int index)
    {
        for (int candidate = 0; candidate < heroIds.Length; candidate++)
        {
            Color color = candidate == index ? Color.white : new Color32(125, 125, 125, 255);
            illustrations[candidate].color = color;
            backings[candidate].color = color;
        }

        light.transform.localPosition = Position(pivots[index]);
    }

    /// <summary>Replaces the native effect at the original moving light graph.</summary>
    /// <param name="index">Recovered effect identity in the explicit authored array.</param>
    /// <param name="mount">Original graph position, or the source page center.</param>
    private void ReplaceLight(int index, RectTransform mount)
    {
        Destroy(light);
        light = Place(index, mount);
    }

    /// <summary>Instantiates recovered independent effects with the existing isolated render mechanism.</summary>
    /// <param name="index">Recovered effect identity in the explicit authored array.</param>
    /// <param name="mount">Original graph position, or the source page center.</param>
    /// <returns>The presentation instance owned by this stage.</returns>
    private GameObject Place(int index, RectTransform mount)
    {
        return PlacePrefab(prefabs[index], mount, stage, screen, index >= 4 ? 30 : 31);
    }

    /// <summary>Places one actually selected original effect on its owned transparent surface.</summary>
    /// <param name="prefab">Original effect matching the actual quality or common source action.</param>
    /// <param name="mount">Original UI graph position.</param>
    /// <param name="parent">Owned isolated effect stage.</param>
    /// <param name="display">Actual original UI surface.</param>
    /// <param name="layer">Existing transparent presentation layer.</param>
    /// <returns>Actual native effect instance.</returns>
    private GameObject PlacePrefab(GameObject prefab, RectTransform mount, GameObject parent,
        RawImage display, int layer)
    {
        var effect = Instantiate(prefab, parent.transform);
        Vector3 position = mount ? display.rectTransform.InverseTransformPoint(mount.position) : Vector3.zero;
        effect.transform.localPosition = new Vector3(position.x / pixelsPerUnit, position.y / pixelsPerUnit, 0);
        foreach (var child in effect.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;

        foreach (var particles in effect.GetComponentsInChildren<ParticleSystem>())
            particles.Play(false);

        return effect;
    }

    /// <summary>Converts explicit native UI mounts into the isolated source world scale.</summary>
    /// <param name="mount">Original graph position, or the source page center.</param>
    /// <returns>The corresponding effect-stage position.</returns>
    private Vector3 Position(RectTransform mount)
    {
        if (!mount)
            return Vector3.zero;

        Vector3 local = screen.rectTransform.InverseTransformPoint(mount.position);

        return new Vector3(local.x / pixelsPerUnit, local.y / pixelsPerUnit, 0);
    }

    /// <summary>Creates a transparent source effect surface without changing the town camera.</summary>
    private void CreateStage()
    {
        screen.enabled = false;
        backScreen.enabled = false;
        Canvas.ForceUpdateCanvases();
        var rectangle = screen.rectTransform.rect;
        stage = new GameObject(nameof(RecruitCallingView));
        stage.transform.position = new Vector3(14000, 14000, 14000);
        surface = new RenderTexture(1080, Mathf.RoundToInt(1080 * rectangle.height / rectangle.width),
            24, RenderTextureFormat.ARGB32);
        surface.Create();
        backSurface = new RenderTexture(surface.width, surface.height, 24, RenderTextureFormat.ARGB32);
        backSurface.Create();
        CreateCamera(surface, rectangle.height, 31, stage);
        CreateCamera(backSurface, rectangle.height, 30, stage);
        screen.texture = surface;
        backScreen.texture = backSurface;
        screen.enabled = true;
        backScreen.enabled = true;
    }

    /// <summary>Frames one original display layer with the same source world-to-pixel mapping.</summary>
    /// <param name="target">Owned transparent display surface.</param>
    /// <param name="height">Actual safe page height in design pixels.</param>
    /// <param name="layer">Isolated native effect layer.</param>
    /// <param name="parent">Actual isolated stage owned by this page.</param>
    private void CreateCamera(RenderTexture target, float height, int layer, GameObject parent)
    {
        var cameraObject = new GameObject(nameof(Camera));
        cameraObject.transform.SetParent(parent.transform, false);
        cameraObject.transform.localPosition = new Vector3(0, 0, -50);
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = height / (2 * pixelsPerUnit);
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100;
        camera.cullingMask = 1 << layer;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        camera.targetTexture = target;
        camera.Render();
    }

    /// <summary>Stops owned cameras before their render targets can be released.</summary>
    /// <param name="owned">Only the isolated stage created by this visible page.</param>
    private void ReleaseCameraStage(GameObject owned)
    {
        if (!owned)
            return;

        foreach (var camera in owned.GetComponentsInChildren<Camera>(true))
        {
            camera.enabled = false;
            camera.targetTexture = null;
        }

        owned.SetActive(false);
        Destroy(owned);
    }

    /// <summary>Releases all native effects, camera and render target owned by this page.</summary>
    private void ReleaseStage()
    {
        screen.enabled = false;
        backScreen.enabled = false;
        screen.texture = null;
        backScreen.texture = null;
        ReleaseCameraStage(stage);

        if (surface)
        {
            surface.Release();
            Destroy(surface);
        }

        if (backSurface)
        {
            backSurface.Release();
            Destroy(backSurface);
        }

        stage = null;
        surface = null;
        backSurface = null;
        light = null;
        qualityEffects.Clear();
    }
}
