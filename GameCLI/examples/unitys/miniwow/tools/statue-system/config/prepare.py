"""Run the Miniwow UnityCLI Excel service offline, without opening an Editor session."""
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys

from openpyxl import Workbook, load_workbook

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"
CONFIG = ROOT / "config"
sys.path.insert(0, str(ROOT / "tools/explore-system/configuration"))
from prepare_regions import encode


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None


def read(path, name):
    book = load_workbook(path, read_only=True)
    sheet = book[name]
    sheet.reset_dimensions()
    rows = list(sheet.values)
    book.close()
    return rows


def run_provider(work):
    provider = CLIENT / "LocalPackages/com.oathx.unitycli/Editor"
    source = provider / "Services/UnityCliExcelService.cs"
    request = provider / "Bridge/UnityCliBridgeRequest.cs"
    dtos = provider / "Bridge/UnityCliBridgeDtos.cs"
    dto = dtos.read_text(encoding="utf-8-sig")
    head = dto.rindex("    [Serializable]", 0, dto.index("public sealed class ExcelData"))
    tail = dto.rindex("    [Serializable]", 0, dto.index("public sealed class TerrainResult"))
    (work/"ExcelData.cs").write_text("using System; namespace Oathx.UnityCLI.Editor {\n"+dto[head:tail]+"}")
    host = Path(__file__).with_name("Provider.cs")
    project = work/"Provider.csproj"
    project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
<ImplicitUsings>enable</ImplicitUsings><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
<ItemGroup>
<Reference Include="Newtonsoft.Json"><HintPath>$(MSBuildSDKsPath)/../Newtonsoft.Json.dll</HintPath></Reference>
<Compile Include="{source.as_posix()}"/>
<Compile Include="{request.as_posix()}"/>
<Compile Include="{host.as_posix()}"/><Compile Include="ExcelData.cs"/>
</ItemGroup></Project>""", encoding="utf8")
    subprocess.run(["dotnet", "run", "--project", str(project), "-c", "Release", "--", str(work)],
                   cwd=CLIENT, check=True)
    return {p.name: digest(p) for p in (host, source, request, dtos)}


def add_schema(book, name, rows):
    page = book[name] if name in book.sheetnames else book.create_sheet(name)
    types = {int: "int", str: "string", list: "List<int>"}
    for column, (key, value) in enumerate(rows[0].items(), 1):
        for index, field in enumerate([key, key, types[type(value)]], 1):
            cell = page.cell(index, column)
            if cell.value is None:
                cell.value = field
            assert cell.value == field, (name, column, cell.value, field)
    page.freeze_panes = "B4"


def stage(data, seals, material, shared, chapter, write):
    work = CLIENT / "Library/GameCLI/StatueSystem/config" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S-%f")
    work.mkdir(parents=True)
    print(work, flush=True)
    paths = {name: "prop" + name + ".xlsx" for name in ("Tower", "Statue", "Task", "FunctionSystem",
                                                         "HomeBuilding", "CommonText")}
    before = {p: digest(CONFIG/p) for p in paths.values()}
    for file, checksum in before.items():
        if checksum:
            shutil.copyfile(CONFIG/file, work/file)
    sheets = {}
    plan = dict(sheets=sheets)
    expected = {}
    schema = Workbook()
    schema.remove(schema.active)
    for name, rows in {**data, "Totem": seals}.items():
        file = paths["Tower" if name == "Totem" else "Statue"]
        add_schema(schema, name, rows)
        values = [{k: encode(v) for k, v in row.items()} for row in rows]
        if before[file]:
            old = read(work/file, name)
            fields = old[1]
            assert list(fields) == list(values[0])[:len(fields)], name
            for prev, current in zip(old[3:], values, strict=True):
                assert tuple(current[k] for k in fields) == prev, (name, prev[0])
            if len(fields) == len(values[0]):
                continue
        sheets[name] = dict(file=file, replace=True, rows=values)
        expected[name] = [tuple(r.values()) for r in values]
    schema.save(work/"schema.xlsx")
    if not before[paths["Statue"]]:
        del schema["Totem"]
        schema.save(work/paths["Statue"])
    if "Totem" in sheets:
        tower = load_workbook(work/paths["Tower"])
        add_schema(tower, "Totem", seals)
        tower.save(work/paths["Tower"])
        tower.close()
    for name, rows in {**shared, "TowerItem": [material]}.items():
        file = paths[{"HomeFeature": "HomeBuilding", "TowerItem": "Tower"}.get(name, name)]
        old = read(work/file, name)
        current = {r[0]: r for r in old[3:] if r and r[0] is not None}
        missing = []
        for row in rows:
            assert list(old[1]) == list(row), (name, old[1], row)
            if row["ID"] in current:
                assert tuple(row.values()) == current[row["ID"]], (name, row)
            else:
                if "NumID" in row:
                    assert all(r[1] != row["NumID"] for r in current.values()), row
                missing.append(row)
        if missing:
            sheets[name] = dict(file=file, replace=False, first=len(old)+1, rows=missing)
            expected[name] = old[3:] + [tuple(r.values()) for r in missing]
    chapters = read(work/paths["Task"], "TaskChapter")
    pos, = [i for i, row in enumerate(chapters) if row[0] == 15]
    old = list(chapters[pos])
    assert old[2] in (encode(chapter[:4]), encode(chapter)) and old[3] == 0
    if old[2] != encode(chapter):
        plan["chapter"] = old[2] = encode(chapter)
        chapters[pos] = tuple(old)
    summary = dict(before=before, counts={k: len(v["rows"]) for k, v in sheets.items()},
                   chapter=chapter, change="chapter" in plan)
    print(summary, flush=True)
    if not write or not (sheets or "chapter" in plan):
        return
    (work/"plan.json").write_text(json.dumps(plan, ensure_ascii=False), encoding="utf8")
    summary["provider"] = run_provider(work)
    for name, entry in sheets.items():
        results = read(work/entry["file"], name)[3:]
        for index, (actual, want) in enumerate(zip(results, expected[name], strict=True), 4):
            assert actual == want, (name, index, actual, want)
    assert read(work/paths["Task"], "TaskChapter") == chapters
    files = {v["file"] for v in sheets.values()}
    if "chapter" in plan:
        files.add(paths["Task"])
    for file in files:
        assert digest(CONFIG/file) == before[file], ("changed during staging", file)
    for file in files:
        shutil.copyfile(work/file, CONFIG/file)
    summary["after"] = {file: digest(CONFIG/file) for file in sorted(files)}
    (work/"summary.json").write_text(json.dumps(summary, indent=2), encoding="utf8")
    print("Verified all modified rows", summary["after"])
