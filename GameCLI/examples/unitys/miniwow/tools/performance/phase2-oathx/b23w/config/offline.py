"""Exercise the shipping managed parser with actual generated classes, without starting Unity."""
import csv, hashlib, json, os, subprocess as sp, sys, zipfile
from pathlib import Path
here = Path(__file__).resolve().parent
batch = here.parent
project = batch.parents[3]
source = project / "client/Assets/Scripts/GamePlugin.cs"
ed = Path("D:/Program Files/Unity 2022.3.61f1/Editor/Data")
check = batch / "raw" / ("parser" + sys.argv[1])
check.mkdir()
snapshot = Path("D:/mwb23w/client")
bee = next((snapshot/"Library/Bee/artifacts").glob("*P.dag/Assembly-CSharp.rsp"))
lines = [x for x in bee.read_text(encoding="utf-8-sig").splitlines()
         if not x.startswith(("-out:", "-refout:", "-target:", '"Assets/Scripts/GamePlugin.cs"'))]
exe = check / "check.exe"
rsp = check / "check.rsp"
rsp.write_text("\n".join(lines + ["-target:exe","-main:ConfigCheck",str(source),str(here/"ConfigCheck.cs"),"-out:"+str(exe)]))
with (check/"compile.log").open("x") as log:
    sp.run([ed/"NetCoreRuntime/dotnet.exe",ed/"DotNetSdkRoslyn/csc.dll","@"+str(rsp)],
           cwd=snapshot,stdout=log,stderr=sp.STDOUT,check=True)
env = dict(os.environ,MONO_PATH=str(snapshot.parent/"A1/Audit_Data/Managed"))
with (check/"mono.log").open("x") as log:
    sp.run([sys.executable,project/"tools/save-db/mono64.py",ed/"MonoBleedingEdge",exe,
            project/"client/Assets/Data/Jsons/Excels",check/"values.tsv"],env=env,stdout=log,stderr=sp.STDOUT,check=True)
with zipfile.ZipFile(batch.parent/"async23a/raw/sync2.zip") as z:
    values = sorted(z.read("values.tsv").decode().splitlines())
assert values == sorted((check/"values.tsv").read_text().splitlines())
assert len(values)==143 and sum(int(x.split("\t")[1]) for x in values)==102291
print(hashlib.sha256(source.read_bytes()).hexdigest(),len(values),"tables match")
