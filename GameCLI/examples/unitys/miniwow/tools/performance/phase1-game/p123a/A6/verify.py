"""Compare the checked-in service methods in isolation. Run in pwsh 7; no Editor or game session."""
from pathlib import Path
import sys, hashlib, subprocess, json, tempfile
base = Path(__file__).resolve().parent
client = base.parents[4] / "client"
scripts = client / "Assets/Scripts"
building = scripts / "Systems/Building"
tables = client / "Assets/Data/Jsons/Excels"

def get_source(path):
    text = path.read_text(encoding="utf-8-sig")
    fingerprints[str(path)] = hashlib.sha256(path.read_bytes()).hexdigest()
    return text

def select(body, first, last):
    start = body.index(first)
    return body[start:body.index(last,start)]

def extract(entity):
    header = select(entity, 'public sealed class BuildingEntity', '    /// <summary>Reads all original feature')
    queries = select(entity, '    public BuildingService GetService(', '    /// <summary>Revalidates the complete')
    restore = select(entity, '    internal void Restore(', '    /// <summary>Combines each target')
    return 'using System;\nusing System.Linq;\nusing UnityEngine;\nusing System.Collections.Generic;\n' + header + queries + restore + '}\n'

def run(tag, original):
    target = base / tag
    target.mkdir()
    with tempfile.TemporaryDirectory(prefix='mwservices-') as tmp:
        tmp = Path(tmp)
        source = base / 'source'
        entity = source / 'BuildingEntity.cs.txt' if original else building / 'BuildingEntity.cs'
        service = source / 'BuildingService.cs.txt' if original else building / 'BuildingService.cs'
        (tmp/'BuildingEntity.cs').write_text(extract(get_source(entity)), encoding='utf-8')
        (tmp/'BuildingService.cs').write_text(get_source(service), encoding='utf-8')
        if not original:
            hospital = get_source(scripts/'Systems/Hospital/HospitalSystem.cs')
            fields = select(hospital, '    private Action<bool> openingRequest;', '    /// <summary>Owned treatment clock')
            opening = select(hospital, '    private void OpenHospital()', '    /// <summary>Initializes the production page')
            test = get_source(base/'OpenChecks.cs.inc').replace('// OPEN_METHOD', fields + opening)
            (tmp/'OpenChecks.cs').write_text(test, encoding='utf-8')
        (tmp/'Check.cs').write_text(get_source(base/'Check.cs.inc'), encoding='utf-8')
        (tmp/'Excel.cs').write_text(get_source(scripts/'Config/common/Excel.cs'),encoding='utf-8')
        for name in ['HomeBuildingGoods','HomeBuildingItem','HomeBuildingLevel']:
            path = scripts / ('Config/client/' + name + 'Config.cs')
            model = get_source(path).split('    public sealed partial class Excel')[0] + '}\n'
            (tmp/(name+'.cs')).write_text(model, encoding='utf-8')
            get_source(tables / (name+'Config.bytes'))
        (tmp/'service.csproj').write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <DefineConstants>""" + ('ORIGINAL' if original else 'INDEXED') + """</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Newtonsoft.Json" HintPath="$(MSBuildSDKsPath)/../Newtonsoft.Json.dll" />
  </ItemGroup>
</Project>""")
        (target/'inputs.json').write_text(json.dumps(fingerprints,indent=2))
        with (target/'test.log').open('w',encoding='utf-8') as output:
            subprocess.run(['dotnet','run','-c','Release','--',tables,target],cwd=tmp,stdout=output,stderr=subprocess.STDOUT,check=True)
        print((target/'test.log').read_text())
        print('matrix sha256',hashlib.sha256((target/'rows.csv').read_bytes()).hexdigest())

if __name__=='__main__':
    fingerprints = {}
    assert sys.argv[1].isalnum() and sys.argv[2] in ('original','candidate')
    run(sys.argv[1],sys.argv[2]=='original')
