using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle;
using Oathx.Core;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Village ledger embedded in UIHome. All transactions are submitted by HomeSystem.</summary>
public sealed class UIMail : MonoBehaviour
{
    /// <summary>Distance between successive rows in the mail prefab.</summary>
    private const float rowHeight = 132f;

    /// <summary>Portrait reference frame.</summary>
    [SerializeField]
    private RectTransform book;

    /// <summary>Outside tap target.</summary>
    [SerializeField]
    private Button dismiss;

    /// <summary>Title close control.</summary>
    [SerializeField]
    private Button close;

    /// <summary>Decline the current business proposal.</summary>
    [SerializeField]
    private Button decline;

    /// <summary>Task offer using the same footer slot as business decisions.</summary>
    private Button startTask;

    /// <summary>Commit the displayed choice.</summary>
    [SerializeField]
    private Button confirm;

    /// <summary>Shared parchment action with its original sliced background and label.</summary>
    internal Button actionTemplate => confirm;

    /// <summary>Shared sliced sprite for secondary actions and closing counters.</summary>
    internal Sprite secondarySprite => close.image.sprite;

    /// <summary>Pending, working and completed pages.</summary>
    [SerializeField]
    private Button[] tabs;

    /// <summary>Reusable letter controls.</summary>
    [SerializeField]
    private Button[] rows;

    /// <summary>Decision controls for the active letter.</summary>
    [SerializeField]
    private Button[] choices;

    /// <summary>Subject labels in the list.</summary>
    [SerializeField]
    private Text[] captions;

    /// <summary>Sender and quote labels.</summary>
    [SerializeField]
    private Text[] senders;

    /// <summary>Delivery timestamps.</summary>
    [SerializeField]
    private Text[] times;

    /// <summary>Decision captions.</summary>
    [SerializeField]
    private Text[] actions;

    /// <summary>Net resource previews.</summary>
    [SerializeField]
    private Text[] amounts;

    /// <summary>Original circular indicators beside each decision.</summary>
    [SerializeField]
    private Image[] dots;

    /// <summary>Letter artwork slots.</summary>
    [SerializeField]
    private RawImage[] pictures;

    /// <summary>Illustrations indexed by letter type.</summary>
    [SerializeField]
    private Texture[] icons;

    /// <summary>Committed coin balance.</summary>
    [SerializeField]
    private Text gold;

    /// <summary>Committed timber balance.</summary>
    [SerializeField]
    private Text wood;

    /// <summary>Village calendar heading.</summary>
    [SerializeField]
    private Text date;

    /// <summary>Selected page label.</summary>
    [SerializeField]
    private Text heading;

    /// <summary>Number of visible letters.</summary>
    [SerializeField]
    private Text count;

    /// <summary>Active request heading.</summary>
    [SerializeField]
    private Text subject;

    /// <summary>Letter or receipt text.</summary>
    [SerializeField]
    private Text body;

    /// <summary>Current stock for the selected proposal.</summary>
    [SerializeField]
    private Text stock;

    /// <summary>Cost warnings and approval feedback.</summary>
    [SerializeField]
    private Text hint;

    /// <summary>Pending request count.</summary>
    [SerializeField]
    private Text badge;

    /// <summary>Status of the selected receipt.</summary>
    [SerializeField]
    private Text outcome;

    /// <summary>Clipped letter list.</summary>
    [SerializeField]
    private ScrollRect scroll;

    /// <summary>Story content from the configured mailbox objectives.</summary>
    private Dictionary<int, TaskParameters> stories;

    /// <summary>Subject by letter type.</summary>
    private static readonly string[] titles =
    { "", "欢迎来到村庄", "商队求购木材", "铁匠铺补充炉芯", "加固村口栅栏"
    };

    /// <summary>Sender by letter type.</summary>
    private static readonly string[] authors = { "", "旅店老板", "商人", "铁匠", "护卫" };

    /// <summary>Compact descriptions for the list.</summary>
    private static readonly string[] summaries = { "", "欢迎信", "每份 3 金币", "需 30 金币", "需 8 木材" };

    /// <summary>Original text by letter type.</summary>
    private static readonly string[] messages =
    {
        "", "村长，靠近办公室门口的邮箱即可收信。\n点击主界面「邮件」，随时查看和批示。",
        "村长，我想买两份木材，每份3金币。\n若库存紧张，一份也行。取货后付款。",
        "村长，炉芯快用完了。商队带来了新货，\n花30金币就能补足，您看要买吗？",
        "村长，村口有几处栅栏松动了。\n拨8份木材，我们今晚就能把缺口补上。"
    };

