"""Stage Q24 HeroAbility on an isolated copy using the project's UnityCLI Excel service."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'client/Library/GameCLI/Quality/Q24'
SOURCE = ROOT / 'config/propHero.xlsx'
STAGE = OUT / 'input/propHero.xlsx'


def snapshot(path):
    book = load_workbook(path, read_only=True)
    table = book['HeroAbility']
    cells = list(table.values)
    member = table._worksheet_path
    book.close()
    return member, cells


def prepare():
    # Same three schema cells as configure.extend_schema. Verify in one pass for this 570-row sheet.
    member, cells = snapshot(SOURCE)
    assert cells[1][-1] == 'Description' and len(cells[1]) == 8 and len(cells) == 573
    ns = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
    ET.register_namespace('', ns[1:-1])
    with ZipFile(SOURCE) as book, ZipFile(STAGE, 'w') as staged:
        sheet = ET.fromstring(book.read(member))
        for index, text in enumerate(('Quality', 'Quality', 'int'), 1):
            row = sheet.find(f"{ns}sheetData/{ns}row[@r='{index}']")
            cell = ET.SubElement(row, ns + 'c', r=f'I{index}', t='inlineStr')
            ET.SubElement(ET.SubElement(cell, ns + 'is'), ns + 't').text = text
        sheet.find(ns + 'dimension').set('ref', 'A1:I573')
        for entry in book.infolist():
            staged.writestr(entry, ET.tostring(sheet, encoding='utf-8') if entry.filename == member else book.read(entry.filename))
    assert [r[:-1] for r in snapshot(STAGE)[1]] == cells
    return cells


def plan():
    sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
    import decode_ui
    package = decode_ui.load_package('hero')
    row = next(r for r in decode_ui.ITEMS[package].values() if r['name'] == 'SkillDetailCom')
    detail = decode_ui.component(row)
    name = next(c for c in detail['children'] if c['name'] == 'name')
    gear = next(g for g in name['gears'] if g['kind'] == 4)
    controller = detail['controllers'][gear['controller']]
    assert controller['name'] == 'quality'
    colors = [gear['values'][key] for key, _ in controller['pages']]
    assert len(colors) == 5 and all(stroke == [0, 0, 0, 255] for fill, stroke in colors)
    source = json.loads((ROOT / 'research/config-study/tables/tbheroskill.json').read_bytes())
    quality = {r['ID']: r['Quality']['value'] for r in source}
    rows = snapshot(SOURCE)[1][3:]
    edits = [{'id': r[0], 'quality': quality[r[0]], 'address': f'I{i}'} for i, r in enumerate(rows, 4)]
    assert len({e['id'] for e in edits}) == 570 and all(1 <= e['quality'] <= len(colors) for e in edits)
    return dict(workbook=str(STAGE), project=str(ROOT / 'client'), source=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                package=decode_ui.PACKAGES[package]['sha256'], palette=[pair[0] for pair in colors],
                outline=name['textFormat']['outline'], edits=edits)


# ExcelCommand uses CLIClient.SendAsync and the editor's DoSet selects a single row.
# Keep that command contract, keyed by stable ID, without launching 1140 standalone processes.
BATCH = r"""
$ErrorActionPreference = 'Stop'
$p = Get-Content -Raw -LiteralPath plan.json | ConvertFrom-Json
$assembly = [System.Reflection.Assembly]::LoadFrom((Join-Path $p.project 'Library/UnityCLI/UnityCLI.dll'))
$method = $assembly.GetType('UnityCLI.CLIClient').GetMethod('SendAsync')
$env:UNITYCLI_REQUEST_TIMEOUT_SECONDS = '60'
$log = [System.IO.StreamWriter]::new((Join-Path (Get-Location) 'excel.jsonl'), $false)
try {
    foreach ($edit in $p.edits) {
        foreach ($dry in @($true,$false)) {
            $argsJson = @{ action='set'; excelFilePath=$p.workbook; excelSheet='HeroAbility'; excelHeaderRow=2;
                excelHeaderRowSet=$true; excelKeyField='ID'; excelKey=[string]$edit.id; excelField='Quality';
                value=[string]$edit.quality; dryRun=$dry } | ConvertTo-Json -Compress
            $doc = [System.Text.Json.JsonDocument]::Parse([string]$argsJson)
            try {
                $task = $method.Invoke($null, @([string]$p.project, '/excel', $doc.RootElement, 'POST'))
                $raw = $task.GetAwaiter().GetResult()
            } finally { $doc.Dispose() }
            $log.WriteLine('{"request":'+$argsJson+',"response":'+$raw+'}')
            $log.Flush()
            $reply = $raw | ConvertFrom-Json
            if (!$reply.ok -or $reply.data.cell.address -ne $edit.address -or
                $reply.data.dryRun -ne $dry -or $reply.data.totalMatched -ne 1) { throw $raw }
        }
    }
} finally { $log.Dispose() }
"""

if __name__ == '__main__':
    data = plan()
    STAGE.parent.mkdir(parents=True, exist_ok=True)
    (OUT / 'plan.json').write_text(json.dumps(data, ensure_ascii=False), encoding='utf8')
    before = prepare()
    subprocess.run(['pwsh.exe', '-NoProfile', '-NonInteractive', '-Command', BATCH], cwd=OUT, check=True)
    member, after = snapshot(STAGE)
    assert [r[:-1] for r in after] == before
    assert [int(r[-1]) for r in after[3:]] == [e['quality'] for e in data['edits']]
    with ZipFile(SOURCE) as original, ZipFile(STAGE) as staged:
        assert all(original.read(n) == staged.read(n) for n in original.namelist() if n != member)
    assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == data['source']
    print(STAGE, len(data['edits']), data['source'])

