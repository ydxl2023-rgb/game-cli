"""Read-only recovery of exact village JSON strings still in the Unity editor heap."""
import ctypes as c
from ctypes import wintypes as w
import hashlib
import json
from pathlib import Path
import sys

class Memory(c.Structure):
    _fields_ = [("BaseAddress", c.c_void_p), ("AllocationBase", c.c_void_p),
                ("AllocationProtect", w.DWORD), ("PartitionId", w.WORD),
                ("RegionSize", c.c_size_t), ("State", w.DWORD),
                ("Protect", w.DWORD), ("Type", w.DWORD)]

k = c.WinDLL("kernel32", use_last_error=True)
k.OpenProcess.argtypes = [w.DWORD, w.BOOL, w.DWORD]
k.OpenProcess.restype = w.HANDLE
k.VirtualQueryEx.argtypes = [w.HANDLE, c.c_void_p, c.POINTER(Memory), c.c_size_t]
k.VirtualQueryEx.restype = c.c_size_t
k.ReadProcessMemory.argtypes = [w.HANDLE, c.c_void_p, c.c_void_p, c.c_size_t, c.POINTER(c.c_size_t)]
k.ReadProcessMemory.restype = w.BOOL
k.CloseHandle.argtypes = [w.HANDLE]
handle = k.OpenProcess(0x0410, False, int(sys.argv[1]))
if not handle:
    raise c.WinError(c.get_last_error())
destination = Path(__file__).parent / "recovery-candidates"
destination.mkdir(exist_ok=True)
decoder = json.JSONDecoder()
records = json.loads((destination / "index.json").read_text(encoding="utf8")) if (destination / "index.json").exists() else []
seen = {row["file"].removesuffix(".json") for row in records}
address = 0
scanned = 0
try:
    while address < 0x7FFFFFFFFFFF:
        info = Memory()
        if not k.VirtualQueryEx(handle, address, c.byref(info), c.sizeof(info)):
            break
        base = int(info.BaseAddress or 0)
        end = base + info.RegionSize
        if end <= address:
            break
        address = end
        if info.State != 0x1000 or info.Type != 0x20000 or info.Protect & 0x101:
            continue
        for begin in range(base, end, 4 * 1024 * 1024):
            size = min(5 * 1024 * 1024, end - begin)
            buffer = c.create_string_buffer(size)
            count = c.c_size_t()
            if not k.ReadProcessMemory(handle, begin, buffer, size, c.byref(count)):
                continue
            block = buffer.raw[:count.value]
            scanned += count.value
            for encoding in ("utf-16-le", "utf8"):
                for prefix in ('{"recruit":', '{\r\n  "recruit":', '{\n  "recruit":', '{\\"recruit\\":',
                    '{"heroId":', '{"items":', '{\r\n  "heroId":', '{\n  "heroId":',
                    '"home.homeentity.village":'):
                    needle = prefix.encode(encoding)
                    offset = 0
                    while True:
                        offset = block.find(needle, offset)
                        if offset < 0:
                            break
                        tail = block[offset:offset + 256000]
                        if encoding == "utf-16-le":
                            tail = tail[:len(tail) // 2 * 2]
                        text = tail.decode(encoding, errors="replace")
                        try:
                            if prefix.startswith('"home.'):
                                value, _ = decoder.raw_decode(text[text.index(':')+1:].lstrip())
                                parsed = json.loads(value)
                            elif prefix.startswith('{\\'):
                                value, _ = decoder.raw_decode('"' + text)
                                parsed = json.loads(value)
                            else:
                                parsed, length = decoder.raw_decode(text)
                                value = text[:length]
                            if not isinstance(parsed, dict) or "heroId" not in parsed or "items" not in parsed:
                                raise ValueError("not a village")
                            sha = hashlib.sha256(value.encode("utf8")).hexdigest()
                            if sha not in seen:
                                seen.add(sha)
                                filename = sha + ".json"
                                (destination / filename).write_text(value, encoding="utf8", newline="")
                                records.append(dict(file=filename, address=hex(begin + offset), encoding=encoding,
                                    length=len(value), gold=parsed["items"].get("70001"),
                                    attempt=(parsed.get("lastFight") or {}).get("attemptId")))
                        except (ValueError, TypeError, KeyError):
                            pass
                        offset += len(needle)
    (destination / "index.json").write_text(json.dumps(records, indent=2), encoding="utf8")
    print(json.dumps(dict(scannedBytes=scanned, candidates=len(records), index=str(destination / "index.json"))))
finally:
    k.CloseHandle(handle)
