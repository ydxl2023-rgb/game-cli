"""Administrator-only, read-only extraction of village JSON from this user's hive files.

Reads the three named hive files through their NTFS extents. Never writes a registry
key, hive, disk sector, volume setting or save. Only complete village JSON candidates
and a small read report are written below the project's ignored Library directory.
"""
import ctypes as c
from ctypes import wintypes as w
import hashlib
import json
from pathlib import Path
import struct
import io
import sys

k = c.WinDLL("kernel32", use_last_error=True)
k.CreateFileW.argtypes = [w.LPCWSTR,w.DWORD,w.DWORD,c.c_void_p,w.DWORD,w.DWORD,w.HANDLE]
k.CreateFileW.restype = w.HANDLE
k.DeviceIoControl.argtypes = [w.HANDLE,w.DWORD,c.c_void_p,w.DWORD,c.c_void_p,w.DWORD,c.POINTER(w.DWORD),c.c_void_p]
k.DeviceIoControl.restype = w.BOOL
k.SetFilePointerEx.argtypes = [w.HANDLE,c.c_longlong,c.POINTER(c.c_longlong),w.DWORD]
k.SetFilePointerEx.restype = w.BOOL
k.ReadFile.argtypes = [w.HANDLE,c.c_void_p,w.DWORD,c.POINTER(w.DWORD),c.c_void_p]
k.ReadFile.restype = w.BOOL
k.GetFileSizeEx.argtypes = [w.HANDLE,c.POINTER(c.c_longlong)]
k.GetFileSizeEx.restype = w.BOOL
k.GetDiskFreeSpaceW.argtypes = [w.LPCWSTR,c.POINTER(w.DWORD),c.POINTER(w.DWORD),c.POINTER(w.DWORD),c.POINTER(w.DWORD)]
k.GetDiskFreeSpaceW.restype = w.BOOL
k.CloseHandle.argtypes = [w.HANDLE]

root = Path(__file__).resolve().parents[4]
output = root / "client/Library/MW024RegistryRecovery"
output.mkdir(exist_ok=True)
user_root = Path.home()
volume = k.CreateFileW(r"\\.\C:",0x80000000,3,None,3,0,None)
if volume == c.c_void_p(-1).value:
    raise PermissionError("Windows administrator permission is required for read-only hive recovery.")
report = []
candidates = []
seen = set()
decoder = json.JSONDecoder()
blobs = {}

def retain_registry_value(value, source):
    retain_registry_bytes(value.data_raw(),source)

def retain_registry_bytes(data, source):
    raw = data.decode("utf8").rstrip("\0")
    parsed = json.loads(raw)
    if not isinstance(parsed,dict) or "heroId" not in parsed or "items" not in parsed:
        return
    sha = hashlib.sha256(raw.encode("utf8")).hexdigest()
    if sha not in seen:
        seen.add(sha)
        filename = sha+".json"
        (output/filename).write_text(raw,encoding="utf8",newline="")
        candidates.append(dict(file=filename,source=source,encoding="registry-value-utf8"))

def inspect_history():
    sys.path.insert(0,str(output))
    from yarp import Registry,RegistryFile,RegistryRecords
    hive_path = r"Software\Unity\UnityEditor\DefaultCompany\Miniwow"
    value_name = "home.homeentity.village_h2293210690"
    entries = []
    for log_name in ("ntuser.dat.LOG1","ntuser.dat.LOG2"):
        log = RegistryFile.NewLogFile(io.BytesIO(blobs[log_name]))
        current = list(log.log_entries())
        current.extend(log.remnant_log_entries())
        entries.extend((entry.get_sequence_number(),log_name,entry) for entry in current)
    entries.sort(key=lambda row:row[0])
    image = bytearray(blobs["NTUSER.DAT"])
    steps = [(None,"NTUSER.DAT",None),*entries]
    for sequence,log_name,entry in steps:
        if entry is not None:
            for page in entry.dirty_pages():
                offset = page.primary_file_offset
                chunk = page.get_bytes()
                if offset+len(chunk)>len(image):
                    image.extend(bytes(offset+len(chunk)-len(image)))
                image[offset:offset+len(chunk)] = chunk
        source = dict(file=log_name,sequence=sequence)
        try:
            hive = Registry.RegistryHive(io.BytesIO(image))
            key = hive.find_key(hive_path)
            if key is not None:
                value = key.value(value_name)
                if value is not None:
                    retain_registry_value(value,source)
            for absolute in hive.registry_file.cell_map_unallocated | hive.registry_file.cell_map_allocated:
                relative = absolute-4096
                try:
                    cell = hive.registry_file.get_cell_naive(relative)
                    if cell[:2] == b"db":
                        big = RegistryRecords.BigData(cell)
                        count = big.get_segments_count()
                        if not 1 <= count <= 16:
                            continue
                        offsets = RegistryRecords.SegmentsList(
                            hive.registry_file.get_cell_naive(big.get_segments_list_offset()),count)
                        payload = b"".join(hive.registry_file.get_cell_naive(part)[:16344]
                            for part in offsets.elements())
                        if payload.lstrip().startswith(b'{'):
                            decoded = payload.decode('utf8',errors='replace')
                            value,end = decoder.raw_decode(decoded)
                            if isinstance(value,dict) and 'heroId' in value and 'items' in value:
                                retain_registry_bytes(decoded[:end].encode('utf8'),
                                    dict(**source,bigDataCell=relative))
                    elif cell[:2] == b"vk":
                        value = Registry.RegistryValue(hive.registry_file,cell,naive=True)
                        if value.name() == value_name:
                            retain_registry_value(value,dict(**source,deletedCell=relative))
                except (Registry.RegistryException,ValueError,UnicodeError,struct.error):
                    pass
        except (Registry.RegistryException,ValueError,UnicodeError,struct.error) as error:
            report.append(dict(history=source,error=type(error).__name__))
    report.append(dict(historyEntries=len(entries)))

