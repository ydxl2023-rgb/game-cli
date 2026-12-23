"""Test only parser behavior using a tiny, artificial, non-game heap in a temporary directory."""
from pathlib import Path

import json
import struct
import subprocess
import tempfile
import sys


def binary(fmt, *items):
    return struct.pack("<" + fmt, *items)


def build():
    data = bytearray(binary("I", 0xAEABCDCD))
    block_rows = []
    entries = [0] * 61

    def add(key, kind, raw, width=1):
        index = len(block_rows)
        parts = []
        if kind == 3:
            offsets = [0]
            for item in raw:
                offsets.append(offsets[-1] + len(item))
            meta = len(raw)
            payload = b"".join(raw)
            tail = binary("Q" * len(offsets), *offsets)
        elif kind == 2:
            payload = raw
            meta = width
            tail = binary("Q", len(raw) // width)
        else:
            payload = b"pad" + raw
            meta = len(raw)
            tail = binary("Q", 3)
        for i in range(0, len(payload), 17):
            parts.append(len(data))
            data.extend(payload[i:i + 17] + b"_")
        block_rows.append(len(data))
        data.extend(binary("QQ", 17, len(payload)) + binary("Q" * len(parts), *parts))
        entries[key] = len(data)
        data.extend(binary("HII", kind, index, meta) + tail)

    add(0, 1, binary("I", 16))
    add(3, 1, binary("I", 3))
    add(4, 1, binary("6I", 8, 16, 32, 16, 24, 8))
    add(5, 3, [b"TestNative"])
    add(7, 2, binary("i", 0), 4)
    add(13, 2, binary("Q", 981), 8)
    add(15, 2, binary("2Q", 4096, 4096), 8)
    add(18, 2, binary("2Q", (1 << 63) + 8192, 4096), 8)
    # Heap holds an owner with a cycle, two arrays, a shared string and a boxed int.
    heap = bytearray(304)
    struct.pack_into("<5Q", heap, 0, 8192, 0, 4096 + 48, 4096, 4096 + 112)
    struct.pack_into("<6Q", heap, 48, 1002, 0, 0, 2, 4096 + 176, 4096 + 176)
    struct.pack_into("<6Q", heap, 112, 1004, 0, 0, 2, 4096 + 208, 4096 + 176)
    struct.pack_into("<QQI", heap, 176, 1003, 0, 4)
    struct.pack_into("<QQI", heap, 208, 1006, 0, 123)
    add(19, 3, [binary("Q", 1001), bytes(heap)])
    add(22, 2, binary("7I", 0, 0, 65538, 0, 65538, 1, 1), 4)
    add(23, 3, [b"System.Object", b"Owner", b"System.Object[]", b"System.String", b"Pair[]", b"Pair", b"System.Int32"])
    add(24, 3, [b"Fixture"] * 7)
    add(25, 3, [b"", binary("4i", 0, 1, 2, 3), b"", b"", b"", binary("i", 4), binary("i", 5)])
    add(26, 3, [b"", binary("Q", 4096), b"", b"", b"", b"", b""])
    add(27, 2, binary("7i", -1, 0, 0, 0, 5, 0, 0), 4)
    add(28, 2, binary("7i", 16, 40, 32, 20, 32, 8, 4), 4)
    add(29, 2, binary("7Q", *range(1000, 1007)), 8)
    add(30, 2, binary("7i", *range(7)), 4)
    add(31, 2, binary("6i", 16, 24, 32, 0, 16, 16), 4)
    add(32, 2, binary("6i", 2, 1, 4, 1, 0, 6), 4)
    add(33, 3, [b"array", b"cycle", b"structs", b"staticRoot", b"item", b"m_value"])
    add(34, 2, bytes([0, 0, 0, 1, 0, 0]))
    table = len(data)
    data.extend(binary("II", 0x20170724, len(block_rows)) + binary("Q" * len(block_rows), *block_rows))
    directory = len(data)
    data.extend(binary("IIQI", 0xCDCDAEAB, 0x20170724, table, len(entries)) + binary("Q" * len(entries), *entries))
    data.extend(binary("QI", directory, 0xABCDCDAE))
    return data


with tempfile.TemporaryDirectory() as tmp:
    file = Path(tmp) / "unit.snap"
    file.write_bytes(build())
    destination = Path(tmp) / "results"
    subprocess.run(["dotnet", sys.argv[1], str(file), str(destination)], check=True)
    result = json.loads((destination / "summary.json").read_bytes())["counts"]
    assert result["managed_objects"] == 5
    assert result["managed_shallow_bytes"] == 40 + 48 + 48 + 30 + 20
    assert result["instance_reference_edges"] == 7
    assert result["native_object_bytes"] == 981
    assert result["gc_handles_resolved"] == 2 and result["static_references"] == 1
    assert result["adjacent_overlaps"] == 0
    assert result["gc_section_bytes"] == 304 and result["vm_section_bytes"] == 8
    print("Synthetic parser test passed.")
