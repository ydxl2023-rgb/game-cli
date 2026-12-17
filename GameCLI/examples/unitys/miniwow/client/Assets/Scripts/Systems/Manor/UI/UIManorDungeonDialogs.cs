using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Authored exploration overlays sharing the same committed snapshot and list templates.</summary>
[Config("Assets/Data/Widgets/ManorDungeon/UIManorDungeonDialogs.prefab", WidgetLayer.dialog, cacheWidget: false)]
public sealed partial class UIManorDungeonDialogs : UIWidget<VMManorDungeonDialogs>
{
    /// <summary>Paid sweep currency group.</summary>
    [SerializeField]
    private GameObject sweepCost;

    /// <summary>Sweep button caption.</summary>
    [SerializeField]
    private Text sweepTitle;

    /// <summary>Required scroll count.</summary>
    [SerializeField]
    private Text sweepCount;

    /// <summary>Action point cost of the current gate.</summary>
    [SerializeField]
    private Text nextCost;

    /// <summary>Original action point currency.</summary>
    [SerializeField]
    private Image nextCostIcon;

    /// <summary>Original common feedback strip.</summary>
    [SerializeField]
    private ArenaNotice notice;

    /// <summary>Source overlay roots.</summary>
    [SerializeField]
    private GameObject[] pages;

    /// <summary>Original button instances.</summary>
    [SerializeField]
    private Button[] actions;

    /// <summary>Story and option captions.</summary>
    [SerializeField]
    private Text[] decision;

    /// <summary>Prompt and button titles.</summary>
    [SerializeField]
    private Text[] confirmation;

    /// <summary>Explanation title and content.</summary>
    [SerializeField]
    private Text[] hints;

    /// <summary>Rescue and recruitment information.</summary>
    [SerializeField]
    private Text[] worker;

    /// <summary>Progress and cost descriptions.</summary>
    [SerializeField]
    private Text[] summary;

    /// <summary>Sweep and replacement comparison.</summary>
    [SerializeField]
    private Text[] record;

    /// <summary>Wallet values.</summary>
    [SerializeField]
    private Text[] labels;

    /// <summary>Worker frame, portrait and rescue cost.</summary>
    [SerializeField]
    private Image[] icons;

    /// <summary>Reward icon and frame.</summary>
    [SerializeField]
    private Image[] loot;

    /// <summary>Random event description.</summary>
    [SerializeField]
    private Text outcome;

    /// <summary>Box stack amount.</summary>
    [SerializeField]
    private Text quantity;

    /// <summary>Random result layers.</summary>
    [SerializeField]
    private GameObject[] events;

    /// <summary>Selected rescue cost indicators.</summary>
    [SerializeField]
    private GameObject[] choices;

    /// <summary>Empty worker lists and previous record mask.</summary>
    [SerializeField]
    private GameObject[] empty;

    /// <summary>Material borders by quality.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Worker quality art.</summary>
    [SerializeField]
    private Sprite[] frames;

    /// <summary>Original worker and material sprites.</summary>
    [SerializeField]
    private Sprite[] artwork;

    /// <summary>Locked preview ranges.</summary>
    [SerializeField]
    private GameObject[] locks;

    /// <summary>Difficulty ranges.</summary>
    [SerializeField]
    private Text[] rangeNames;

    /// <summary>Advertised rarity bands.</summary>
    [SerializeField]
    private Image[] rangeFrames;

    /// <summary>New or improved worker portraits.</summary>
    [SerializeField]
    private Image[] rangePortraits;

    /// <summary>New and improved banners.</summary>
    [SerializeField]
    private GameObject[] rangeTips;

    /// <summary>Owning system releases the lane projection before closing the widget.</summary>
    public event Action closing;

    /// <summary>Last committed snapshot.</summary>
    private MysticRealmSave snapshot;

    /// <summary>Currently visible source overlay.</summary>
    private MysticPage current;

    /// <summary>Requested encounter or rescue position.</summary>
    private int target;