    /// <summary>Server decision labels. The last option is always the decline action.</summary>
    private static readonly string[][] options =
    {
        null, null, new[] { "出售两份", "出售一份", "拒绝交易" },
        new[] { "采购炉芯", "暂缓采购" }, new[] { "立即加固", "维持巡逻" }
    };

    /// <summary>Captions in stage order.</summary>
    private static readonly string[] pages = { "", "待批来信", "执行进度", "办结回执" };

    /// <summary>Default text colour.</summary>
    private static readonly Color brown = new Color32(78, 46, 28, 255);

    /// <summary>Positive resource or selection colour.</summary>
    private static readonly Color green = new Color32(65, 119, 18, 255);

    /// <summary>Selected row background.</summary>
    private static readonly Color highlight = new Color32(255, 220, 147, 164);

    /// <summary>Current village inventory.</summary>
    private MasterEntity master;

    /// <summary>Resolve opening times from the active village.</summary>
    private UIHome home;

    /// <summary>Home shortcut indicator.</summary>
    private Text hudBadge;

    /// <summary>Authenticated request handler.</summary>
    private Action<MailAction, VillageLetter, int, long> send;

    /// <summary>Latest server snapshot.</summary>
    private List<VillageMailData> letters = new List<VillageMailData>();

    /// <summary>Letters on the active page.</summary>
    private readonly List<VillageMailData> visible = new List<VillageMailData>();

    /// <summary>Selected workflow stage.</summary>
    private MailStage stage;

    /// <summary>Current request identity.</summary>
    private VillageLetter selected;

    /// <summary>Decision awaiting a server reply.</summary>
    private VillageLetter submitted;

    /// <summary>Selected proposal, or zero while awaiting a choice.</summary>
    private int selectedOption;

    /// <summary>Wait for current receipts before dispatching a repeat courier.</summary>
    internal bool synchronized
    { get; set; }

    /// <summary>Uncollected letters in the physical box.</summary>
    public bool awaitingPickup { get; private set; }

    /// <summary>Next scheduled completion in Unix seconds.</summary>
    public long due { get; private set; }

    /// <summary>Received offer matching the active objective.</summary>
    internal VillageMailData offer
    {
        get;
        private set;
    }

    /// <summary>Install one set of listeners for the lifetime of the HUD.</summary>
    /// <param name="hud">Current Home controls.</param>
    /// <param name="player">Current player inventory.</param>
    /// <param name="request">Authenticated request or request callback.</param>
    /// <param name="accept">Start the selected task through Home.</param>
    public void Bind(UIHome hud, MasterEntity player, Action<MailAction, VillageLetter, int, long> request,
        Action<int> accept)
    {
        stories = TaskParameters.Letters();
        master = player;
        home = hud;
        send = request;
        var marker = Instantiate(badge.transform.parent.gameObject, hud.mailIcon.transform.parent, false);
        marker.name = "MailCount";
        var rect = (RectTransform)marker.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-10f, -16f);
        hudBadge = marker.GetComponentInChildren<Text>(true);
        marker.SetActive(false);
        close.onClick.AddListener(Close);
        dismiss.onClick.AddListener(Close);
        startTask = Instantiate(confirm, confirm.transform.parent, false);
        startTask.name = "StartTask";
        startTask.GetComponentInChildren<Text>(true).text = "开始任务";
        startTask.gameObject.SetActive(false);

        startTask.onClick.AddListener(() =>
        {
            var letterToPay = visible.Find(item => item.id == selected && item.type == VillageMailType.Salary);
            if (letterToPay != null)
            {
                submitted = selected;
                startTask.interactable = false;
                send(MailAction.PaySalary, selected, 0, letterToPay.sent);
            }
            else if (offer?.id == selected)
            {
                startTask.interactable = false;
                accept(offer.taskId);
            }
            else if (stories.TryGetValue((int)selected, out var letter))
            {
                var step = master.tasks.PendingStep(letter);
                if (step != null && step.taskId == master.tasks.GetCurrentTask()?.taskId)
                {
                    Close();
                    XPluginUtility.FireEvent(new TaskActionRequested());
                }
            }
        });

