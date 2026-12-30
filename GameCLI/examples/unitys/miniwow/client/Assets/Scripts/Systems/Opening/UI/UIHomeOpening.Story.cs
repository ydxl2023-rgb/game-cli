using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation steps between rescuing the hero and revealing the restored camp.</summary>
public enum HomeStoryStep
{
    /// <summary>The rescued hero speaks before recruitment.</summary>
    RescuedDialogue,
    /// <summary>The world recruitment control awaits input.</summary>
    RecruitButton,
    /// <summary>The obtained hero presentation is playing.</summary>
    Receive,
    /// <summary>The priest explains the damaged hospital.</summary>
    AfterDialogue,
    /// <summary>The original black narration is playing.</summary>
    Narration,
    /// <summary>The camp entry presentation has ended.</summary>
    Finished
}

/// <summary>Original rescued-hero dialogue, recruitment display and camp transition.</summary>
public sealed partial class UIHomeOpening
{
    /// <summary>World-following original gold recruitment control.</summary>
    [SerializeField]
    private RectTransform recruitButton;

    /// <summary>Original summon background, hero Spine and native effect.</summary>
    [SerializeField]
    private GameObject recruitPresentation;

    /// <summary>Localized original obtained-hero labels in authored order.</summary>
    [SerializeField]
    private Text[] recruitTexts;

    /// <summary>Common text identities matching the authored labels.</summary>
    [SerializeField]
    private int[] recruitTextIds;

    /// <summary>Full-screen black transition background.</summary>
    [SerializeField]
    private Image narrationBackground;

    /// <summary>Localized original retirement-pay narration.</summary>
    [SerializeField]
    private Text narrationText;

    /// <summary>Current visual step; authoritative recruitment remains in the village entity.</summary>
    private HomeStoryStep storyStep;

    /// <summary>Owned summon or narration playback.</summary>
    private Coroutine storyPlayback;

    /// <summary>Refreshes recruitment without repeating an already shown dialogue.</summary>
    /// <param name="village">Authoritative ownership and acknowledgment.</param>
    private void ShowRecruitment(HomeVillageEntity village)
    {
        vm.ObjectiveVisible = false;
        vm.RescueVisible = false;
        vm.ClaimVisible = false;
        if (village.initialRecruitmentComplete)
        {
            vm.DialogueVisible = false;
            recruitButton.gameObject.SetActive(false);

            return;
        }

        if (village.awaitingRecruitmentConfirmation && storyStep < HomeStoryStep.Receive)
        {
            storyStep = HomeStoryStep.Receive;
            ShowReceivedHero();
        }

        vm.DialogueVisible = storyStep == HomeStoryStep.RescuedDialogue || storyStep == HomeStoryStep.AfterDialogue;
        recruitButton.gameObject.SetActive(storyStep == HomeStoryStep.RecruitButton);
        if (storyStep == HomeStoryStep.RescuedDialogue)
        {
            vm.Speaker = CommonText.Get(openingData.configuration.RescuedNameTextID);
            portrait.sprite = garen;
            ShowDialogue(CommonText.Get(openingData.configuration.RescuedDialogueTextID));
        }
    }

    /// <summary>Advances only the current presentation boundary.</summary>
    /// <param name="button">Authored continue control.</param>
    /// <returns>Whether the visual step accepted the click.</returns>
    private bool OnStoryContinue(Button button)
    {
        if (storyStep == HomeStoryStep.RescuedDialogue)
        {
            storyStep = HomeStoryStep.RecruitButton;
            vm.DialogueVisible = false;
            recruitButton.gameObject.SetActive(true);

            return true;
        }

        if (storyStep == HomeStoryStep.AfterDialogue)
        {
            storyStep = HomeStoryStep.Narration;
            vm.DialogueVisible = false;
            storyPlayback = StartCoroutine(ShowCampNarration());

            return true;
        }

        return false;
    }

    /// <summary>Requests the existing recruitment transaction from the gold world button.</summary>
    /// <param name="button">Original recruitment button.</param>
    /// <returns>Whether the intent was sent.</returns>
    private bool OnRecruitClick(Button button)
    {
        return Send<ReqHomeVillageAction>(button);
    }

    /// <summary>Shows the committed hero before the original priest follow-up.</summary>
    private void ShowReceivedHero()
    {
        vm.DialogueVisible = false;
        recruitButton.gameObject.SetActive(false);
        for (int index = 0; index < recruitTexts.Length; index++)
            recruitTexts[index].text = CommonText.Get(recruitTextIds[index]);

        recruitPresentation.SetActive(true);
    }

    /// <summary>Continues the original story when the obtained-hero page is closed.</summary>
    /// <param name="button">Authored full-page close control.</param>
    /// <returns>Whether the presentation was closed.</returns>
    private bool OnRecruitCloseClick(Button button)
    {
        return storyStep == HomeStoryStep.Receive && Send(new ReqHomeVillageAction { heroPageClosed = true });
    }

    /// <summary>Resumes the priest after the recruitment receipt, including a restart before narration.</summary>
    private void ShowRecruitmentFollowUp()
    {
        if (storyStep >= HomeStoryStep.Narration)
            return;

        recruitPresentation.SetActive(false);
        storyStep = HomeStoryStep.AfterDialogue;
        vm.DialogueVisible = true;
        vm.Speaker = CommonText.Get(Config.Excel.TEXT_OPENING_PRIEST);
        portrait.sprite = priest;
        ShowDialogue(CommonText.Get(openingData.configuration.AfterRecruitTextID));
    }

    /// <summary>Replays the original half-second fades and three-second narration.</summary>
    /// <returns>The owned transition.</returns>
    private IEnumerator ShowCampNarration()
    {
        narrationBackground.gameObject.SetActive(true);
        narrationText.text = CommonText.Get(openingData.configuration.NarrationTextID);
        float elapsed = 0f;
        bool covered = false;
        while (elapsed < 3f)
        {
            elapsed += Time.unscaledDeltaTime;
            float background = elapsed < 2.5f ? EaseFade(elapsed / 0.5f) : 1f - EaseFade((elapsed - 2.5f) / 0.5f);
            float text = elapsed < 2.5f ? EaseFade((elapsed - 0.5f) / 0.5f) : background;
            narrationBackground.color = new Color(0f, 0f, 0f, background);
            narrationText.color = new Color(227f / 255f, 215f / 255f, 182f / 255f, text);
            if (!covered && elapsed >= 1f)
            {
                covered = true;

                Send(new ReqHomeVillageAction { narrationCovered = true });
            }

            yield return null;
        }

        narrationBackground.gameObject.SetActive(false);
        storyStep = HomeStoryStep.Finished;
        storyPlayback = null;
        Send(new ReqHomeVillageAction { narrationFinished = true });
    }

    /// <summary>Evaluates the original quadratic-out alpha transition.</summary>
    /// <param name="value">Normalized transition time.</param>
    /// <returns>Clamped opacity.</returns>
    private static float EaseFade(float value)
    {
        float time = Mathf.Clamp01(value);

        return 1f - (1f - time) * (1f - time);
    }

    /// <summary>Releases only this page's transient story playback.</summary>
    private void StopStory()
    {
        if (storyPlayback != null)
            StopCoroutine(storyPlayback);

        storyPlayback = null;
        storyStep = HomeStoryStep.RescuedDialogue;
        recruitPresentation.SetActive(false);
        narrationBackground.gameObject.SetActive(false);
        recruitButton.gameObject.SetActive(false);
    }
}
