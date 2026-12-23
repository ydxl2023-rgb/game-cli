"""Freeze each release derivative once. Verify a queued repeat of M2 without rebuilding it."""
from player import *
for mode in sys.argv[1:]:
 if mode=='M2' and (w/revision[mode]).exists():
  target=w/revision[mode]
  manifest=json.loads((r/(revision[mode]+'-inputs.json')).read_bytes())
  assert sha(target/'Audit_Data/Managed/Assembly-CSharp.dll')==manifest['Assembly-CSharp.dll']
  print('Reusing verified diagnostic control',target)
 else:build(mode,updated=True)
