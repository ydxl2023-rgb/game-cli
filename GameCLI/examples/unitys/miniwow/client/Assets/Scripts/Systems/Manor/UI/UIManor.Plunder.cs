using System;
using System.Collections.Generic;
using System.Linq;
using Oathx.Widget;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Project one visiting session onto the existing manor map and dispatch pages.</summary>
public sealed partial class UIManor
{
    /// <summary>Source detail, search and helper actions.</summary>
    [SerializeField]
    private Button[] plunderButtons;

    /// <summary>Dynamic captions on the contest pages.</summary>
    [SerializeField]
    private Text[] plunderLabels;

    /// <summary>Controller branches from the original pages.</summary>
    [SerializeField]
    private GameObject[] plunderObjects;

    /// <summary>Countermeasure icons.</summary>
    [SerializeField]
    private Image[] plunderIcons;

    /// <summary>Opposing worker on each path.</summary>
    [SerializeField]
    private SkeletonGraphic[] attackers;

    /// <summary>Owner of the displayed map.</summary>
    private long visiting = 1;

    /// <summary>Owner of the resource selected for recall.</summary>
    private long recallOwner;

    /// <summary>Invitation selected before the confirmation dialog.</summary>
    private ManorInvitation invitation;

    /// <summary>Whether this offer displaces a third party.</summary>
    private bool inserting;

    /// <summary>Uncommitted strength cards.</summary>
    private int cards;

    /// <summary>Quantity in the open quote only.</summary>
    private int quote;

    /// <summary>Item awaiting explicit diamond confirmation.</summary>
    private int purchaseCard;

    /// <summary>Attach the original button order and scroll containers.</summary>
    private void BindPlunder()
    {
        BindQueueRows();
        vm.Neighbors = new VList<VMManorRival>();
        vm.Enemies = new VList<VMManorRival>();
        vm.Logs = new VList<VMManorLog>();
        vm.AttackHelpers = new VList<VMManorHelper>();
        vm.DefendHelpers = new VList<VMManorHelper>();
        plunderButtons[0].onClick.AddListener(() => Search(0));
        plunderButtons[1].onClick.AddListener(() => Hide(Page.Loot));
        plunderButtons[2].onClick.AddListener(() => Search(1));
        plunderButtons[3].onClick.AddListener(() => Choose());
        plunderButtons[4].onClick.AddListener(() => Ask(true));
        plunderButtons[5].onClick.AddListener(() => Ask(false));
        plunderButtons[6].onClick.AddListener(() => ToggleHelpers(8));
        plunderButtons[7].onClick.AddListener(() => ToggleHelpers(9));
        plunderButtons[8].onClick.AddListener(() => CheckCard(false));
        plunderButtons[9].onClick.AddListener(() => CheckCard(true));

        plunderButtons[10].onClick.AddListener(() =>
        {
            Quote(cards > 0 ? cards : 1);
            Show(Page.PowerCard);
        });

        plunderButtons[11].onClick.AddListener(() =>
        {
            invitation = null;
            Hide(Page.CollectHelp);
        });

        plunderButtons[12].onClick.AddListener(ConfirmHelp);

        plunderButtons[13].onClick.AddListener(() =>
        {
            inserting = false;
            Hide(Page.Check);
        });

        plunderButtons[14].onClick.AddListener(() =>
        {
            Hide(Page.Check);
            if (purchaseCard != 0)
            {
                var offer = new ReqManor
                {
                    command = ManorCommand.BuyCard,
                    revision = state.revision,
                    quantity = purchaseCard
                };

                Send(new ReqManorContest { offer = offer });
            }
            else if (inserting)
                Choose();
            else
                Contest(ManorCommand.Kick, Point());
        });

        plunderButtons[15].onClick.AddListener(() => Hide(Page.PowerCard));
        plunderButtons[16].onClick.AddListener(() => Quote(quote - 1));
        plunderButtons[17].onClick.AddListener(() => Quote(quote + 1));
        plunderButtons[18].onClick.AddListener(UsePower);

        plunderButtons[19].onClick.AddListener(() =>
        {
            RefreshLogs();
            Show(Page.Log);
        });

        plunderButtons[20].onClick.AddListener(() => Hide(Page.Log));
    }