    /// <summary>Use the badge option selected on the worker page.</summary>
    private bool badge;

    /// <summary>Display a localized denial without changing the current page.</summary>
    /// <param name="message">Translated feedback.</param>
    public void ShowTip(string message)
    {
        notice.Show(message);
    }

    /// <summary>Disconnect live buttons and presentation callbacks.</summary>
    public override void Deactive()
    {
        closing?.Invoke();
        closing = null;
        StopAllCoroutines();
        foreach (var button in actions)
            button.onClick.RemoveAllListeners();

        snapshot = null;
        base.Deactive();
    }

    /// <summary>Display a named overlay without changing the underlying exploration.</summary>
    /// <param name="state">Read-only wallet, map and encounter projection.</param>
    /// <param name="page">Requested overlay.</param>
    /// <param name="index">Optional explicit rescue position.</param>
    public void Invalidate(MysticRealmSave state, MysticPage page, int index = -1)
    {
        StopMysticPlayback();
        StopAllCoroutines();
        snapshot = state;
        current = page;
        var run = state.run;
        target = index >= 0 ? index : run?.curPos ?? 0;
        var view = page == MysticPage.Exhausted || page == MysticPage.ConfirmSave
            ? MysticPage.Exit : page == MysticPage.RecordInfo ? MysticPage.Info : page;
        if (page == MysticPage.Fire || page == MysticPage.Dismiss)
            view = MysticPage.Exit;
        else if (page == MysticPage.Inspect)
            view = MysticPage.Recruit;

        foreach (var layer in pages)
            layer.SetActive(layer.name == view.ToString());

        for (int i = 0; i < labels.Length; i++)
            labels[i].text = (i % 2 == 0 ? state.tickets : state.badges).ToString();

        switch (page)
        {
            case MysticPage.Exit:
            case MysticPage.Exhausted:
            case MysticPage.ConfirmSave:
                confirmation[0].text = CommonText.Get(page == MysticPage.Exit ? Excel.TEXT_MYSTIC_EXIT
                    : page == MysticPage.Exhausted ? Excel.TEXT_MYSTIC_EXHAUSTED : Excel.TEXT_MYSTIC_SAVE);
                confirmation[1].text = CommonText.Get(page == MysticPage.Exit ?
                    Excel.TEXT_MYSTIC_LEAVE : Excel.TEXT_MYSTIC_CANCEL);
                confirmation[2].text = CommonText.Get(page == MysticPage.Exit ? Excel.TEXT_MYSTIC_END
                    : page == MysticPage.Exhausted ? Excel.TEXT_MYSTIC_FINISH : Excel.TEXT_MYSTIC_CONFIRM);
                break;
            case MysticPage.Info:
            case MysticPage.RecordInfo:
                hints[0].text = CommonText.Get(page == MysticPage.Info ?
                    Excel.TEXT_MYSTIC_TITLE : Excel.TEXT_MYSTIC_SWEEPRECORDS_TITLE);
                hints[1].text = CommonText.Get(page == MysticPage.Info ?
                    Excel.TEXT_MYSTIC_INFO : Excel.TEXT_MYSTIC_SWEEPRECORDS_INFO);
                break;
            case MysticPage.Decision:
                var definition = Excel.mysticRealmChoiceConfig[run.cells[target].choiceId];
                decision[0].text = Local(definition.Title);
                decision[1].text = Local(definition.Desc);
                decision[2].text = Local(definition.Name1);
                decision[3].text = Local(definition.Name2);
                decision[4].text = Local(definition.Name3);
                break;
            case MysticPage.TriggerEvent:
                Result(run.cells[target]);
                break;
            case MysticPage.NextLevel:
                int required = run.cells[target].nodeValue;
                nextCost.text = required.ToString();
                nextCost.color = run.ap >= required ? Color.white : Color.red;
                int energy = Excel.mysticRealmGlobalConfig[1].ApItemId;
                nextCostIcon.sprite = Art(Excel.mysticRealmItemConfig[energy].SmallIcon);
                worker[0].text = Excel.mysticRealmBattleConfig[run.cells[target].battleId].RecommendPower.ToString();
                break;
            case MysticPage.WorkerEvent:
                var rescue = run.cells[target];
                actions.First(a => a.name == "checkBox1").interactable = !run.sweep || !run.badgeUsed;
                worker[1].text = Local(Excel.manorWorkerConfig[rescue.workerId].Name);
                worker[2].text = Excel.mysticRealmBattleConfig[rescue.battleId].RecommendPower.ToString();
                badge = false;
                Cost();
                break;
            case MysticPage.Fire:
            case MysticPage.FireList:
            case MysticPage.Recall:
            case MysticPage.Dismiss:
                ReleaseView(page);
                break;
            case MysticPage.SweepResult:
                Items(vm.SweepDrops, run.items);
                break;
            case MysticPage.Inspect:
            case MysticPage.Recruit:
                var candidate = run.cells[target];
                bool inspect = page == MysticPage.Inspect;
                actions.First(a => a.name == "recruitBtn").gameObject.SetActive(!inspect);
                var hire = Excel.manorWorkerConfig[inspect ? selectedWorker.defId : candidate.workerId];
                int talent = inspect ? selectedWorker.talent : candidate.talent;
                worker[4].text = Local(hire.Name);
                worker[5].text = string.Format(CommonText.Get(Excel.TEXT_MANOR_GROW), talent);
                worker[6].text = string.Format(CommonText.Get(Excel.TEXT_MANOR_PERSON), hire.PersonNum);
                worker[7].text = Local(Excel.manorWorkerQualityConfig[hire.Quality].Name);
                worker[8].text = Local(hire.Desc);
                worker[9].text = hire.PersonNum.ToString();
                icons[0].sprite = frames[hire.Quality];
                icons[1].sprite = Art(hire.Icon);
                break;
            case MysticPage.Backpack:
            case MysticPage.Overview:
                Summary(run, page == MysticPage.Overview);
                break;
            case MysticPage.Sweep:
            case MysticPage.SweepRecord:
                Sweep(state, page == MysticPage.Sweep);
                break;
            case MysticPage.SweepWorker:
                record[6].text = run.ap.ToString();
                record[7].text = state.badges.ToString();
                vm.SweepWorkers.Clear();
                for (int i = 0; i < run.cells.Count; i++)
                    AddWorker(vm.SweepWorkers, run.cells[i].workerId, i, run.cells[i].status);
                break;
            case MysticPage.WorkerPreview:
                Preview(state);
                break;
            case MysticPage.Deploy:
                Deploy(state);
                break;
            case MysticPage.Detail:
                Detail(0);
                break;
            case MysticPage.Battle:
            case MysticPage.BattleEnd:
                Battle(state, page == MysticPage.BattleEnd);
                if (page == MysticPage.Battle)
                    StartMysticPlayback();

                break;
        }
    }

