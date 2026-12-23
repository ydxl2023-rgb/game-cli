"""Standalone comparison of the two actual path algorithms. No Unity or database operations."""
import hashlib
import json
from pathlib import Path
import re
import subprocess
import tempfile

here = Path(__file__).resolve().parent
assets = here.parents[4] / 'client/Assets'
config = assets / 'Data/Jsons/Excels/HeroAbilityConfig.bytes'
prefab = assets / 'Data/Widgets/Hero/UIHero.prefab'
old = here / 'UIHero.cs.before'
new = assets / 'Scripts/Systems/Hero/UI/UIHero.cs'
for path in [config, prefab, old, new]:
    print(path.name, hashlib.sha256(path.read_bytes()).hexdigest(), flush=True)
text = prefab.read_text(encoding='utf-8-sig')
def array(name):
    return re.search(f'^  {name}:\n((?:  - .+\n)+)', text, re.M).group(1).split('  - ')[1:]

before = old.read_text()
after = new.read_text()
program = '''
using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
class Test
{
    private class Ability { public string Icon; }
    private static IReadOnlyDictionary<int, Ability> heroAbilityConfig;
'''
for field in ('backgrounds', 'qualities', 'trades'):
    paths = [p.strip() for p in array(field)]
    program += '    private static string[] ' + field + ' = ' + json.dumps(paths).replace('[', '{').replace(']', '}') + ';\n'
program += after[after.index('    private static readonly ConditionalWeakTable'):after.index('    /// <summary>Deployed horizontal')]
program += after[after.index('    private sealed class DetailArt'):after.index('    /// <summary>Moves both rosters')]
program += '''
    private static string[] Updated()
    {
        var art = detailArt.GetOrCreateValue(heroAbilityConfig);
        return art.Paths(backgrounds, qualities, trades);
    }
    private static IEnumerable<string> Baseline()
    {
'''
program += before[before.index('        var icons = heroAbilityConfig'):before.index('        foreach (string path in backgrounds')]
program += '        return ' + re.search('foreach \\(string path in (backgrounds.+?)\\)\n', before).group(1) + ';\n'
program += '''
    }

    static void Check()
    {
        if (!Baseline().SequenceEqual(Updated()) || !ReferenceEquals(Updated(), Updated()))
            throw new InvalidOperationException("mismatch or no reuse");
    }

    static void Measure()
    {
        int checksum = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int j = 0; j < 1000; j++)
            foreach (var item in Baseline())
                checksum += item.Length;
        long middle = GC.GetAllocatedBytesForCurrentThread();
        for (int j = 0; j < 1000; j++)
            foreach (var item in Updated())
                checksum -= item.Length;
        long end = GC.GetAllocatedBytesForCurrentThread();
        if (checksum != 0)
            throw new InvalidOperationException();
        Console.WriteLine($"path preparation only, n=1000 beforeB={middle-start} afterB={end-middle}");
    }

    static void Main()
    {
        var skills = new Dictionary<int, Ability>();
        foreach (string line in System.IO.File.ReadAllLines("skills.txt"))
            skills.Add(skills.Count, new Ability { Icon = line });
        heroAbilityConfig = skills;
        Check();
        var original = Updated();
        backgrounds = backgrounds.ToArray();
        if (!ReferenceEquals(original, Updated()))
            throw new InvalidOperationException("mismatch across instances");
        Console.WriteLine($"Config rows={skills.Count} ordered paths={original.Length} passed");
        Measure();
        Measure();
        heroAbilityConfig = new Dictionary<int, Ability>();
        Check();
        heroAbilityConfig = skills;
        Check();
        if (!ReferenceEquals(original, Updated()))
            throw new InvalidOperationException("configuration identity");
        trades[0] = backgrounds[0];
        Check();
        if (ReferenceEquals(original, Updated()))
            throw new InvalidOperationException("prefab replacement");
        Console.WriteLine("PASS config replacement, restore and prefab path edit");
    }
}
'''
with tempfile.TemporaryDirectory(prefix='p123a-order-') as tmp:
    tmp = Path(tmp)
    (tmp / 'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                                    '<TargetFramework>net10.0</TargetFramework><LangVersion>9.0</LangVersion>'
                                    '</PropertyGroup></Project>')
    (tmp / 'Test.cs').write_text(program)
    icons = [s['Icon'] for s in json.loads(config.read_text(encoding='utf-8-sig'))['data'].values()]
    (tmp / 'skills.txt').write_text('\n'.join(icons))
    subprocess.run(['dotnet', 'run', '-c', 'Release'], cwd=tmp, check=True)
