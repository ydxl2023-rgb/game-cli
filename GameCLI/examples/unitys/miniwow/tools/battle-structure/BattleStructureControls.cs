using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Targets repeated native stage/member controls by their real frozen identity.</summary>
public static class BattleStructureControls
{
    /// <summary>Chooses the actual fixed-stage row without invoking its VM or business request.</summary>
    public static string Stage(int stageId)
    {
        var row = UnityEngine.Object.FindObjectsOfType<UIBattleStage>().Single(value => value.vm.stageId == stageId);
        var button = row.GetComponentsInChildren<Button>().Single(value => value.name == "SelectClick");
        bool accepted = MiniwowHospitalProbe.ClickButton(button);

        return JsonConvert.SerializeObject(new { accepted, stageId, native = button.GetInstanceID() });
    }

    /// <summary>Chooses one original member button by the frozen owned hero identity.</summary>
    public static string Member(int heroId)
    {
        var passage = UnityEngine.Object.FindObjectOfType<BattlePassageView>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var report = (FightReport)typeof(BattleGatheringView).GetField("deployedReport", flags).GetValue(passage.GetComponent<BattleGatheringView>());
        var controls = (Button[])typeof(BattleGatheringView).GetField("partyControls", flags).GetValue(passage.GetComponent<BattleGatheringView>());
        var ordered = report.formation.OrderBy(value => value.displayOrder).ToArray();
        int lane = Array.FindIndex(ordered, value => value.GetMembers().Any(member => member.ownedHeroId == heroId));
        int slot = Array.FindIndex(ordered[lane].GetMembers(), value => value.ownedHeroId == heroId);
        var button = controls[lane * 5 + slot];
        bool accepted = MiniwowHospitalProbe.ClickButton(button);

        return JsonConvert.SerializeObject(new { accepted, heroId, lane, slot, native = button.GetInstanceID() });
    }
}
