import sys,json,base64,winreg,time
from pathlib import Path
sys.path[:0]=['tools/save-db','tools/inn-system/acceptance']
import protect_current_user as native,save_db as db
p=Path('client/Library/GameCLI/Side81/protected')
src=Path.home()/'AppData/LocalLow/GameCLI/Miniwow/Editor/miniwow.db'
m=json.loads((p/'manifest.json').read_bytes())
assert __debug__ and json.loads((p.parent/'stopped-end.json').read_bytes())['data']['isPlayingOrWillChangePlaymode']==False
stamp=str(time.time_ns())
assert db.duplicate(src,p/('final-check-'+stamp))[0].read_bytes()==(p/'a/miniwow.db').read_bytes()==(p/'b/miniwow.db').read_bytes()
old=json.loads((p/'a/native.json').read_bytes())
assert native.digest(native.canonical(old))==m['native']==db.digest(p/'b/native.json')
now=native.namespace()
diff={k for k in old.keys()|now.keys() if old.get(k)!=now.get(k)}
quality='UnityGraphicsQuality_h1669003810'
assert diff<={'unity.player_session_count_h922449978','unity.player_sessionid_h1351336811',quality}
if quality in diff:
    assert old[quality]==dict(type=winreg.REG_DWORD,value=5) and now[quality]==dict(type=winreg.REG_DWORD,value=2)
assert all(old[k]['type']==now[k]['type']==winreg.REG_BINARY for k in diff if k!=quality)
(p/('pre-session-restore-'+stamp+'.json')).write_bytes(native.canonical(now))
with winreg.OpenKey(winreg.HKEY_CURRENT_USER,native.REGISTRY,0,winreg.KEY_SET_VALUE) as reg:
    assert native.namespace()==now
    for k in diff:
        value=old[k]['value']
        winreg.SetValueEx(reg,k,0,old[k]['type'],value if k==quality else base64.b64decode(value))
assert native.namespace()==old
print('Normalized SQLite and namespace exact',sorted(diff))
