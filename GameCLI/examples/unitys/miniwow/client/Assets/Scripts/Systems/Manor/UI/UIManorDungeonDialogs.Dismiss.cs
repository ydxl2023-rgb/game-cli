using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Recruitment capacity, worker inspection and release confirmation.</summary>
public sealed partial class UIManorDungeonDialogs
{
    /// <summary>Population and recall captions.</summary>
    [SerializeField]
    private Text[] fireLabels;

    /// <summary>Source worker list quality backgrounds.</summary>
    [SerializeField]
    private Sprite[] fireFrames;

    /// <summary>Worker instance selected in this roster revision.</summary>
    private ManorWorkerState selectedWorker;

    /// <summary>Project the original capacity and release dialogs.</summary>
    /// <param name="page">Current confirmation or roster.</param>
    private void ReleaseView(MysticPage page)
    {
        var manor = snapshot.manor;
        int used = manor.workers.Sum(w => Excel.manorWorkerConfig[w.defId].PersonNum);
        int incoming = Excel.manorWorkerConfig[snapshot.run.cells[target].workerId].PersonNum;
        int need = used + incoming - manor.population;
        if (page == MysticPage.FireList)
        {
            fireLabels[0].text = used + "/" + manor.population;
            fireLabels[1].gameObject.SetActive(need > 0);
            fireLabels[1].text = string.Format(CommonText.Get(Excel.TEXT_MYSTIC_FIRE_NEED), need);
            actions.First(a => a.name == "deployBtn").interactable = need <= 0;
            vm.Dismissals.Clear();
            foreach (var person in manor.workers.OrderBy(w => w.power)
                .ThenBy(w => Excel.manorWorkerConfig[w.defId].Quality).ThenBy(w => w.id))
            {
                var cfg = Excel.manorWorkerConfig[person.defId];
                vm.Dismissals.Add(new VMManorDungeonDismiss
                {
                    FrameArt = Path(fireFrames[cfg.Quality]),
                    Portrait = Path(Art(cfg.Head)),
                    WorkerName = Local(cfg.Name),
                    WorkerLevel = string.Format(CommonText.Get(Excel.TEXT_MANOR_LV), person.level),
                    Growth = string.Format(CommonText.Get(Excel.TEXT_MANOR_GROW), person.talent),
                    Population = string.Format(CommonText.Get(Excel.TEXT_MANOR_PERSON), cfg.PersonNum),
                    DetailBtnClick = button => ChooseWorker(person, true),
                    FireBtnClick = button => ChooseWorker(person, false)
                });
            }
        }
        else if (page == MysticPage.Recall)
        {
            var point = manor.queues.First(p => p.workers.Contains(selectedWorker.id));
            fireLabels[2].text = CommonText.Get(Excel.TEXT_MYSTIC_FIRE_RECALL);
            StartCoroutine(RecallTime(point.endTime));
        }
        else
        {
            confirmation[1].text = CommonText.Get(Excel.TEXT_MYSTIC_CANCEL);
            confirmation[2].text = CommonText.Get(Excel.TEXT_MYSTIC_CONFIRM);
            confirmation[0].text = page == MysticPage.Fire
                ? string.Format(CommonText.Get(Excel.TEXT_MYSTIC_FIRE_PROMPT), need)
                : string.Format(CommonText.Get(Excel.TEXT_MYSTIC_FIRE_REWARD),
                    Local(Excel.manorWorkerConfig[selectedWorker.defId].Name),
                    HomeVillageEntity.MysticDismissReward(selectedWorker));
        }
    }

    /// <summary>Show remaining dispatch time during recall confirmation.</summary>
    /// <param name="deadline">Absolute delivery time in milliseconds.</param>
    /// <returns>One update per second.</returns>
    private IEnumerator RecallTime(long deadline)
    {
        while (true)
        {
            long ms = Math.Max(0, deadline - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            var time = TimeSpan.FromSeconds((ms + 999) / 1000).ToString(@"hh\:mm\:ss");
            fireLabels[3].text = string.Format(CommonText.Get(Excel.TEXT_MANOR_REMAIN), time);
            yield return new WaitForSecondsRealtime(1);
        }
    }

    /// <summary>Choose the original conditional confirmation sequence.</summary>
    /// <param name="person">Permanent worker to inspect or release.</param>
    /// <param name="inspect">Show details without modifying the roster.</param>
    /// <returns>Whether this click was handled.</returns>
    private bool ChooseWorker(ManorWorkerState person, bool inspect)
    {
        selectedWorker = person;
        bool assigned = snapshot.manor.queues.Any(point => point.workers.Contains(person.id));
        Invalidate(snapshot, inspect ? MysticPage.Inspect : assigned ? MysticPage.Recall : MysticPage.Dismiss, target);

        return true;
    }

    /// <summary>Retain the original rescue cell and both observed revisions.</summary>
    /// <param name="control">Active source button.</param>
    private void ReleaseClick(string control)
    {
        bool confirm = control == "confirmBtn";
        if (current == MysticPage.Fire && confirm)
            Invalidate(snapshot, MysticPage.FireList, target);
        else if (current == MysticPage.Recall || current == MysticPage.Inspect
        || current == MysticPage.Dismiss && !confirm)
            Invalidate(snapshot, confirm ? MysticPage.Dismiss : MysticPage.FireList, target);
        else
        {
            bool fire = current == MysticPage.Dismiss;
            Send(new ReqManorExplore
            {
                page = MysticPage.Fire,
                control = fire ? MysticControl.FireBtn : control == "deployBtn"
                ? MysticControl.DeployBtn : MysticControl.CancelBtn,
                workerId = fire ? selectedWorker.id : 0,
                index = target,
                revision = snapshot.revision,
                manorRevision = snapshot.manor.revision
            });
        }
    }
}