    /// <summary>Request the displayed point, preserving the exact invitation and selection.</summary>
    /// <param name="command">Operation.</param>
    /// <param name="point">Bound resource.</param>
    /// <returns>Whether the offer reached the owner.</returns>
    private bool Contest(ManorCommand command, ManorPoint point)
    {
        if (point == null)
            return false;

        bool recall = command == ManorCommand.Recall;
        var workers = recall ? new List<long>() : selection.ToList();
        if (recall && recallWorker != 0)
            workers.Add(recallWorker);

        var offer = new ReqManor
        {
            command = command,
            revision = state.revision,
            uid = point.owner,
            index = point.index,
            resourceId = point.id,
            workers = workers,
            cardNum = recall ? 0 : cards,
            insert = !recall && inserting,
            helpTarget = recall ? 0 : invitation?.helpTarget ?? 0,
            shareTime = recall ? 0 : invitation?.shareTime ?? 0
        };

        return Send(new ReqManorContest { offer = offer });
    }

    /// <summary>Check eligibility before querying the neighborhood.</summary>
    /// <param name="refresh">One for a replacement search.</param>
    private void Search(int refresh)
    {
        int level = Excel.manorPlunderConfig[1].LootOpenLevelLimit;
        if (state.level < level)
        {
            StartCoroutine(Feedback(Format(Excel.TEXT_PLUNDER_LOCKED, level)));

            return;
        }

        var offer = new ReqManor
        {
            command = ManorCommand.Search,
            revision = state.revision,
            quantity = refresh
        };

        Send(new ReqManorContest { offer = offer });
    }

    /// <summary>Keep the source order for neighbors and the committed pinned order for enemies.</summary>
    private void RefreshRivals()
    {
        vm.Neighbors.Clear();
        vm.Enemies.Clear();
        int index = 0;
        foreach (var rival in state.neighbors)
            vm.Neighbors.Add(RivalRow(rival, index++));

        foreach (var rival in state.enemies)
            vm.Enemies.Add(RivalRow(rival, -1));

        plunderLabels[1].text = state.enemies.Count(r => r.star)
            + "/" + Excel.manorPlunderConfig[1].TopEnemyQuantitativeLimitation;
    }

    /// <summary>Capture only stable identity for list interactions.</summary>
    /// <param name="rival">Advertised territory.</param>
    /// <param name="index">Guide position.</param>
    /// <returns>One reusable list row.</returns>
    private VMManorRival RivalRow(ManorRival rival, int index)
    {
        long uid = rival.uid;
        var help = state.invitations.FirstOrDefault(i => i.playerId == uid);

        return new VMManorRival
        {
            uid = uid,
            sourceIndex = index,
            DisplayName = Lord(uid),
            resources = rival.points.OrderBy(p => p.index).Select(p => p.defId).ToArray(),
            starred = rival.star,
            looting = rival.points.Any(p => p.attacker == 1),
            invited = help != null,
            GoClick = button => Visit(uid),
            TopClick = button => ToggleStar(uid),
            InviteClick = button => OfferHelp(help)
        };
    }

    /// <summary>Update the enemy by identity.</summary>
    /// <param name="uid">Selected opponent.</param>
    /// <returns>Whether the action was sent.</returns>
    private bool ToggleStar(long uid)
    {
        var offer = new ReqManor
        {
            command = ManorCommand.Star,
            uid = uid,
            revision = state.revision
        };

        return Send(new ReqManorContest { offer = offer });
    }

    /// <summary>Identify simulated lords explicitly.</summary>
    /// <param name="uid">Lord identity.</param>
    /// <returns>Localized name.</returns>
    private static string Lord(long uid)
    {
        return uid == 1 ? CommonText.Get(Excel.TEXT_PLUNDER_SELF) : Format(Excel.TEXT_PLUNDER_RIVAL, uid);
    }

    /// <summary>Resolve a single territory without changing the snapshot.</summary>
    /// <param name="view">Current or previous projection.</param>
    /// <returns>Resources on the displayed map.</returns>
    private List<ManorPoint> VisiblePoints(ManorView view)
    {
        return visiting == 1 ? view?.points : view?.rivals.Find(r => r.uid == visiting)?.points;
    }

    /// <summary>Switch maps without touching any persistent queues.</summary>
    /// <param name="uid">New owner.</param>
    /// <returns>Whether the territory exists.</returns>
    private bool Visit(long uid)
    {
        if (uid != 1 && !state.rivals.Any(r => r.uid == uid))
            return false;

        Hide(Page.Loot);
        Hide(Page.Log);
        pointId = 0;
        invitation = null;
        visiting = uid;
        RefreshTerritory();
        PlayManorEffects();
        Tick();

        return true;
    }

