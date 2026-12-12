using System.Linq;
using System;
using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Spine animation names used by battle deployment and passage presentation.</summary>
public static class BattlePassageAnimationNames
{
    /// <summary>Running clip.</summary>
    public const string run = "run";

    /// <summary>Resting clip.</summary>
    public const string idle = "idle";

    /// <summary>Portal conjuring lead-in.</summary>
    public const string skillStart = "skill_start";

    /// <summary>Portal conjuring loop.</summary>
    public const string skill = "skill";

    /// <summary>Original departure jump.</summary>
    public const string jump = "jump";

    /// <summary>Boss announcement clip.</summary>
    public const string animation = "animation";
}

/// <summary>Coordinates camp, live-room and accepted-result stages and owns their screen transitions.</summary>
public sealed class BattlePassageView : MonoBehaviour
{

    /// <summary>Camp party and portal departure presentation.</summary>
    [SerializeField]
    private BattleGatheringView gathering;

    /// <summary>Three-lane overlays with their independent UI clocks.</summary>
    [SerializeField]
    private BattleFightHud fightHud;

    /// <summary>Accepted settlement and task-ribbon presentation.</summary>
    [SerializeField]
    private BattleOutcomeView outcomeView;

    /// <summary>Borrowed camp projection used only by the screen-focus transition.</summary>
    private BattleGatheringSceneAvailable gatheringScene;

    /// <summary>Iris template for this battle presentation.</summary>
    [SerializeField]
    private Material irisTemplate;

    /// <summary>Iris for this battle presentation.</summary>
    [SerializeField]
    private Image iris;

    /// <summary>Original scene-loading black overlay, linearly revealed after battle rooms are ready.</summary>
    [SerializeField]
    private Image entryLoadingFade;

    /// <summary>Recorded reference loading interval replacing unavailable original network and asset latency.</summary>
    [SerializeField]
    private float entryLoadingHold;

    /// <summary>Loading for this battle presentation.</summary>
    [SerializeField]
    private GameObject loading;

    /// <summary>Loading label for this battle presentation.</summary>
    [SerializeField]
    private Text loadingLabel;

    /// <summary>Iris material for this battle presentation.</summary>
    private Material irisMaterial;

    /// <summary>Source ScreenFocus progress, advanced only after its sequential opening.</summary>
    private float irisProgress;

    /// <summary>Native background shown before the loading artwork appears.</summary>
    [SerializeField]
    private GameObject loadingBlack;

    /// <summary>Actual loading illustration.</summary>
    [SerializeField]
    private GameObject loadingArt;

    /// <summary>Elapsed return transition time.</summary>
    private float loadingTime;

    /// <summary>Connects result navigation to the owner widget's typed request sender.</summary>
    /// <param name="request">Runtime navigation intent.</param>
    internal void BindResultNavigation(Action<BattleResultDestination> request)
    {
        outcomeView.BindNavigation(request);
    }

    /// <summary>Fits the original fixed-result actions to the current safe viewport.</summary>
    /// <param name="safe">Owning fight-widget safe rectangle.</param>
    /// <param name="root">Actual owning fight-widget transform.</param>
    internal void FitResultControls(Rect safe, Transform root)
    {
        outcomeView.FitControls(safe, root);
    }

    /// <summary>Creates the concrete stage presentations for one frozen party.</summary>
    /// <param name="models">Models in frozen visible member order.</param>
    /// <param name="report">Frozen report shared read-only by the stage views.</param>
    /// <param name="cancel">Current runtime cancellation callback.</param>
    /// <param name="onReady">Actual camp arrival callback.</param>
    /// <param name="scene">Borrowed camp projection.</param>
    /// <param name="swap">Widget-owned exchange intention bridge.</param>
    internal void Assemble(SkeletonDataAsset[] models, FightReport report, Action cancel, Action onReady,
        BattleGatheringSceneAvailable scene, Action<int> swap)
    {
        gatheringScene = scene;
        loading.SetActive(false);
        iris.gameObject.SetActive(false);
        entryLoadingFade.gameObject.SetActive(false);
        irisMaterial = new Material(irisTemplate);
        iris.material = irisMaterial;
        gathering.BindActions(swap, BeginScreenFocus, entryLoadingHold);
        gathering.Assemble(models, report, cancel, onReady, scene);
        fightHud.Initialize(report);
        outcomeView.Initialize(report, gathering.CaptureProfessionNames());
    }