def check(ok):
    if not ok:
        raise c.WinError(c.get_last_error())

try:
    sectors = w.DWORD()
    sector_bytes = w.DWORD()
    free = w.DWORD()
    total = w.DWORD()
    check(k.GetDiskFreeSpaceW("C:\\",c.byref(sectors),c.byref(sector_bytes),c.byref(free),c.byref(total)))
    cluster_bytes = sectors.value * sector_bytes.value
    for name in ("NTUSER.DAT","ntuser.dat.LOG1","ntuser.dat.LOG2"):
        path = user_root / name
        handle = k.CreateFileW(str(path),0,7,None,3,0x02000000,None)
        if handle == c.c_void_p(-1).value:
            report.append(dict(file=name,error=c.get_last_error()))
            continue
        try:
            file_size = c.c_longlong()
            check(k.GetFileSizeEx(handle,c.byref(file_size)))
            start = c.c_longlong(0)
            extents = c.create_string_buffer(1024*1024)
            returned = w.DWORD()
            check(k.DeviceIoControl(handle,0x90073,c.byref(start),8,extents,len(extents),c.byref(returned),None))
            count = struct.unpack_from("<I",extents.raw,0)[0]
            vcn = struct.unpack_from("<q",extents.raw,8)[0]
            data = bytearray()
            for i in range(count):
                next_vcn,lcn = struct.unpack_from("<qq",extents.raw,16+i*16)
                length = (next_vcn-vcn)*cluster_bytes
                if lcn < 0:
                    data.extend(bytes(length))
                else:
                    check(k.SetFilePointerEx(volume,lcn*cluster_bytes,None,0))
                    while length:
                        take = min(length,4*1024*1024)
                        buffer = c.create_string_buffer(take)
                        amount = w.DWORD()
                        check(k.ReadFile(volume,buffer,take,c.byref(amount),None))
                        if amount.value != take:
                            raise IOError("Short volume read")
                        data.extend(buffer.raw[:amount.value])
                        length -= amount.value
                vcn = next_vcn
            data = bytes(data[:file_size.value])
            blobs[name] = data
            report.append(dict(file=name,bytes=len(data),extents=count))
            for encoding in ("utf8","utf-16-le"):
                for prefix in ('{"recruit":','{"heroId":','{"items":','{\r\n  "recruit":','{\n  "recruit":'):
                    needle = prefix.encode(encoding)
                    offset = 0
                    while True:
                        offset = data.find(needle,offset)
                        if offset < 0:
                            break
                        tail = data[offset:offset+256000]
                        if encoding == "utf-16-le":
                            tail = tail[:len(tail)//2*2]
                        text = tail.decode(encoding,errors="replace")
                        try:
                            value,end = decoder.raw_decode(text)
                            if isinstance(value,dict) and "heroId" in value and "items" in value:
                                raw = text[:end]
                                sha = hashlib.sha256(raw.encode("utf8")).hexdigest()
                                if sha not in seen:
                                    seen.add(sha)
                                    filename = sha+".json"
                                    (output/filename).write_text(raw,encoding="utf8",newline="")
                                    candidates.append(dict(file=filename,source=name,offset=offset,encoding=encoding))
                        except (ValueError,TypeError):
                            pass
                        offset += len(needle)
        finally:
            k.CloseHandle(handle)
    inspect_history()
finally:
    k.CloseHandle(volume)
    (output/"report.json").write_text(json.dumps(dict(reads=report,candidates=candidates),indent=2),encoding="utf8")
print(json.dumps(dict(output=str(output),candidates=len(candidates))))
