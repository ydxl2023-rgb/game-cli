"""Mark the glass islands on the three repaired Home models after palette import."""
import re
import struct
from pathlib import Path

folder = Path(__file__).resolve().parents[2] / 'client/Assets/Models/Miniwow/Repaired'
# Palette slot 10 is also used by signs and doorknobs. Slot 19 has the same
# albedo, with a separate emissive mask for the windowed material.
for prefix, count in [('inn',624),('jeweler',48),('tailor',48)]:
    path = next(folder.glob(prefix + '_building*.asset'))
    text = path.read_bytes()
    encoded = re.search(rb'_typelessdata: ([0-9a-fA-F]+)',text)[1]
    data = bytearray.fromhex(encoded.decode())
    vertices = int(re.search(rb'm_VertexCount: (\d+)',text)[1])
    assert len(data) == vertices * 40
    marked = 0
    for i in range(vertices):
        x,y,z,_,_,_,u,v = struct.unpack_from('<8f',data,i*40)
        if int(u*32) not in (10,19):
            continue
        # The inn sign projects beyond the door and the arched panes.
        if prefix == 'inn':
            glass = z > -3.2
        else:
            # Side windows lie behind the storefront, below the roof.
            glass = z > -1 and y < 1.6
        if glass:
            struct.pack_into('<f',data,i*40+24,19.5/32)
            marked += 1
    assert marked == count,(prefix,marked)
    path.write_bytes(text.replace(encoded,data.hex().encode()))
    prefab = path.with_suffix('.prefab')
    prefab.write_bytes(prefab.read_bytes().replace(b'c876a401840bde14586f344904bff215', b'8fa064c71e4648e68466d097ad9fee03'))
    print(prefix,marked)
