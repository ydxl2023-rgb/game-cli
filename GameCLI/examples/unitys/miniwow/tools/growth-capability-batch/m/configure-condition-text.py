"""Apply the source-verified forge condition text after R returns the shared lease to M."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
writer = (HERE / 'configure.py').read_text(encoding='utf8')
scope = {'__file__': str(HERE / 'configure.py')}
exec(compile(writer.split('contract = json.loads')[0], str(HERE / 'configure.py'), 'exec'), scope)
root = scope['ROOT']
contract = json.loads((HERE.parent / 'b/condition-description-patch/TEXT-CONTRACT.json').read_text(encoding='utf8'))
source = root / contract['workbook']
assert hashlib.sha256(source.read_bytes()).hexdigest() == contract['sourceWorkbookSha256']
values = contract['values']
book = scope['load_workbook'](source, data_only=True)
current = {row['ID']: row for row in scope['records'](book, contract['sheet'])}
book.close()
assert current[values['ID']]['NumID'] == values['NumID']
assert current[values['ID']]['Context'] == contract['previousExportedText']
scope['merge'](source.name, contract['sheet'], [values])
common = json.loads((root / 'client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes').read_text(encoding='utf8'))['data']
language = json.loads((root / 'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes').read_text(encoding='utf8'))['data']
key = common[str(values['NumID'])]['Context']
assert language[key] == contract['previousExportedText']
changes = {
    key: dict(before=language[key], after=values['Context'],
              reason='Original PlayerProxy.GetConditionDesc and UIBuildingPanel name rendering; see B source evidence.')
}
(HERE / 'language-changes-candidate03.json').write_text(json.dumps(changes, ensure_ascii=False, indent=2) + '\n',
                                                     encoding='utf8')
(scope['OUTPUT'] / 'planned-actions.json').write_text(json.dumps(scope['actions'], ensure_ascii=False, indent=2),
                                                    encoding='utf8')
exec(compile(writer[writer.index('for index, (file, sheet, operation, args) in enumerate(actions):'):],
             str(HERE / 'configure.py'), 'exec'), scope)