    /// <summary>Install one list per native viewport and bind the authored actions.</summary>
    /// <returns>Whether registration completed.</returns>
    protected override bool Bind()
    {
        vm.BackpackItems = new VList<VMManorDungeonItem>();
        vm.OverviewItems = new VList<VMManorDungeonItem>();
        vm.SweepItems = new VList<VMManorDungeonItem>();
        vm.PreviousItems = new VList<VMManorDungeonItem>();
        vm.NewItems = new VList<VMManorDungeonItem>();
        vm.BackpackWorkers = new VList<VMManorDungeonWorker>();
        vm.OverviewWorkers = new VList<VMManorDungeonWorker>();
        vm.SweepWorkers = new VList<VMManorDungeonWorker>();
        vm.Heroes = new VList<VMArenaHero>();
        vm.Dismissals = new VList<VMManorDungeonDismiss>();
        vm.SweepDrops = new VList<VMManorDungeonItem>();
        foreach (var button in actions)
            button.onClick.AddListener(() => Click(button.name));

        return true;
    }

    /// <summary>Route an authored click using the currently displayed revision.</summary>
    /// <param name="control">Source action name.</param>
    private void Click(string control)
    {
        if (current == MysticPage.Fire || current == MysticPage.FireList || current == MysticPage.Dismiss ||
            current == MysticPage.Recall || current == MysticPage.Inspect)
            ReleaseClick(control);
        else if (control.StartsWith("choiceBtn", StringComparison.Ordinal))
            Submit(MysticControl.ChoiceBtn, control[9] - '0');
        else if (control.StartsWith("type", StringComparison.Ordinal))
            Detail(control[4] - '0');
        else if (control.StartsWith("DetailBtn", StringComparison.Ordinal))
            Submit(MysticControl.DetailBtn, control[9] - '0');
        else if (control.StartsWith("heroCom", StringComparison.Ordinal))
            Toggle(teams[control[7] - '0'][control[9] - '0']);
        else if (control == "upBtn")
            Quick();
        else if (control == "checkBox0" || control == "checkBox1")
        {
            badge = control == "checkBox1";
            Cost();
        }
        else if (control == "coverBtn")
            Invalidate(snapshot, MysticPage.ConfirmSave);
        else if (current == MysticPage.ConfirmSave && control == "cancelBtn")
            Invalidate(snapshot, MysticPage.SweepRecord);
        else if (current == MysticPage.ConfirmSave)
            Submit(MysticControl.CoverBtn, 0);
        else if (Enum.TryParse(control, true, out MysticControl command)
            && Enum.IsDefined(typeof(MysticControl), command))
            Submit(command, command == MysticControl.SaveBtn ? (badge ? 1 : 0) : target);
    }