    /// <summary>Check the original invitation identity and expiry at both interaction steps.</summary>
    /// <param name="help">Original local invitation.</param>
    /// <returns>Whether it still refers to an active beneficiary.</returns>
    private bool ValidHelp(ManorInvitation help)
    {
        long now = state.now + (long)((Time.unscaledTimeAsDouble - received) * 1000);

        return help != null && help.helpTarget != 1 && help.shareTime <= now
            && now - help.shareTime <= Excel.manorPlunderConfig[1].HelpLimitTime * 1000L
            && state.invitations.Any(i => i.playerId == help.playerId && i.resId == help.resId
                && i.helpTarget == help.helpTarget && i.shareTime == help.shareTime);
    }

    /// <summary>Show the confirmation before any worker choice.</summary>
    /// <param name="help">Bound invitation.</param>
    /// <returns>Whether the dialog opened.</returns>
    private bool OfferHelp(ManorInvitation help)
    {
        invitation = help;
        plunderLabels[2].text = ValidHelp(help) ? Format(Excel.TEXT_PLUNDER_ASK, Lord(help.helpTarget))
            : CommonText.Get(Excel.TEXT_PLUNDER_INVALID);

        return Show(Page.CollectHelp);
    }

    /// <summary>Enter the inviting map and select one worker without committing.</summary>
    private void ConfirmHelp()
    {
        Hide(Page.CollectHelp);
        var help = invitation;
        if (!ValidHelp(help) || !Visit(help.playerId))
        {
            StartCoroutine(Feedback(CommonText.Get(Excel.TEXT_PLUNDER_INVALID)));

            return;
        }

        var point = VisiblePoints(state).Find(p => p.id == help.resId);
        if (point == null)
            return;

        OpenPoint(point.index, Page.Detail);
        invitation = help;
        Choose();
    }

    /// <summary>HelpJoin accepts exactly one worker.</summary>
    /// <param name="point">Current resource.</param>
    /// <returns>Maximum number of workers.</returns>
    private int Capacity(ManorPoint point)
    {
        return invitation == null ? Excel.manorResourceConfig[point.defId].MaxWorkerCount : 1;
    }

    /// <summary>Use the same price cap as the committed offer.</summary>
    /// <param name="value">Requested new count.</param>
    private void Quote(int value)
    {
        var cfg = Excel.manorPlunderConfig[1];
        int limit = cfg.BattleCardLimit - Point().cards;
        quote = Mathf.Clamp(value, 0, limit);
        plunderLabels[15].text = "+" + (Point().cards + quote) * cfg.BattleCardRate / 100 + "%";
        plunderLabels[16].text = quote.ToString();
        plunderLabels[17].text = Count(cfg.PowerCard) + "/" + quote;
        plunderButtons[16].interactable = quote > 0;
        plunderButtons[17].interactable = quote < limit;
    }

    /// <summary>Keep boosts pending until the selected party is dispatched.</summary>
    private void UsePower()
    {
        if (quote > Count(Excel.manorPlunderConfig[1].PowerCard))
        {
            Hide(Page.PowerCard);
            ShowCard(Excel.manorPlunderConfig[1].PowerCard, Excel.manorPlunderConfig[1].PowerPrice);

            return;
        }

        cards = quote;
        Hide(Page.PowerCard);
        Preview();
    }

    /// <summary>Confirm displacement before charging a card.</summary>
    /// <param name="replace">Whether the action also requires a party.</param>
    private void CheckCard(bool replace)
    {
        var cfg = Excel.manorPlunderConfig[1];
        inserting = replace;
        int id = replace ? cfg.InsertCard : cfg.KickCard;
        ShowCard(id, Count(id) == 0 ? (replace ? cfg.InsertPrice : cfg.KickPrice) : 0);
    }

    /// <summary>Keep purchase and use as separate confirmations.</summary>
    /// <param name="id">Card identity.</param>
    /// <param name="price">Diamond cost, zero for use.</param>
    private void ShowCard(int id, int price)
    {
        var item = Excel.manorItemConfig[id];
        purchaseCard = price > 0 ? id : 0;
        plunderLabels[14].text = price > 0 ? Format(Excel.TEXT_PLUNDER_PRICE, price, Local(item.Name))
            : Local(item.Description);
        plunderLabels[20].text = CommonText.Get(Excel.TEXT_PLUNDER_CARD);
        plunderLabels[21].text = CommonText.Get(price > 0 ? Excel.TEXT_PLUNDER_BUY : Excel.TEXT_PLUNDER_USE);
        plunderIcons[0].sprite = Item(item.ID);
        plunderLabels[13].text = Local(item.Name);
        plunderLabels[22].text = Count(item.ID).ToString();
        Show(Page.Check);
    }

