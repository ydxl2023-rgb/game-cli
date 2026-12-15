"""Compare the three product PlayerPrefs values with the protected Windows Editor export."""
import hashlib
from pathlib import Path
import re
import winreg
root = Path(__file__).resolve().parents[2]/'client/Library/MWPerf'
backup = (root/'original.reg').read_text('utf-16').replace('\\\n  ','')
with winreg.OpenKey(winreg.HKEY_CURRENT_USER,r'Software\Unity\UnityEditor\GameCLI\Miniwow') as registry:
    current = {}
    for index in range(winreg.QueryInfoKey(registry)[1]):
        name, value, kind = winreg.EnumValue(registry,index)
        if name.startswith(('home.', 'task.', 'perf.')):
            current[name] = (value,kind)
    archived = {}
    for name,kind,raw in re.findall(r'^"((?:home|task|perf)\.[^"]+)"=(hex|dword):([^\n]+)',backup,re.M):
        archived[name] = ((bytes.fromhex(raw.replace(',','')),winreg.REG_BINARY) if kind=='hex'
                         else (int(raw,16),winreg.REG_DWORD))
    if len(archived)!=3 or archived!=current:
        raise SystemExit('Check protected namespace. Do not overwrite player data.')
    for name,(value,kind) in archived.items():
        payload=value if isinstance(value,bytes) else value.to_bytes(4,'little')
        print(name,kind,len(payload),hashlib.sha256(payload).hexdigest())