    /// <summary>Advances camp movement and the original screen-focus transition on the same frame delta.</summary>
    /// <param name="delta">Original presentation frame delta.</param>
    /// <returns>Whether the sequential departure and loading hold have finished.</returns>
    internal bool TickGather(float delta)
    {
        bool finished = gathering.TickGather(delta);
        if (iris.gameObject.activeSelf)
        {
            irisProgress = Mathf.Clamp01(irisProgress + delta);
            Vector3 focus = gatheringScene.camera.WorldToScreenPoint(gatheringScene.screenFocus);
            irisMaterial.SetVector("focusPos", focus);
            irisMaterial.SetFloat("progress", irisProgress);
        }

        return finished;
    }

    /// <summary>Moves the page to live rooms only after they have actually been created.</summary>
    internal void EnterBattle()
    {
        gathering.Hide();
        iris.gameObject.SetActive(false);
        fightHud.Show();
        StartCoroutine(RevealLoadedBattle());
    }

    /// <summary>Keeps unsupported configured stages at the existing assembly-only boundary.</summary>
    internal void LimitToAssembly()
    {
        gathering.LimitToAssembly();
    }

    /// <summary>Queries the camp's actual ready and departure state.</summary>
    /// <returns>Whether this actual party can still be edited.</returns>
    internal bool CanEditDeployment()
    {
        return gathering.CanEditDeployment();
    }

    /// <summary>Projects an accepted same-attempt exchange to each concrete stage.</summary>
    /// <param name="previous">Original same-attempt party.</param>
    /// <param name="next">Accepted replacement report.</param>
    /// <param name="remaining">Existing action budget.</param>
    internal void ChangeDeployment(FightReport previous, FightReport next, int remaining)
    {
        gathering.ChangeDeployment(previous, next, remaining);
        fightHud.BindParty(next);
        outcomeView.BindParty(next);
    }

    /// <summary>Displays only the result already accepted by the settlement owner.</summary>
    /// <param name="report">Accepted settlement report.</param>
    /// <param name="task">Actual current task.</param>
    internal void ShowOutcome(FightReport report, TaskEntity task)
    {
        fightHud.Hide();
        outcomeView.ShowOutcome(report, task);
    }

    /// <summary>Advances the accepted-result ribbon on its existing independent clock.</summary>
    /// <param name="delta">Presentation delta.</param>
    internal void TickOutcome(float delta)
    {
        outcomeView.TickOutcome(delta);
    }

    /// <summary>Projects a real lane result into the HUD and later settlement ribbon.</summary>
    /// <param name="index">Visible route index.</param>
    /// <param name="won">Actual frozen result.</param>
    internal void EndRoute(int index, bool won)
    {
        fightHud.EndRoute(index, won);
        outcomeView.EndRoute(index, won);
    }

    /// <summary>Retires coroutines, native appearances and stage listeners before the page closes.</summary>
    internal void Close()
    {
        StopAllCoroutines();
        if (gathering)
            gathering.Close();
        if (fightHud)
            fightHud.Close();
        if (outcomeView)
            outcomeView.Close();
        if (irisMaterial)
            Destroy(irisMaterial);
        irisMaterial = null;
        gatheringScene = null;
    }