    /// <summary>Return to the original offer after purchasing exactly one card.</summary>
    /// <param name="id">Credited card.</param>
    private void Purchased(int id)
    {
        StartCoroutine(Feedback(Format(Excel.TEXT_PLUNDER_BOUGHT, Local(Excel.manorItemConfig[id].Name))));
        if (id == Excel.manorPlunderConfig[1].PowerCard)
        {
            Quote(quote);
            Show(Page.PowerCard);
        }
        else
            CheckCard(id == Excel.manorPlunderConfig[1].InsertCard);
    }

    /// <summary>Find a live share for this side only.</summary>
    /// <param name="point">Displayed point.</param>
    /// <param name="target">Beneficiary.</param>
    /// <returns>Invitation if still active.</returns>
    private ManorInvitation Share(ManorPoint point, long target)
    {
        return state.invitations.Find(i => i.playerId == point.owner && i.resId == point.id && i.helpTarget == target);
    }

    /// <summary>Invite a local helper or inspect a local lord's request.</summary>
    /// <param name="attack">Selected side.</param>
    private void Ask(bool attack)
    {
        var point = Point();
        long target = attack ? point.attacker : point.owner;
        if (target == 1)
            Contest(ManorCommand.Invite, point);
        else
            OfferHelp(Share(point, target));
    }

    /// <summary>Show only one helper bubble at a time.</summary>
    /// <param name="index">Original bubble index.</param>
    private void ToggleHelpers(int index)
    {
        plunderObjects[17 - index].SetActive(false);
        plunderObjects[index].SetActive(!plunderObjects[index].activeSelf);
    }

    /// <summary>Populate the original help lists by contribution.</summary>
    /// <param name="point">Resource under inspection.</param>
    /// <param name="attack">Which end of the path.</param>
    private void Team(ManorPoint point, bool attack)
    {
        var list = attack ? vm.AttackHelpers : vm.DefendHelpers;
        list.Clear();
        long target = attack ? point.attacker : point.owner;
        var helpers = point.helpers.Where(h => h.target == target).OrderByDescending(h => h.power);
        int power = 0;
        foreach (var helper in helpers)
        {
            list.Add(new VMManorHelper
            {
                DisplayName = Lord(helper.uid),
                Power = helper.power.ToString()
            });
            power += helper.power;
        }

        int offset = attack ? 24 : 27;
        int count = attack ? 30 : 32;
        var workers = target == 1 ? state.workers : state.rivals.Find(r => r.uid == target)?.workers;
        var ids = target == 1 ? point.workers : attack ? point.raiders : point.guards;
        int strength = workers?.Where(w => ids.Contains(w.id)).Sum(w => w.power) ?? 0;
        int rate = target == 1 ? point.cards * Excel.manorPlunderConfig[1].BattleCardRate : 0;
        plunderLabels[offset].text = strength.ToString();
        plunderLabels[offset + 1].text = power.ToString();
        plunderLabels[offset + 2].text = "+" + rate / 100 + "%";
        plunderLabels[count].text = (attack ? point.attackHelpers : point.defendHelpers)
            + "/" + Excel.manorPlunderConfig[1].ResHelpMax;
        plunderLabels[count + 1].text = power.ToString();
    }

