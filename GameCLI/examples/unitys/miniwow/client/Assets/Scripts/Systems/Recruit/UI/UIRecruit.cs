using System.Collections;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>Acknowledges an original conversation line.</summary>
public sealed class ReqRecruitContinue : UIRequestEvent
{
    /// <summary>Whether the original skip control ends the current conversation.</summary>
    public bool skip
    { get; set; }
}

/// <summary>Closes the recruitment conversation.</summary>
public sealed class ReqRecruitClose : UIRequestEvent { }

/// <summary>Reports actual completion of the original recruitment video.</summary>
public sealed class ReqRecruitMovieFinished : UIRequestEvent { }

/// <summary>Acknowledges only the displayed committed activation reward.</summary>
public sealed class ReqRecruitCloseHeroReward : UIRequestEvent
{
    /// <summary>Task owning the displayed receipt.</summary>
    public int taskId { get; set; }

    /// <summary>Original activation item in the displayed receipt.</summary>
    public int itemId { get; set; }

    /// <summary>Stable paid-call presentation identity, or empty for an original task reward.</summary>
    public string callReceipt { get; set; } = string.Empty;
}

/// <summary>Projects dialogue and plays the recovered recruitment video.</summary>
[Config("Assets/Data/Widgets/Recruit/UIRecruit.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIRecruit : UIWidget<VMRecruit>
{
    /// <summary>Illustration bound to an original conversation row, independent of its speaker.</summary>
    [System.Serializable]
    private sealed class Illustration
    {
        /// <summary>Stable source row that displays this illustration.</summary>
        [SerializeField]
        private int lineId;

        /// <summary>Native image with the recovered Guide sprite.</summary>
        [SerializeField]
        private Image image;

        /// <summary>Hides the previous illustration when the displayed line changes.</summary>
        /// <param name="id">Current conversation row, or zero when leaving dialogue.</param>
        public void Display(int id)
        {
            image.gameObject.SetActive(id == lineId);
        }
    }

    /// <summary>Optional original illustrations in the conversation panel.</summary>
    [SerializeField]
    private Illustration[] illustrations = System.Array.Empty<Illustration>();

    /// <summary>Earliest accepted next or skip input after opening the group.</summary>
    private float inputAt;

    /// <summary>Authored decoder with the original video clip.</summary>
    [SerializeField]
    private VideoPlayer movie;

    /// <summary>Authored movie surface.</summary>
    [SerializeField]
    private RawImage screen;

    /// <summary>Original next-line indicator, shown after text finishes.</summary>
    [SerializeField]
    private GameObject arrow;

    /// <summary>Original skip control, hidden while the movie blocks conversation input.</summary>
    [SerializeField]
    private GameObject skipButton;

    /// <summary>Portrait whose side follows the original dialogue direction.</summary>
    [SerializeField]
    private RectTransform portrait;

    /// <summary>Original global conversation character interval.</summary>
    [SerializeField]
    private float characterInterval;

    /// <summary>Owned text reveal operation.</summary>
    private Coroutine typing;

    /// <summary>Full localized text for the current visible line.</summary>
    private string fullText;

    /// <summary>Stops decoder callbacks before presentation is destroyed.</summary>
    public override void Deactive()
    {
        StopTyping();
        fullText = null;
        StopMovie();

        base.Deactive();
    }

    /// <summary>Releases owned video output when unbound.</summary>
    /// <param name="model">Released view model.</param>
    public override void Unref(VM model)
    {
        StopTyping();
        StopMovie();

        base.Unref(model);
    }

    /// <summary>Displays a configured original conversation row.</summary>
    /// <param name="row">Current original line.</param>
    public void Invalidate(Config.RecruitDialogue row)
    {
        StopTyping();
        if (fullText == null)
            inputAt = Time.unscaledTime + 0.3f;

        vm.DialogueVisible = true;
        vm.MovieVisible = false;
        vm.RetryVisible = false;
        vm.Speaker = CommonText.Get(row.SpeakerTextID);
        fullText = CommonText.Get(row.ContentTextID);
        vm.Dialogue = string.Empty;
        vm.Portrait = WidgetSpritePath.Resolve(row.PortraitPath);
        bool left = row.Direction == 0;
        portrait.anchoredPosition = left ? new Vector2(247.5f, 751.5f) : new Vector2(822f, 753f);
        portrait.localScale = new Vector3(left ? 1f : -1f, 1f, 1f);
        foreach (var illustration in illustrations)
            illustration.Display(row.ID);

        arrow.SetActive(false);
        skipButton.SetActive(true);
        typing = StartCoroutine(RevealText());
    }

    /// <summary>Displays a rejected whistle operation without completing anything.</summary>
    public void ShowFailure()
    {
        StopTyping();
        foreach (var illustration in illustrations)
            illustration.Display(0);

        fullText = CommonText.Get(Config.Excel.TEXT_RECRUIT_MISSING);
        vm.Dialogue = fullText;
        arrow.SetActive(true);
    }

    /// <summary>Plays or retries the paid recruitment movie.</summary>
    public void PlayMovie()
    {
        StopTyping();
        StopMovie();
        skipButton.SetActive(false);
        vm.DialogueVisible = false;
        vm.MovieVisible = true;
        vm.RetryVisible = false;
        movie.loopPointReached += OnMovieFinished;
        movie.errorReceived += OnMovieError;
        movie.prepareCompleted += OnPrepared;
        movie.Prepare();
    }

    /// <summary>Installs explicit UI intentions.</summary>
    /// <returns>Whether bindings succeeded.</returns>
    protected override bool Bind()
    {
        vm.ContinueClick = OnContinueClick;
        vm.CloseClick = OnSkipClick;
        vm.RetryClick = OnRetry;

        return true;
    }

    /// <summary>Reveals text at the original configured interval.</summary>
    /// <returns>The page-owned presentation operation.</returns>
    private IEnumerator RevealText()
    {
        yield return ConversationReveal.Play(fullText, characterInterval, text => vm.Dialogue = text);

        arrow.SetActive(true);
        typing = null;
    }

    /// <summary>Stops only the page's active text reveal.</summary>
    private void StopTyping()
    {
        if (typing != null)
            StopCoroutine(typing);

        typing = null;
    }

    /// <summary>Completes the current reveal before advancing to another line.</summary>
    /// <param name="button">Clicked dialogue surface.</param>
    /// <returns>Whether this click was handled.</returns>
    private bool OnContinueClick(Button button)
    {
        if (Time.unscaledTime < inputAt || !vm.DialogueVisible)
            return false;

        if (typing != null)
        {
            StopTyping();
            vm.Dialogue = fullText;
            arrow.SetActive(true);

            return true;
        }

        return Send<ReqRecruitContinue>(button);
    }

    /// <summary>Ends this conversation through its existing business completion path.</summary>
    /// <param name="button">Original skip control.</param>
    /// <returns>Whether the intention was sent.</returns>
    private bool OnSkipClick(Button button)
    {
        if (Time.unscaledTime < inputAt || !vm.DialogueVisible)
            return false;

        return Send(new ReqRecruitContinue { skip = true });
    }

    /// <summary>Reports actual playback completion.</summary>
    /// <param name="player">Decoder that reached its final frame.</param>
    private void OnMovieFinished(VideoPlayer player)
    {
        Post(new ReqRecruitMovieFinished());
    }

    /// <summary>Starts playback only after the original clip is decoded.</summary>
    /// <param name="player">Prepared decoder.</param>
    private void OnPrepared(VideoPlayer player)
    {
        screen.texture = player.texture;
        player.Play();
    }

    /// <summary>Retries only playback of the already paid movie.</summary>
    /// <param name="button">Actual retry control.</param>
    /// <returns>Whether the explicit click was accepted.</returns>
    private bool OnRetry(Button button)
    {
        PlayMovie();

        return true;
    }

    /// <summary>Allows explicit retry while preserving the paid operation.</summary>
    /// <param name="player">Failed decoder.</param>
    /// <param name="error">Decoder error.</param>
    private void OnMovieError(VideoPlayer player, string error)
    {
        Debug.LogError(error);
        vm.RetryVisible = true;
    }

    /// <summary>Releases decoder callbacks and its owned texture.</summary>
    private void StopMovie()
    {
        movie.loopPointReached -= OnMovieFinished;
        movie.errorReceived -= OnMovieError;
        movie.prepareCompleted -= OnPrepared;
        movie.Stop();
        screen.texture = null;
    }
}
