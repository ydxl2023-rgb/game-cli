
internal static partial class Probe
{
    static void Statues()
    {
        var v = new HomeVillageEntity();
        TaskCollectionEntity.claimed = true;
        v.state.lastTotemId = 9007199254740992L;
        Check(!v.statueUnlocked, "closed");
        Check(!v.state.GiveTotems(Excel.towerItemConfig[71301],1,"bad"),"preview refused");
        foreach (int id in new[] {61507,62001,62201})
            Check(v.Grant(Excel.taskConfig[id]) && v.Grant(Excel.taskConfig[id]), "claim");
        var bag = v.ReadTotems();
        Check(bag.Select(s=>s.defId).SequenceEqual(new[]{10102,20102,30102}), "fixed drops");
        long a = bag[0].id, b = bag[1].id, c = bag[2].id;
        long Count(int id) => v.StatueProgressFor(Excel.taskConfig[id]);
        Check(Count(61505)==0 && !v.ReplaceTotem(0,2,a), "wrong part");
        Check(v.ReplaceTotem(0,1,a) && !v.ReplaceTotem(0,2,b) && Count(61505)==1, "revision");
        Check(v.ReplaceTotem(1,2,b) && Count(62002)==2 && !v.ReplaceTotem(2,2,b), "equip");
        Check(!v.DecomposeTotems(2,new List<long>{c,a}) && !v.DecomposeTotems(2,new List<long>{c,c}), "atomic");
        Check(!v.PromoteTotem(2,a) && !v.StrengthenStatue(2,0), "empty");
        v.state.items[70043]=19;
        Check(!v.StrengthenStatue(2,1), "short");
        v.state.items[70043]=20;
        Check(v.StrengthenStatue(2,1) && v.Count(70043)==0 && Count(61802)==1, "exact");
        Check(v.DecomposeTotems(3,new List<long>{c}) && !v.DecomposeTotems(3,new List<long>{c}), "return once");
        long refund = v.Count(70043);
        Check(refund==Excel.totemConfig[30102].DisassemblyAmount && v.StrengthenStatue(4,0) && v.Count(70043)==34, "quick short");
        v.state.items[70043]+=6; Check(v.StrengthenStatue(5,0), "quick exact"); Check(v.StatuePartId(2)==20002 && v.StatuePartId(1)==10003 && Count(62402)==3, "priority");
        Check(!v.StrengthenStatue(6,0) && !v.StrengthenStatue(4,1), "exhausted");
        v.state.items[70044]=100;
        for(int q=3;q<=15;q++)
        {
            long rev=v.statueRevision;
            Check(v.PromoteTotem(rev,a) && !v.PromoteTotem(rev,a), "promote once");
            Check(v.state.totems[a].defId==10100+q && Count(62402)==3,"promotion accounting");
        }
        Check(!v.PromoteTotem(v.statueRevision,a) && v.Count(70044)==35, "cap");
        string rolls=JsonConvert.SerializeObject(v.state.totems[a].attrList);
        v.Reload();
        Check(!v.state.RestoreStatues() && rolls==JsonConvert.SerializeObject(v.state.totems[a].attrList),"reload");
        v.state.totems[a].attrList.Clear();
        Check(v.state.RestoreStatues() && !v.state.RestoreStatues() && rolls==JsonConvert.SerializeObject(v.state.totems[a].attrList), "migration");
        Check(v.state.GiveTotems(Excel.towerItemConfig[610102],2,"fixture"),"same definition");
        long last=v.state.lastTotemId;
        Check(v.ReplaceTotem(v.statueRevision,1,last-1) && v.ReplaceTotem(v.statueRevision,1,last),"replace");
        Check(v.StatuePartId(1)==10003 && !v.state.totems[a].inStatue && Count(62202)==2, "retain");
        Check(v.DecomposeTotems(v.statueRevision,new List<long>{a,last-1}) && v.state.lastTotemId==last, "batch");
        v.state.items[70043]=100000000;
        Check(v.StrengthenStatue(v.statueRevision,0) && !v.CanStrengthenStatue(0) && Count(62402)==798,"level cap");
        foreach(var row in Excel.totemConfig.Values)
        {
            var seal=new TotemInstance{id=last,receipt="fixture",defId=row.ID};
            Check(HomeVillageSave.FillAffixes(seal) && HomeVillageSave.FillAffixes(seal),"chain "+row.ID);
        }
        Console.WriteLine(JsonConvert.SerializeObject(new { definitions=Excel.totemConfig.Count, rolls, refund,
            v.state.statueParts, v.state.statueUpgrades, v.state.statueRevision, last }));
    }
}

