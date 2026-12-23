"""Replay the original/candidate source methods through the actual VList and grid synchronizer."""
from pathlib import Path
import hashlib
import subprocess
import tempfile

here = Path(__file__).resolve().parent
client = here.parents[4] / 'client'
widget = client / 'LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs'
ext = client / 'LocalPackages/com.oathx.widget.extension/Runtime/Scripts'
sync = ext / 'Syncs/SyncFancyGridScrollView.cs'
grid = ext / 'Components/FancyGridScrollView.cs'
old = here / 'UIBattleDeployment.cs.before'
new = client / 'Assets/Scripts/Systems/Battle/UI/UIBattleDeployment.cs'
for f in [widget, sync, grid, old, new]:
    print(f.name, hashlib.sha256(f.read_bytes()).hexdigest(), flush=True)

def section(f, a, b):
    src = f.read_text(encoding='utf-8-sig')
    start = src.index(a)
    return src[start:src.index(b, start)]

program = r'''
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;

class VM { public static implicit operator bool(VM v) => v != null; }
class VMBattleDeploymentHero : VM
{
    public int heroId;
    public string Half, CardFrame, NameBacking, TradeIcon, NameText, Power, Level;
    public bool FirstStar, SecondStar, ThirdStar, Selected;
}
interface ISyncAction {}
class Component {}
class Property {}
class FancyGridScrollView : Component
{
    public VM[] rows;
    public int calls;
    public void UpdateContents(IList<VM> contents) { rows = contents.ToArray(); ++calls; }
'''
program += section(grid, '        protected IList<VM> items', '        /// <summary>')
program += section(grid, '        public virtual void Add(', '        public bool UpdateSelection')
program += '\n}\n'
program += section(widget, '    public enum ContainerOpCode', '    [Binding(typeof(ScrollRect))]')
program += section(sync, '    public class SyncFancyGridScrollView', '    public delegate bool FancyGridClick')
program = program.replace('public interface IContainer', 'interface IContainer').replace('public class VList', 'class VList')
program = program.replace('public delegate void ContainerChanged', 'delegate void ContainerChanged').replace(
    'public class SyncFancyGridScrollView', 'class SyncFancyGridScrollView')
program += r'''
class Page
{
    class Model
    {
        public FancyGridScrollView grid = new FancyGridScrollView();
        VList<VMBattleDeploymentHero> heroes;
        public VList<VMBattleDeploymentHero> Heroes
        {
            get { return heroes; }
            set { heroes = value; new SyncFancyGridScrollView().Sync("heroes", heroes, null, grid); }
        }
    }
    class Data
    {
        public int level = 10, star = 2, power, NameTextID, Trade;
        public string TradeIconPath = "icon";
    }
    class Village
    {
        public Village heroes => this;
        public int count = 29;
        public int[] GetHeroIds() => Enumerable.Range(1, count).ToArray();
        public Data Find(int id) => Config.Excel.blacksmithHeroConfig[id];
        public Data CaptureAttributes(int id) => Find(id);
    }
    static class Config
    {
        public static class Excel
        {
            public static Data[] blacksmithHeroConfig = Enumerable.Range(0, 31).Select(
                x => new Data {Trade = x % 5, NameTextID = x, power = x % 7}).ToArray();
        }
    }
    static class BattleDeploymentEntity { public static bool HasResources(int id) => id != 6; }
    static class CommonText { public static string Get(int id) => id.ToString(); }
    enum BattleDeploymentTradeFilter { All = -1 }
    BattleDeploymentTradeFilter filter = BattleDeploymentTradeFilter.All;
    int Appearance(int id) => id;
    static string[] halfPaths = Enumerable.Range(0, 31).Select(i => i.ToString()).ToArray();
    static string[] nameBackingPaths = halfPaths, cardFramePaths = halfPaths;
    static Village village = new Village();
    Model vm = new Model { Heroes = new VList<VMBattleDeploymentHero>() };
'''
for file, name in [(old, 'Before'), (new, 'After')]:
    program += section(file, '    private void RefreshHeroes', '    /// <summary>Checks exact').replace('RefreshHeroes', name)
program += r'''
    static void Main()
    {
        var a = new Page();
        var b = new Page();
        var json = new JsonSerializerOptions { IncludeFields = true };
        int iterations = 0;
        void Compare(int role, params int[] deployed)
        {
            a.filter = b.filter = (BattleDeploymentTradeFilter)role;
            a.Before(deployed);
            b.After(deployed);
            object[] actual = b.vm.grid.rows;
            object[] expected = a.vm.grid.rows;
            if (JsonSerializer.Serialize(actual, json) != JsonSerializer.Serialize(expected, json)
                || !b.vm.grid.rows.SequenceEqual(b.vm.Heroes.ToArray()))
                throw new Exception("content mismatch");
            Console.WriteLine($"case={++iterations} role={role} total={village.count} rows={actual.Length} "
                + $"oldGridUpdates={a.vm.grid.calls} newGridUpdates={b.vm.grid.calls}");
            a.vm.grid.calls = b.vm.grid.calls = 0;
        }
        a.vm.grid.calls = b.vm.grid.calls = 0;
        Compare(-1, 1, 4);
        Compare(-1, 2, 4);
        Config.Excel.blacksmithHeroConfig[1].star++;
        Compare(-1, 2, 4);
        Config.Excel.blacksmithHeroConfig[2].level++;
        Compare(-1, 2, 4);
        Config.Excel.blacksmithHeroConfig[3].power += 10;
        Compare(-1, 2, 4);
        for (int i=0; i<5; i++) Compare(i, i+1, 10);
        Compare(-1);
        village.count = 0;
        Compare(-1);
        village.count = 3;
        Compare(4);
        Compare(-1, 1);
        Console.WriteLine($"PASS {iterations} projection and order checks");
    }
}
'''
with tempfile.TemporaryDirectory(prefix='p123a-grid-') as tmp:
    tmp = Path(tmp)
    (tmp / 'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                                    '<TargetFramework>net10.0</TargetFramework><LangVersion>9.0</LangVersion>'
                                    '</PropertyGroup></Project>')
    (tmp / 'Test.cs').write_text(program)
    subprocess.run(['dotnet', 'run', '-c', 'Release'], cwd=tmp, check=True)