    /// <summary>Bind the opposing sides and expose only actions owned by this visitor.</summary>
    /// <param name="point">Visible resource.</param>
    private void Detail(ManorPoint point)
    {
        bool home = visiting == 1;
        bool occupied = point.attacker != 0;
        bool defense = point.defendPower > 0 || home && point.workers.Count > 0;
        bool mine = point.attacker == 1;
        bool help = invitation != null;
        bool protectedPoint = point.protectUntil > state.now;
        plunderObjects[35].SetActive(home);
        plunderObjects[3].SetActive(occupied && !mine && !protectedPoint);
        plunderObjects[4].SetActive(!home && defense);
        plunderObjects[5].SetActive(home && !occupied && !protectedPoint);
        plunderObjects[6].SetActive(!home && !defense);
        plunderObjects[7].SetActive(protectedPoint);
        plunderObjects[34].SetActive(!help);
        plunderButtons[3].gameObject.SetActive(!home && (mine || !occupied && !protectedPoint));
        plunderButtons[4].gameObject.SetActive(mine || Share(point, point.attacker) != null);
        plunderButtons[5].gameObject.SetActive(home && defense || Share(point, point.owner) != null);
        plunderButtons[6].gameObject.SetActive(point.attackHelpers > 0);
        plunderButtons[7].gameObject.SetActive(point.defendHelpers > 0);
        plunderButtons[8].gameObject.SetActive(home && occupied);
        plunderButtons[9].gameObject.SetActive(!home && occupied && !mine && !protectedPoint);
        plunderButtons[10].gameObject.SetActive(!help);
        plunderLabels[3].text = CommonText.Get(mine ? Excel.TEXT_MANOR_ADJUST : Excel.TEXT_PLUNDER_ATTACK);
        plunderLabels[4].text = occupied ? Lord(point.attacker) : "";
        plunderLabels[5].text = point.attackPower.ToString();
        plunderLabels[6].text = Lord(point.owner);
        plunderLabels[7].text = point.defendPower.ToString();
        plunderLabels[10].text = help ? Format(Excel.TEXT_PLUNDER_HELP, Lord(invitation.helpTarget)) : "";
        plunderLabels[23].text = Lord(point.owner);
        plunderLabels[35].text = Format(Excel.TEXT_PLUNDER_BONUS, point.yieldRate / 100f);
        for (int i = 14; i <= 16; ++i)
            plunderObjects[i].SetActive(!home && point.yieldRate != 0);

        plunderLabels[34].text = point.helpProtect ? CommonText.Get(Excel.TEXT_PLUNDER_DENIED)
            : point.attackHelpers + "/" + Excel.manorPlunderConfig[1].HelperLimit;
        plunderObjects[29].SetActive(point.helpProtect);
        plunderObjects[30].SetActive(!point.helpProtect);
        plunderObjects[31].SetActive(point.helpProtect);
        plunderObjects[32].SetActive(!point.helpProtect);
        ProjectTeams(point);
    }

    /// <summary>Use the same two projections for a committed point and the detached quote.</summary>
    /// <param name="point">Current or projected team totals.</param>
    private void ProjectTeams(ManorPoint point)
    {
        plunderObjects[10].SetActive(point.attacker > 0 || visiting != 1);
        plunderObjects[11].SetActive(point.defendPower > 0 || visiting == 1);
        plunderLabels[11].text = Lord(point.attacker > 0 ? point.attacker : 1);
        plunderLabels[12].text = point.attackPower.ToString();
        labels[9].text = point.defendPower.ToString();
        Team(point, true);
        Team(point, false);
    }

    /// <summary>Rebind the current territory and the player's own shared jobs separately.</summary>
    private void RefreshTerritory()
    {
        bool home = visiting == 1;
        var points = VisiblePoints(state);
        plunderObjects[0].SetActive(state.level < Excel.manorPlunderConfig[1].LootOpenLevelLimit);
        plunderObjects[1].SetActive(!home);
        plunderObjects[2].SetActive(!home);
        plunderObjects[33].SetActive(!home);
        plunderLabels[18].text = Lord(visiting);
        plunderLabels[19].text = Lord(visiting);
        labels[0].text = Format(Excel.TEXT_MANOR_LEVEL, home
            ? state.level : state.rivals.Find(r => r.uid == visiting).level);
        actions[1].gameObject.SetActive(home);
        actions[2].interactable = home;
        campaignButton.gameObject.SetActive(home);
        mysticButton.gameObject.SetActive(home);
        RefreshQueueRows();
        for (int i = 0; i < locations.Length; ++i)
        {
            var point = points.Find(p => p.index == i);
            locations[i].gameObject.SetActive(point != null);

            if (point == null)
                continue;

            var def = Excel.manorResourceConfig[point.defId];
            resources[i].sprite = Art(def.Icon);
            levels[i].text = Format(Excel.TEXT_MANOR_LEVEL, def.Level);
            bool defend = point.defendPower > 0 || home && point.workers.Count > 0;
            bool attack = point.attacker > 0;
            defenderPower[i].transform.parent.gameObject.SetActive(defend);
            plunderObjects[17 + i].SetActive(attack);
            plunderObjects[23 + i].SetActive(point.helpProtect);
            plunderLabels[36 + i].text = point.attackPower.ToString();
            defenderPower[i].text = point.defendPower.ToString();
            times[i].transform.parent.gameObject.SetActive(attack || defend);
            Carrier(carriers[i], defend, point, false);
            Carrier(attackers[i], attack, point, true);
        }

        if (Point() != null && (pages[(int)Page.Detail].activeSelf || pages[(int)Page.Workers].activeSelf))
            Detail(Point());
        if (pages[(int)Page.Loot].activeSelf)
            RefreshRivals();
        if (pages[(int)Page.Log].activeSelf)
            RefreshLogs();
    }

