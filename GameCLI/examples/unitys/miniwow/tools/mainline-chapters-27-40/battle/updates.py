"""Update measured heights and event availability with the existing offline UnityCLI service."""
import inspect
import json
import shutil
import tempfile
from pathlib import Path


def update(provider, output, book, sheet, rows):
    source = provider.CONFIG / book
    before = provider.digest(source)
    directory = Path(tempfile.mkdtemp(dir=output, prefix=sheet))
    shutil.copyfile(source, directory / book)
    cells = provider.read(source, sheet)
    positions = {r[0]: i for i,r in enumerate(cells) if i >= 3}
    changes = []
    for row in rows:
        field, = set(row) - {'ID'}
        pos = positions[row['ID']]
        col = cells[1].index(field)
        value = provider.encode(row[field])
        if cells[pos][col] == value:
            continue
        assert cells[pos][col] in (0, None), (sheet, row, cells[pos][col])
        changes.append(dict(id=row['ID'], field=field, value=str(value)))
        cells[pos] = tuple(value if i == col else item for i,item in enumerate(cells[pos]))
    if not changes:
        return
    args = dict(sheets={}, changes=changes)
    (directory/'plan.json').write_text(json.dumps(args))
    code = Path(provider.__file__).with_name('Provider.cs').read_text()
    code = code[:code.index('        if (plan["chapter"]')] + """
        using var writer = new StreamWriter(Path.Combine(root, "updates.jsonl"));
        foreach (var change in plan["changes"])
        {
            var request = new UnityCliBridgeRequest
            {
                action = "set",
                excelFilePath = Path.Combine(root, "BOOK"),
                excelSheet = "SHEET",
                excelHeaderRowSet = true,
                excelHeaderRow = 2,
                excelKeyField = "ID",
                excelKey = (string)change["id"],
                excelField = (string)change["field"],
                value = (string)change["value"]
            };
            foreach (bool dry in new[] { true, false })
            {
                request.dryRun = dry;
                var (data, message) = UnityCliExcelService.Execute(request);
                writer.WriteLine(JsonConvert.SerializeObject(new { change, data, message }));
                if (data.dryRun != dry || data.modified == dry || data.issues.Length != 0 ||
                    data.rows.Single().cells.Last().value != request.value)
                    throw new InvalidDataException(change.ToString());
            }
        }
    }
}
""".replace('BOOK',book).replace('SHEET',sheet)
    (directory/'Update.cs').write_text(code)
    scope = dict(vars(provider))
    exec(inspect.getsource(provider.run_provider).replace('Path(__file__).with_name("Provider.cs")',
                                                         'work/"Update.cs"'), scope)
    scope['run_provider'](directory)
    actual = provider.read(directory/book,sheet)
    for i,(a,b) in enumerate(zip(cells,actual,strict=True)):
        assert a==b, (i,a,b)
    assert provider.digest(source) == before
    shutil.copyfile(directory/book, source)
    print(directory, len(changes), before, provider.digest(source))

def append_text(provider,output,rows):
    source=provider.CONFIG/'propCommonText.xlsx'
    before=provider.digest(source)
    directory=Path(tempfile.mkdtemp(dir=output,prefix='CommonText'))
    shutil.copyfile(source,directory/source.name)
    cells=provider.read(source,'CommonText')
    current={r[0]:r for r in cells if r}
    new=[]
    for row in rows:
        if row['ID'] in current:
            assert current[row['ID']]==tuple(row.values())
            continue
        assert not any(r and r[1]==row['NumID'] for r in cells)
        new.append(row)
    if not new:
        return
    plan=dict(sheets=dict(CommonText=dict(file=source.name,replace=False,first=len(cells)+1,rows=new)))
    (directory/'plan.json').write_text(json.dumps(plan))
    provider.run_provider(directory)
    assert provider.read(directory/source.name,'CommonText')==cells+[tuple(r.values()) for r in new]
    assert provider.digest(source)==before
    shutil.copyfile(directory/source.name,source)
    print(directory,len(new),before,provider.digest(source))