    /// <summary>Submit only immutable IDs and the displayed roster on battle confirmation.</summary>
    /// <param name="control">Source action.</param>
    /// <param name="index">Source index or payment mode.</param>
    /// <returns>Whether the dispatch succeeded.</returns>
    private bool Submit(MysticControl control, int index)
    {
        if (control == MysticControl.BattleBtn && teams.Any(team => team.All(id => id == 0)))
        {
            ShowTip(CommonText.Get(Excel.TEXT_MYSTIC_EMPTY_TEAM));

            return false;
        }

        return Send(new ReqManorExplore
        {
            page = current == MysticPage.ConfirmSave ? MysticPage.SweepRecord : current,
            control = control,
            index = index,
            revision = snapshot.revision,
            teams = control == MysticControl.BattleBtn
                ? teams.Select(row => row.Where(id => id != 0).ToArray()).ToArray() : null
        });
    }

    /// <summary>Show only increased or newly available candidates in each band.</summary>
    /// <param name="state">Actual highest unlocked difficulty.</param>
    private void Preview(MysticRealmSave state)
    {
        int row = 0;
        int slot = 0;
        Config.MysticRealmWorkerPreview prior = null;
        foreach (var band in Excel.mysticRealmWorkerPreviewConfig.Values.OrderBy(b => b.MinDiff))
        {
            rangeNames[row].text = band.MinDiff + "~" + band.MaxDiff;
            locks[row++].SetActive(state.maxMainId < band.MinDiff);
            for (int i = 0; i < band.WorkerIds.Count; i++)
            {
                int id = band.WorkerIds[i];
                int previous = prior?.WorkerIds.IndexOf(id) ?? -1;
                if (previous >= 0 && prior.Probabilities[previous] >= band.Probabilities[i])
                    continue;

                var cfg = Excel.manorWorkerConfig[id];
                rangeFrames[slot].sprite = frames[cfg.Quality];
                rangePortraits[slot].sprite = Art(cfg.Icon);
                rangeTips[slot * 2].SetActive(previous < 0);
                rangeTips[slot * 2 + 1].SetActive(previous >= 0);
                slot++;
            }

            prior = band;
        }
    }

