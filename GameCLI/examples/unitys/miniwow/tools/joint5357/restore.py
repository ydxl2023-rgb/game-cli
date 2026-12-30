import sys,json,base64,winreg
from pathlib import Path
sys.path[:0]=['tools/save-db','tools/inn-system/acceptance']
import protect_current_user as native,save_db as db
p=Path('client/Library/GameCLI/Joint5357/protected')
src=Path.home()/'AppData/LocalLow/GameCLI/Miniwow/Editor/miniwow.db'
m=json.loads((p/'manifest.json').read_bytes())
assert __debug__ and json.loads((p.parent/'stopped-R2.json').read_bytes())['data']['isPlayingOrWillChangePlaymode']==False
assert db.duplicate(src,p/'final-check-R2')[0].read_bytes()==(p/'a/miniwow.db').read_bytes()==(p/'b/miniwow.db').read_bytes()
old=json.loads((p/'a/native.json').read_bytes())
assert native.digest(native.canonical(old))==m['native']==db.digest(p/'b/native.json')
now=native.namespace()
diff={k for k in old.keys()|now.keys() if old.get(k)!=now.get(k)}
assert diff<={'unity.player_session_count_h922449978','unity.player_sessionid_h1351336811'}
assert all(old[k]['type']==now[k]['type']==winreg.REG_BINARY for k in diff)
(p/'pre-session-restore-R2.json').write_bytes(native.canonical(now))
with winreg.OpenKey(winreg.HKEY_CURRENT_USER,native.REGISTRY,0,winreg.KEY_SET_VALUE) as reg:
    for k in diff:winreg.SetValueEx(reg,k,0,winreg.REG_BINARY,base64.b64decode(old[k]['value']))
assert native.namespace()==old
print('Normalized SQLite and namespace exact',sorted(diff))




