using System;
using System.Collections;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Displays the immutable map projection and animates committed moves.</summary>
[Config("Assets/Data/Widgets/ManorDungeon/UIManorDungeonMain.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed class UIManorDungeonMain : UIWidget<VMManorDungeonMain>
{
    /// <summary>Original common feedback strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Map cell buttons in original row order.</summary>
    [SerializeField]
    private Button[] grids;

    /// <summary>Backgrounds, node groups, highlights and worker layers.</summary>
    [SerializeField]
    private GameObject[] layers;

    /// <summary>Box, spring and trap idle and opening effects by cell.</summary>
    [SerializeField]
    private Image[] effects;

    /// <summary>Original MovieClip frames in playback order.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Rescuable worker masks.</summary>
    [SerializeField]
    private Image[] portraits;

    /// <summary>Worker and resource sprite catalog.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Native player track.</summary>
    [SerializeField]
    private SkeletonGraphic player;

    /// <summary>Map transition group.</summary>
    [SerializeField]
    private RectTransform wipe;

    /// <summary>Input shield during transitions.</summary>
    [SerializeField]
    private GameObject block;

    /// <summary>Action point bar fill.</summary>
    [SerializeField]
    private Image power;

    /// <summary>Stage and AP captions.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Drop feedback layer.</summary>
    [SerializeField]
    private CanvasGroup bubble;

    /// <summary>Item or AP image.</summary>
    [SerializeField]
    private Image icon;

    /// <summary>Signed delta.</summary>
    [SerializeField]
    private Text amount;

    /// <summary>Movement experience has its own bubble independent of the tile outcome.</summary>
    [SerializeField]
    private CanvasGroup experience;

    /// <summary>Original reserve experience icon.</summary>
    [SerializeField]
    private Image experienceIcon;

    /// <summary>Positive movement delta.</summary>
    [SerializeField]
    private Text experienceAmount;

    /// <summary>Scene currently being presented.</summary>
    private int scene;

    /// <summary>Last displayed location.</summary>
    private int position;

    /// <summary>Revision under the current hit targets.</summary>
    private long revision;

    /// <summary>Display a localized denial without changing the current page.</summary>
    /// <param name="message">Translated feedback.</param>
    public void ShowTip(string message)
    {
        notice.Show(message);
    }

    /// <summary>Stop callbacks before releasing the map.</summary>
    public override void Deactive()
    {
        StopAllCoroutines();
        foreach (var button in grids)
            button.onClick.RemoveAllListeners();

        base.Deactive();
    }

    /// <summary>Render a committed movement or change the floor at the mask midpoint.</summary>
    /// <param name="state">Owner's read-only projection.</param>
    public void Invalidate(MysticRealmSave state)
    {
        var run = state.run;
        if (scene != 0 && state.revision == revision)
            return;

        revision = state.revision;
        StopAllCoroutines();
        bubble.gameObject.SetActive(false);
        experience.gameObject.SetActive(false);
        block.SetActive(false);
        wipe.gameObject.SetActive(false);
        if (scene != 0 && scene != run.sceneId)
        {
            StartCoroutine(Transition(run));

            return;
        }

        Power(run);
        if (scene != 0 && position != run.curPos)
        {
            StartCoroutine(Move(run));

            return;
        }

        Display(run);
    }

    /// <summary>Show one resolved delta without consuming the node again.</summary>
    /// <param name="itemId">Resolved resource.</param>
    /// <param name="delta">Signed amount.</param>
    /// <param name="kind">First reveal after any required player confirmation.</param>
    public void ShowReward(int itemId, long delta, MysticNode kind)
    {
        icon.sprite = Art(Excel.mysticRealmItemConfig[itemId].SmallIcon);
        amount.text = string.Format(CommonText.Get(delta < 0 ?
            Excel.TEXT_MYSTIC_LOSS : Excel.TEXT_MYSTIC_REWARD), Math.Abs(delta));
        amount.color = delta < 0 ? Color.red : itemId == Excel.mysticRealmGlobalConfig[1].ApItemId
            ? new Color32(79, 236, 24, 255) : new Color32(254, 78, 241, 255);
        int clip = kind == MysticNode.Treasure ? 1 : kind == MysticNode.Spring ? 3 : 5;
        StartCoroutine(Play(effects[6 * position + clip], clip, true));
        StartCoroutine(ShowBubble(bubble, 102));
    }

    /// <summary>Set up fixed grid listeners and metadata controls.</summary>
    /// <returns>Whether the HUD was bound.</returns>
    protected override bool Bind()
    {
        vm.CloseBtnClick = button => Submit(MysticControl.CloseBtn);
        vm.TipsBtnClick = button => Submit(MysticControl.TipsBtn);
        vm.CheckResBtnClick = button => Submit(MysticControl.CheckResBtn);
        for (int i = 0; i < grids.Length; i++)
        {
            int index = i;
            grids[i].onClick.AddListener(() => Submit(MysticControl.Grids, index));
        }

        player.Initialize(false);

        return true;
    }

    /// <summary>Refresh the AP gauge when the move is acknowledged.</summary>
    /// <param name="run">Committed balance.</param>
    private void Power(MysticRun run)
    {
        int maximum = Excel.mysticRealmGlobalConfig[1].InitAp;
        power.fillAmount = (float)run.ap / maximum;
        labels[0].text = run.ap + "/" + maximum;
        string name = Excel.mysticRealmMainConfig[run.mainId].Name;
        labels[1].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_STAGE),
            int.TryParse(name, out int key) ? Excel.propLanguageById(key) : name, run.level);
    }

    /// <summary>Follow the original group track while changing the map only once.</summary>
    /// <param name="run">Incoming map.</param>
    /// <returns>Frame updates.</returns>
    private IEnumerator Transition(MysticRun run)
    {
        block.SetActive(true);
        wipe.gameObject.SetActive(true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 1.75f)
        {
            float t = (Time.unscaledTime - start) / 1.75f;
            float ease = t < .5f ? 2 * t * t : 1 - 2 * (1 - t) * (1 - t);
            wipe.anchoredPosition = Vector2.Lerp(new Vector2(1089, 7), new Vector2(-3835, 19), ease) * 1.5f;
            if (t >= .5f && scene != run.sceneId)
                Display(run);

            yield return null;
        }

        if (scene != run.sceneId)
            Display(run);

        wipe.gameObject.SetActive(false);
        block.SetActive(false);
    }

    /// <summary>Calculate the authored foot position relative to the grid center.</summary>
    /// <param name="index">Source tile index.</param>
    /// <returns>World coordinate in the canvas.</returns>
    private Vector3 Point(int index)
    {
        return grids[index].transform.TransformPoint(Vector3.down * (62.7f * 1.5f));
    }

    /// <summary>Animate the player along the accepted edge before opening any event.</summary>
    /// <param name="run">Acknowledged destination.</param>
    /// <returns>Frame updates.</returns>
    private IEnumerator Move(MysticRun run)
    {
        block.SetActive(true);
        for (int i = 0; i < grids.Length; i++)
        {
            layers[10 * i + 5].SetActive(false);
            layers[10 * i + 6].SetActive(false);
        }

        int direction = run.curPos % 5 - position % 5;
        var scale = player.transform.localScale;
        if (direction != 0)
            player.transform.localScale = new Vector3(Mathf.Sign(direction) * Mathf.Abs(scale.x), scale.y, scale.z);

        player.AnimationState.SetAnimation(0, ActorAnimationNames.run, true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < .25f)
        {
            player.transform.position = Vector3.Lerp(Point(position),
                Point(run.curPos), (Time.unscaledTime - start) * 4);
            yield return null;
        }

        Display(run);
        int amountEarned = run.cells[position].experience;
        if (amountEarned > 0)
        {
            int id = Excel.mysticRealmResourceConfig[Excel.mysticRealmSceneConfig[scene].ResourceId].EmptyItemId;
            experienceIcon.sprite = Art(Excel.mysticRealmItemConfig[id].SmallIcon);
            experienceAmount.text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_REWARD), amountEarned);
            StartCoroutine(ShowBubble(experience, position < 5 ? -90 : 45));
        }
        block.SetActive(false);
        Submit(MysticControl.Arrived, position);
    }

    /// <summary>Rebuild the visible authored layers from the persisted cells.</summary>
    /// <param name="run">Current exploration.</param>
    private void Display(MysticRun run)
    {
        position = run.curPos;
        scene = run.sceneId;
        Power(run);
        player.transform.position = Point(position);
        player.AnimationState.SetAnimation(0, ActorAnimationNames.idle, true);
        for (int i = 0; i < grids.Length; i++)
        {
            var cell = run.cells[i];
            int offset = 10 * i;
            int distance = Math.Abs(i % 5 - position % 5) + Math.Abs(i / 5 - position / 5);
            bool adjacent = distance == 1 && run.ap >= Excel.mysticRealmGlobalConfig[1].CostAp;
            bool unexplored = cell.status == MysticCellStatus.Unexplored && i != position;
            bool worker = cell.nodeType == MysticNode.Worker;
            layers[offset].SetActive(unexplored);
            layers[offset + 1].SetActive(!unexplored);
            layers[offset + 2].SetActive(cell.nodeType == MysticNode.Random);
            layers[offset + 3].SetActive(cell.nodeType == MysticNode.Decision);
            layers[offset + 4].SetActive(cell.nodeType == MysticNode.Exit);
            layers[offset + 5].SetActive(i == position);
            layers[offset + 6].SetActive(adjacent);
            layers[offset + 7].SetActive(worker && cell.status == MysticCellStatus.Unexplored);
            layers[offset + 8].SetActive(worker && (cell.status == MysticCellStatus.RescueBattle
                || cell.status == MysticCellStatus.Recruitable));
            layers[offset + 9].SetActive(worker && cell.status == MysticCellStatus.RescueBattle);
            if (worker && cell.workerId != 0)
                portraits[i].sprite = Art(Excel.manorWorkerConfig[cell.workerId].Icon);

            for (int j = 0; j < 6; j++)
                effects[6 * i + j].gameObject.SetActive(false);

            int clip = cell.nodeType == MysticNode.Treasure ? 0 : cell.nodeType == MysticNode.Spring
                ? 2 : cell.nodeType == MysticNode.Trap ? 4 : -1;
            if (clip >= 0)
            {
                if (cell.status != MysticCellStatus.Unexplored)
                    clip++;

                StartCoroutine(Play(effects[6 * i + clip], clip, false));
            }
        }
    }

    /// <summary>Use the original 66 ms MovieClip frames and hold consumed nodes at the last frame.</summary>
    /// <param name="target">Active tile effect.</param>
    /// <param name="clip">Original clip order.</param>
    /// <param name="trigger">Whether this node just fired.</param>
    /// <returns>Frame updates.</returns>
    private IEnumerator Play(Image target, int clip, bool trigger)
    {
        int[] offsets = { 0, 1, 13, 19, 32, 33, 46 };
        int count = offsets[clip + 1] - offsets[clip];
        target.gameObject.SetActive(true);
        bool loop = clip % 2 == 0;
        float start = Time.unscaledTime;
        do
        {
            int frame = (int)((Time.unscaledTime - start) / .066f);
            if (!loop && (!trigger || frame >= count))
                break;

            target.sprite = frames[offsets[clip] + frame % count];
            if (count == 1)
                yield break;

            yield return null;
        }
        while (loop || trigger);

        target.sprite = frames[offsets[clip + 1] - 1];
    }

    /// <summary>Run the supplied half second fades.</summary>
    /// <param name="layer">Independent reward channel.</param>
    /// <param name="offset">Position above the current tile.</param>
    /// <returns>Frame updates.</returns>
    private IEnumerator ShowBubble(CanvasGroup layer, float offset)
    {
        layer.gameObject.SetActive(true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 2.5f)
        {
            float time = Time.unscaledTime - start;
            float t = Mathf.Clamp01(Mathf.Min(time, 2.5f - time) * 2);
            layer.alpha = time < 2 ? t * (2 - t) : t * t;
            layer.transform.position = grids[position].transform.TransformPoint(Vector3.up * offset);
            yield return null;
        }

        layer.gameObject.SetActive(false);
    }

    /// <summary>Resolve a source item without searching the live hierarchy.</summary>
    /// <param name="url">Original package URL.</param>
    /// <returns>Imported sprite.</returns>
    private Sprite Art(string url)
    {
        string key = url.Substring(url.LastIndexOf('/') + 1);

        return Array.Find(artwork, sprite => sprite.name == key);
    }

    /// <summary>Send only the intent and displayed revision.</summary>
    /// <param name="action">Authored control.</param>
    /// <param name="index">Requested tile.</param>
    /// <returns>Whether dispatch succeeded.</returns>
    private bool Submit(MysticControl action, int index = 0)
    {
        return Send(new ReqManorExplore
        {
            page = MysticPage.Main,
            control = action,
            index = index,
            revision = revision
        });
    }
}