    /// <summary>Run the matching original clip for the worker on each side.</summary>
    /// <param name="graphic">Authored carrier.</param>
    /// <param name="visible">Side present.</param>
    /// <param name="point">Contested resource.</param>
    /// <param name="attack">Travel toward the opposite endpoint.</param>
    private void Carrier(SkeletonGraphic graphic, bool visible, ManorPoint point, bool attack)
    {
        graphic.gameObject.SetActive(visible);
        if (!visible)
            return;

        int worker = Excel.manorGlobalConfig[1].DefaultWorkerTemplate;
        if ((attack ? point.attacker : point.owner) == 1 && point.workers.Count > 0)
            worker = state.workers.First(w => w.id == point.workers[0]).defId;

        string model = Excel.manorWorkerConfig[worker].Model.Split('/')[0];
        var skeleton = models.FirstOrDefault(value => value.skeletonJSON.name == model + ".skel");
        if (skeleton && graphic.skeletonDataAsset != skeleton)
        {
            graphic.skeletonDataAsset = skeleton;
            graphic.Initialize(true);
            graphic.AnimationState.SetAnimation(0,
                attack ? ManorAnimationNames.backward : ManorAnimationNames.forward, true);
        }
    }

    /// <summary>Format the stationary tie separately from a completed delivery.</summary>
    /// <param name="point">Active queue.</param>
    /// <param name="now">Monotonic presentation clock.</param>
    /// <returns>Time until delivery.</returns>
    private static string Remaining(ManorPoint point, long now)
    {
        return point.endTime == 0 ? CommonText.Get(Excel.TEXT_PLUNDER_DRAW) : Duration(point.endTime - now);
    }

    /// <summary>Advance only labels, leaving all transfers to the village transaction.</summary>
    /// <param name="now">Presentation time.</param>
    private void TickContest(long now)
    {
        if (pages[(int)Page.Loot].activeSelf)
        {
            plunderLabels[0].text = now < state.searchAt ? Duration(state.searchAt - now) : "";
            plunderButtons[2].interactable = now >= state.searchAt;
        }

        if (pages[(int)Page.Detail].activeSelf && Point() is ManorPoint point)
        {
            plunderLabels[8].text = Format(Excel.TEXT_PLUNDER_PROTECT, Duration(point.protectUntil - now));
            if (plunderObjects[7].activeSelf && point.protectUntil <= now)
            {
                plunderObjects[7].SetActive(false);
                if (visiting != 1)
                    plunderButtons[point.attacker > 1 ? 9 : 3].gameObject.SetActive(true);
            }
        }

        for (int i = 0; i < state.queues.Count; ++i)
        {
            var job = state.queues[i];
            string remaining = Remaining(job, now);
            vm.QueueRows[i].Remaining = remaining;
            if (job.id == recallPoint && job.owner == recallOwner)
                labels[29].text = Format(Excel.TEXT_MANOR_REMAIN, remaining);
        }
    }

    /// <summary>Render the committed history without granting anything on read.</summary>
    private void RefreshLogs()
    {
        vm.Logs.Clear();
        foreach (var result in state.results.OrderByDescending(r => r.time))
        {
            long uid = result.owner == 1 ? result.attacker : result.owner;
            bool won = result.winner == (result.helpTarget > 0 ? result.helpTarget : 1);
            int title = result.helpTarget > 0 ? (won ? Excel.TEXT_PLUNDER_SUPPORTED : Excel.TEXT_PLUNDER_LOST)
                : result.owner == 1 ? Excel.TEXT_PLUNDER_DEFEND
                    : won ? Excel.TEXT_PLUNDER_SUCCESS : Excel.TEXT_PLUNDER_FAILURE;
            vm.Logs.Add(new VMManorLog
            {
                DisplayName = Lord(uid),
                TitleText = CommonText.Get(title),
                Description = Format(Excel.TEXT_PLUNDER_WIN, Lord(result.winner),
                    Local(Excel.manorItemConfig[result.itemId].Name), result.amount),
                Elapsed = Duration(state.now - result.time),
                jump = uid > 1 && state.rivals.Any(r => r.uid == uid),
                JumpClick = button => Visit(uid),
                resourceId = result.defId
            });
        }
    }
}