        confirm.onClick.AddListener(() => Approve(selectedOption));
        decline.onClick.AddListener(() => Approve(options[(int)selected].Length));

        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            choices[i].onClick.AddListener(() => Preview(index + 1));
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => Switch((MailStage)(index + 1)));
        }

        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].onClick.AddListener(() => Select(visible[index]));
        }
    }

    /// <summary>Send a single collection request on arrival.</summary>
    public void Collect()
    {
        send(MailAction.Collect, default, 0, 0);
    }

    /// <summary>Clear the in-flight decision on transport failure.</summary>
    public void Reject()
    {
        submitted = default;
        if (gameObject.activeSelf)
            Draw();
    }

    /// <summary>Commit the authoritative inbox and keep the viewed letter selected.</summary>
    /// <param name="response">Authoritative mail snapshot.</param>
    public void Refresh(VillageMailResponse response)
    {
        synchronized = true;
        letters = response.letters;
        int current = master.tasks.GetCurrentTask()?.taskId ?? 0;
        offer = letters.Find(item => item.taskId != 0 && item.taskId == current);
        awaitingPickup = letters.Any(item => item.stage == MailStage.Delivered);
        due = letters.Where(item => item.stage == MailStage.Working && item.due > 0).Select(item => item.due).DefaultIfEmpty().Min();
        int pending = letters.Count(item => item.stage == MailStage.Pending);
        badge.text = pending.ToString();
        badge.transform.parent.gameObject.SetActive(pending > 0);
        int outstanding = pending + (offer?.stage == MailStage.Receipt ? 1 : 0);
        hudBadge.text = outstanding > 0 ? outstanding.ToString() : "!";
        hudBadge.transform.parent.gameObject.SetActive(outstanding > 0 || awaitingPickup);
        var settled = letters.Find(item => item.id == submitted && item.stage != MailStage.Pending);
        if (settled != null || !string.IsNullOrEmpty(response.error))
            submitted = default;

        if (gameObject.activeSelf)
        {
            if (stage == MailStage.Working
                && letters.Any(item => item.id == selected && item.stage == MailStage.Receipt))
                stage = MailStage.Receipt;

            if (settled != null)
            {
                selected = settled.id;
                stage = settled.stage;
            }

            Draw();
            if (!string.IsNullOrEmpty(response.error))
            {
                hint.color = Color.red;
                hint.text = response.error;
            }
        }
    }

    /// <summary>Open the highest-priority available page without seeking a world target.</summary>
    /// <param name="time">Village calendar.</param>
    public void Show(WorldTime time)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
            clock.clockArea.gameObject.SetActive(false);

        var area = ((RectTransform)transform).rect;
        book.localScale = Vector3.one * Mathf.Min(1f, area.width / 1060f, area.height / 1800f);
        date.text = $"{time.month}月{time.day}日  {time.hour:00}:{time.minute:00}";
        var first = offer ?? letters.Where(item => item.stage != MailStage.Delivered)
            .OrderBy(item => item.stage).FirstOrDefault();
        Switch(first?.stage ?? MailStage.Pending);
    }

    /// <summary>Dismiss without submitting the selected option.</summary>
    public void Close()
    {
        gameObject.SetActive(false);
        if (UISystem.GetSingleton().TryGetWidget<UIWorldTime>(out var clock))
            clock.clockArea.gameObject.SetActive(true);
    }

    /// <summary>Release the task button once the server has replied.</summary>
    internal void FinishStart()
    {
        startTask.interactable = true;
    }

    /// <summary>Look up a delivery receipt before dispatching a courier.</summary>
    /// <param name="id">Story letter.</param>
    /// <returns>Whether the server already holds the letter.</returns>
    internal bool HasLetter(VillageLetter id)
    {
        return letters.Exists(item => item.id == id);
    }

    /// <summary>Commit one handoff through the active Home session.</summary>
    /// <param name="id">Story letter.</param>
    /// <param name="direct">Whether the chief met the sender.</param>
    internal void Deliver(VillageLetter id, bool direct)
    {
        send(direct ? MailAction.HandOver : MailAction.PostLetter, id, 0, 0);
    }

    /// <summary>Open the newly collected request after the envelope reaches the chief.</summary>
    /// <param name="time">Village calendar.</param>
    /// <param name="letter">Story receipt.</param>
    internal void ShowStory(WorldTime time, VillageLetter letter)
    {
        Show(time);
        stage = offer?.stage ?? MailStage.Receipt;
        selected = letter;
        Draw();

        int index = visible.FindIndex(item => item.id == selected);
        if (index >= 0)
        {
            float height = scroll.viewport.rect.height;
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.up * Mathf.Max(0f, (index + 1) * rowHeight - height);
        }
    }

    /// <summary>Reset selection and scrolling on page changes.</summary>
    /// <param name="page">Target workflow stage.</param>
    private void Switch(MailStage page)
    {
        stage = page;
        selected = page == offer?.stage ? offer.id : default;
        scroll.content.anchoredPosition = Vector2.zero;
        Draw();
    }

    /// <summary>Reuse the authored rows and grow the pool to the largest page opened.</summary>
    private void EnsureRows(int count)
    {
        int first = rows.Length;
        if (count <= first)
            return;

        Array.Resize(ref rows, count);
        Array.Resize(ref captions, count);
        Array.Resize(ref senders, count);
        Array.Resize(ref times, count);
        Array.Resize(ref pictures, count);

        var template = (RectTransform)rows[0].transform.parent;
        for (int i = first; i < count; i++)
        {
            var border = Instantiate(template, scroll.content, false);
            border.anchoredPosition = template.anchoredPosition + Vector2.down * (i * rowHeight);
            var row = border.GetChild(rows[0].transform.GetSiblingIndex());
            rows[i] = row.GetComponent<Button>();
            captions[i] = row.GetChild(captions[0].transform.GetSiblingIndex()).GetComponent<Text>();
            senders[i] = row.GetChild(senders[0].transform.GetSiblingIndex()).GetComponent<Text>();
            times[i] = row.GetChild(times[0].transform.GetSiblingIndex()).GetComponent<Text>();
            pictures[i] = row.GetChild(pictures[0].transform.GetSiblingIndex()).GetComponent<RawImage>();

            int index = i;
            rows[i].onClick.AddListener(() => Select(visible[index]));
        }
    }

    /// <summary>Refresh balances and reusable rows.</summary>
    private void Draw()
    {
        gold.text = master.GetResourceValue(70001).ToString();
        wood.text = master.GetResourceValue(Config.Excel.RESOURCE_WOOD).ToString();
        heading.text = pages[(int)stage];
        visible.Clear();
        visible.AddRange(letters.Where(item => item.stage == stage).OrderByDescending(item => item.due));
        count.text = $"共 {visible.Count} 封";
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].image.color = i + 1 == (int)stage ? brown : new Color32(143, 108, 77, 255);

        EnsureRows(visible.Count);
        scroll.content.sizeDelta = new Vector2(0f, visible.Count * rowHeight);
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].transform.parent.gameObject.SetActive(i < visible.Count);
            if (i >= visible.Count)
                continue;

            var entry = visible[i];
            int id = (int)entry.id;
            stories.TryGetValue(id, out var story);
            if (entry.type == VillageMailType.Salary)
            {
                captions[i].text = "工资申请";
                senders[i].text = CommonText.GetConfigured(entry.sender) + " · " + (entry.stage == MailStage.Pending ? "待发放" : "已发放");
                times[i].text = $"{entry.sent / 60 % 24:00}:{entry.sent % 60:00}";
                pictures[i].texture = icons[0];

                continue;
            }

            captions[i].text = story?.subject ?? titles[id];
            senders[i].text = entry.type == VillageMailType.Approval
                ? story.author + (entry.stage == MailStage.Pending ? " · 雇佣申请" : " · 已批准")
                : entry.type == VillageMailType.Task
                ? story.author + (entry == offer ? " · 任务邮件" : " · 已接取")
                : story != null ? story.author + " · 通知"
                : authors[id] + " · " + (entry.option == 0 ? summaries[id] : options[id][entry.option - 1]);
            times[i].text = $"{entry.sent / 60 % 24:00}:{entry.sent % 60:00}";
            pictures[i].texture = icons[story == null ? id - 1 : 0];
        }

        Select(visible.Find(item => item.id == selected) ?? visible.FirstOrDefault());
    }

    /// <summary>Read a letter without committing a decision.</summary>
    /// <param name="entry">Selected letter or empty page.</param>
    private void Select(VillageMailData entry)
    {
        bool salary = entry?.type == VillageMailType.Salary;
        bool pending = entry != null && stage == MailStage.Pending && entry.type != VillageMailType.Approval && !salary;
        for (int i = 0; i < visible.Count; i++)
            rows[i].image.color = visible[i] == entry ? highlight : Color.clear;

        foreach (var button in choices)
            button.gameObject.SetActive(false);

        int id = (int)(entry?.id ?? default);
        stories.TryGetValue(id, out var story);
        var step = entry?.type == VillageMailType.Task && entry != offer && entry.stage == MailStage.Receipt
            ? master.tasks.PendingStep(story) : null;
        bool resume = step != null && step.taskId == master.tasks.GetCurrentTask()?.taskId;
        startTask.interactable = submitted == default;
        startTask.gameObject.SetActive((entry != null && entry == offer) || resume || salary && stage == MailStage.Pending);
        if (startTask.gameObject.activeSelf)
            startTask.GetComponentInChildren<Text>(true).text = resume ? "继续任务"
                : entry.type == VillageMailType.Approval ? "批准雇佣" : "开始任务";

        confirm.gameObject.SetActive(pending);
        decline.gameObject.SetActive(pending);
        stock.transform.parent.gameObject.SetActive(pending);
        hint.text = step != null && !resume && !step.waitingForNpc ? "请先完成当前任务。" : string.Empty;
        outcome.text = "";
        heading.text = story == null ? pages[(int)stage] : "村民来信";
        if (salary)
        {
            selected = entry.id;
            subject.text = "工资申请";
            string hero = CommonText.GetConfigured(entry.sender);
            body.text = $"村长，我的饭钱用完了，请给我发放 {-entry.gold} 金币的工资。\n\n{hero}";
            if (stage == MailStage.Pending)
            {
                startTask.GetComponentInChildren<Text>(true).text = "发放工资";
                hint.text = $"小镇金币 {master.GetResourceValue(70001)}　发放 {-entry.gold}";
            }
            else
                outcome.text = $"已向{hero}发放 {-entry.gold} 金币";

            return;
        }

        subject.text = entry == null ? "暂无" + heading.text : story?.subject ?? titles[id];
        body.text = entry == null ? (awaitingPickup ? "办公室门口有新信，靠近邮箱即可收取。" : "有新消息时，村民会寄信给您。")
            : story?.message ?? messages[id];
        if (pending)
        {
            if (selected != entry.id || options[id].Length == 2)
                selectedOption = options[id].Length == 2 ? 1 : 0;

            selected = entry.id;
            Preview(selectedOption);
        }
        else if (entry != null)
        {
            selected = entry.id;
            if (entry.option != 0)
            {
                string result = entry.wood == 0 && entry.gold == 0 ? "库存不变"
                    : $"木材 {entry.wood:+0;-0;0}　金币 {entry.gold:+0;-0;0}";
                body.text = $"村长批示「{options[id][entry.option - 1]}」。\n{result}";
                outcome.text = stage == MailStage.Working ? "正在办理" : "已办结";
                if (entry.id == VillageLetter.Timber && stage == MailStage.Working)
                    outcome.text = "等待取货结账";
            }
            else if (story != null && story.customerId > 0 && entry.gold > 0)
                outcome.text = $"已交付 {-entry.wood} 份木材，收到 {entry.gold} 金币";
            else if (step?.waitingForNpc == true)
                outcome.text = home.RestNotice(TaskParameters.Definition(step.taskId).facilityId);
            else
                outcome.text = story?.author ?? authors[id];
        }
    }

    /// <summary>Preview current stock and the resulting trade.</summary>
    /// <param name="option">Selected choice, or zero before the player decides.</param>
    private void Preview(int option)
    {
        selectedOption = option;
        long timber = master.GetResourceValue(Config.Excel.RESOURCE_WOOD);
        long coins = master.GetResourceValue(70001);
        bool buying = selected == VillageLetter.Furnace;
        stock.text = buying ? $"现有金币  {coins}" : $"现有木材  {timber}";
        var labels = options[(int)selected];
        int plans = labels.Length - 1;
        bool available = false;
        decline.interactable = submitted == default;
        for (int i = 0; i < plans; i++)
        {
            bool valid = MailTerms.Quote(selected, i + 1, out long logs, out long change);
            bool enough = valid && timber + logs >= 0 && coins + change >= 0;
            if (option == i + 1)
                available = enough;

            choices[i].gameObject.SetActive(true);
            choices[i].interactable = plans > 1 && enough && submitted == default;
            bool chosen = option == i + 1;
            choices[i].image.color = chosen ? highlight : Color.clear;
            dots[i].color = chosen ? green : Color.clear;
            actions[i].text = labels[i];
            actions[i].color = enough ? brown : new Color32(155, 54, 27, 255);
            amounts[i].text = buying ? $"金币 {coins} → {coins + change}"
                : $"木材 {timber} → {timber + logs}" + (change > 0 ? $"  <color=#437613>+{change} 金币</color>" : "");
        }

        confirm.interactable = available && submitted == default;
        hint.color = option == 0 || available ? green : new Color32(178, 55, 28, 255);
        hint.text = option == 0 ? "请选择方案" : !available ? "库存不足"
            : plans > 1 ? "同意后备货，取货后付款" : "同意后立即拨付";
    }

    /// <summary>Submit one decision and wait for the server receipt.</summary>
    /// <param name="option">One-based server choice, including the decline option.</param>
    private void Approve(int option)
    {
        if (submitted != default || !MailTerms.Quote(selected, option, out long logs, out _))
            return;

        submitted = selected;
        Preview(option);
        send(MailAction.Approve, selected, option, logs);
    }
}