    /// <summary>Shows the loading artwork while leaving the battlefield.</summary>
    internal void ReturnToTown()
    {
        outcomeView.Hide();
        loading.SetActive(true);
        loadingLabel.text = CommonText.Get(Config.Excel.TEXT_FIGHT_RETURN_LOAD);
        loadingTime = 0;
        loadingBlack.SetActive(true);
        loadingArt.SetActive(false);
    }

    /// <summary>Shows the loading art after its initial black interval.</summary>
    /// <param name="delta">Elapsed return time.</param>
    internal void TickReturn(float delta)
    {
        loadingTime += delta;
        loadingArt.SetActive(loadingTime >= .3f);
    }

    /// <summary>Keeps each original announcement, Boss meter and outcome in its displayed room.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="surface">Actual camera strip owned by the fight widget.</param>
    internal void FitBattleLane(int index, RectTransform surface)
    {
        fightHud.FitBattleLane(index, surface);
    }

    /// <summary>Places the original detail control wholly inside the real safe viewport.</summary>
    /// <param name="safe">Safe rectangle in the full-screen widget coordinate space.</param>
    internal void FitBattleControls(Rect safe)
    {
        fightHud.FitBattleControls(safe);
    }

    /// <summary>Starts the original Boss UI notification in the same frame as encounter selection.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="boss">Whether this source encounter supplies a Boss announcement.</param>
    internal void BeginEncounter(int index, bool boss)
    {
        fightHud.BeginEncounter(index, boss);
    }

    /// <summary>Receives original Boss attachment and attribute changes synchronously from the current lane.</summary>
    /// <param name="index">Visible lane index.</param>
    /// <param name="current">Authoritative consumed health.</param>
    /// <param name="maximum">Frozen report ceiling.</param>
    /// <param name="attaching">Whether this is the source initial Boss binding.</param>
    internal void UpdateBossHealth(int index, int current, int maximum, bool attaching)
    {
        fightHud.UpdateBossHealth(index, current, maximum, attaching);
    }

    /// <summary>Retires the page-owned Boss UI tweens before deferred scene or widget destruction.</summary>
    internal void StopBossHealth()
    {
        fightHud.StopBossHealth();
    }

    /// <summary>Samples source notifications on their original independent UI clock.</summary>
    /// <param name="i">Visible lane index.</param>
    /// <param name="room">Live room for this lane.</param>
    /// <param name="elapsed">Elapsed UI time independent of the lane playback multiplier.</param>
    internal void UpdateRoom(int i, BattleLaneView room, float elapsed)
    {
        fightHud.UpdateRoom(i, room, elapsed);
    }

    /// <summary>Releases stage ownership if the page is externally destroyed.</summary>
    private void OnDestroy()
    {
        Close();
    }

    /// <summary>Starts the original two-frame ScreenFocus continuation.</summary>
    private void BeginScreenFocus()
    {
        StartCoroutine(OpenScreenFocus());
    }

    /// <summary>Preserves first-open view and cached-package queue boundaries without delaying departure's wait.</summary>
    /// <returns>The two source Update continuations before ScreenFocus starts its own timer.</returns>
    private IEnumerator OpenScreenFocus()
    {
        // UIManager.ShowViewAwait first resumes its view mutex, then LoadPackage resumes its package mutex.
        yield return null;
        yield return null;
        irisProgress = 0;
        irisMaterial.SetFloat("progress", 0);
        iris.gameObject.SetActive(true);
    }

    /// <summary>Ports UILoadingFadeOutView.FadeOut(1) after the actual local rooms become ready.</summary>
    /// <returns>Frame continuations for the original linear one-second fade.</returns>
    private IEnumerator RevealLoadedBattle()
    {
        entryLoadingFade.color = Color.black;
        entryLoadingFade.gameObject.SetActive(true);
        float remaining = 1f;
        while (remaining >= 0)
        {
            yield return null;
            remaining -= Time.deltaTime;
            entryLoadingFade.color = new Color(0, 0, 0, Mathf.Clamp01(remaining));
        }
        entryLoadingFade.gameObject.SetActive(false);
    }

}