    /// <summary>Quote the current cost mode without charging it.</summary>
    private void Cost()
    {
        choices[0].SetActive(!badge);
        choices[1].SetActive(badge);
        var run = snapshot.run;
        int ap = Excel.mysticRealmWorkerConfig[run.cells[target].workerId].Ap;
        worker[3].text = ap.ToString();
        worker[3].color = (badge ? snapshot.badges : run.ap) >= ap ? Color.white : Color.red;
        var cfg = Excel.mysticRealmGlobalConfig[1];
        icons[2].sprite = Art(Excel.mysticRealmItemConfig[badge ? cfg.APBadgeId : cfg.ApItemId].SmallIcon);
    }

    /// <summary>Present the specific revealed outcome from the committed cell.</summary>
    /// <param name="cell">Resolved event.</param>
    private void Result(MysticCell cell)
    {
        events[0].SetActive(cell.nodeType == MysticNode.Spring);
        events[1].SetActive(cell.nodeType == MysticNode.Trap);
        events[2].SetActive(cell.nodeType == MysticNode.Treasure);
        events[3].SetActive(cell.nodeType == MysticNode.Worker);
        events[4].SetActive(cell.nodeType == MysticNode.Treasure);
        if (cell.nodeType == MysticNode.Treasure)
        {
            var item = Excel.mysticRealmItemConfig[cell.itemId];
            outcome.text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_RANDOM_BOX), Local(item.Name));
            loot[0].sprite = Art(item.Icon);
            loot[1].sprite = borders[item.Quality];
            quantity.text = cell.nodeValue.ToString();
        }
        else if (cell.nodeType == MysticNode.Worker)
            outcome.text = CommonText.Get(Excel.TEXT_MYSTIC_RANDOM_WORKEREVENT);
        else
            outcome.text = string.Format(CommonText.Get(cell.nodeType == MysticNode.Trap
                ? Excel.TEXT_MYSTIC_RANDOM_TRAP : Excel.TEXT_MYSTIC_RANDOM_SPRINGWATER), cell.nodeValue);
    }

    /// <summary>Populate temporary holdings or actual settlement.</summary>
    /// <param name="run">Current run.</param>
    /// <param name="settled">Use final summary styling.</param>
    private void Summary(MysticRun run, bool settled)
    {
        int offset = settled ? 2 : 0;
        string difficulty = Local(Excel.mysticRealmMainConfig[run.mainId].Name);
        summary[offset].text = string.Format(CommonText.Get(settled ?
            Excel.TEXT_MYSTIC_PROGRESS : Excel.TEXT_MYSTIC_PACK),
            difficulty, run.level);
        summary[offset + 1].text = string.Format(CommonText.Get(settled ?
            Excel.TEXT_MYSTIC_OVERVIEW : Excel.TEXT_MYSTIC_DETAILS),
            run.rescues.Count, run.costAp);
        empty[settled ? 1 : 0].SetActive(run.recruitIds.Count == 0);
        Items(settled ? vm.OverviewItems : vm.BackpackItems, run.items);
        var workers = settled ? vm.OverviewWorkers : vm.BackpackWorkers;
        workers.Clear();
        foreach (int id in run.recruitIds)
            AddWorker(workers, id, 0, MysticCellStatus.None);
    }

    /// <summary>Bind one real candidate with the original cell index.</summary>
    /// <param name="list">Target viewport.</param>
    /// <param name="id">Worker definition.</param>
    /// <param name="index">Persistent tile position.</param>
    /// <param name="status">Tile state, zero for a noninteractive summary.</param>
    private void AddWorker(VList<VMManorDungeonWorker> list, int id, int index, MysticCellStatus status)
    {
        var cfg = Excel.manorWorkerConfig[id];
        list.Add(new VMManorDungeonWorker
        {
            FrameArt = Path(frames[cfg.Quality]),
            Portrait = Path(Art(cfg.Head)),
            WorkerName = Local(cfg.Name),
            Sweep = status != MysticCellStatus.None,
            Rescue = status == MysticCellStatus.RescueBattle,
            Recruit = status == MysticCellStatus.Recruitable,
            Hired = status == MysticCellStatus.Recruited,
            FreeBtnClick = button => Submit(MysticControl.FreeBtn, index),
            RecruitBtnClick = button => Submit(MysticControl.RecruitBtn, index)
        });
    }

    /// <summary>Refresh the sweep summary and deadline.</summary>
    /// <param name="state">Displayed record and latest run.</param>
    /// <param name="entering">Use the sweep start dialog.</param>
    private void Sweep(MysticRealmSave state, bool entering)
    {
        var saved = state.record;
        int offset = entering ? 0 : 3;
        record[offset].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_DETAILS),
            saved?.rescues.Count ?? 0, saved?.ap ?? 0);
        var previous = entering ? vm.SweepItems : vm.PreviousItems;
        if (saved == null)
            previous.Clear();
        else
            Items(previous, MysticRealmSave.ReplayItems(saved.items));
        StartCoroutine(Expiry(record[offset + 1], saved?.expires ?? 0));
        if (entering)
        {
            sweepCost.SetActive(state.exploreTimes <= 0);
            sweepTitle.rectTransform.anchoredPosition = new Vector2(139, state.exploreTimes <= 0 ? -30 : -50) * 1.5f;
            sweepCount.color = state.tickets >= 1 ? Color.white : Color.red;
            record[2].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_TIMES), "27130c", state.exploreTimes);
        }
        else
        {
            record[5].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_DETAILS),
                state.run.rescues.Count, state.run.rescueAp);
            Items(vm.NewItems, MysticRealmSave.ReplayItems(state.run.items));
        }
    }

    /// <summary>Show the absolute remaining lifetime without altering record validity.</summary>
    /// <param name="display">Visible countdown.</param>
    /// <param name="expires">Exclusive epoch millisecond deadline.</param>
    /// <returns>One update per second.</returns>
    private IEnumerator Expiry(Text display, long expires)
    {
        while (true)
        {
            long remaining = expires - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (remaining <= 0)
            {
                display.text = CommonText.Get(Excel.TEXT_MYSTIC_EXPIRED);
                yield break;
            }

            display.text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_VALID),
                TimeSpan.FromMilliseconds(remaining).ToString(@"d\.hh\:mm\:ss"));
            yield return new WaitForSecondsRealtime(1);
        }
    }

    /// <summary>Bind only the materials retained by the selected collection.</summary>
    /// <param name="list">Viewport container.</param>
    /// <param name="items">Inventory projection.</param>
    private void Items(VList<VMManorDungeonItem> list, Dictionary<int, long> items)
    {
        list.Clear();

        foreach (var pair in items)
        {
            var cfg = Excel.mysticRealmItemConfig[pair.Key];
            list.Add(new VMManorDungeonItem
            {
                Icon = Path(Art(cfg.Icon)),
                Border = Path(borders[cfg.Quality]),
                Quantity = pair.Value.ToString()
            });
        }
    }

    /// <summary>Resolve a selected Common icon.</summary>
    /// <param name="sprite">Shared icon.</param>
    /// <returns>Native sprite source.</returns>
    private static string Path(Sprite sprite)
    {
        return "Assets/Data/Widgets/Common/Icons/" + sprite.name + ".png";
    }

    /// <summary>Resolve only the serialized original package artwork.</summary>
    /// <param name="url">Original package URL.</param>
    /// <returns>Imported sprite.</returns>
    private Sprite Art(string url)
    {
        string key = url.Substring(url.LastIndexOf('/') + 1);

        return Array.Find(artwork, sprite => sprite.name == key);
    }

    /// <summary>Resolve localized generated display values.</summary>
    /// <param name="value">Configuration string.</param>
    /// <returns>Current language value.</returns>
    private static string Local(string value)
    {
        return int.TryParse(value, out int key) ? Excel.propLanguageById(key) : value;
    }
}
