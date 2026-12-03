"""Retain and restore the known pre-test registry state, never infer a lost account."""
import argparse
import base64
import ctypes
from ctypes import wintypes
import hashlib
import json
from pathlib import Path
import subprocess
import winreg


REGISTRY_PATH = r"Software\Unity\UnityEditor\DefaultCompany\Miniwow"
VALUE_NAMES = (
    "home.homeentity.village_h2293210690",
    "home.homeentity.opening_h2535396298",
    "task.taskcollectionentity.chapterid_h666833084",
)


def current_sid():
    result = subprocess.run(["whoami", "/user", "/fo", "csv", "/nh"],
                            capture_output=True, check=True)
    import csv
    return next(csv.reader(result.stdout.decode("mbcs").strip().splitlines()))[1]


def values():
    result = {}
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, REGISTRY_PATH) as key:
        for name in VALUE_NAMES:
            try:
                value, kind = winreg.QueryValueEx(key, name)
            except FileNotFoundError:
                result[name] = {"present": False}
                continue
            if kind == winreg.REG_BINARY:
                encoded = base64.b64encode(value).decode("ascii")
            elif kind == winreg.REG_DWORD:
                encoded = value
            else:
                raise ValueError(f"Unexpected native registry type for {name}: {kind}")
            result[name] = {"present": True, "type": kind, "value": encoded}
    return result


def unity_processes():
    class ProcessEntry(ctypes.Structure):
        _fields_ = [("dwSize", wintypes.DWORD), ("cntUsage", wintypes.DWORD),
                    ("th32ProcessID", wintypes.DWORD), ("th32DefaultHeapID", ctypes.c_size_t),
                    ("th32ModuleID", wintypes.DWORD), ("cntThreads", wintypes.DWORD),
                    ("th32ParentProcessID", wintypes.DWORD), ("pcPriClassBase", wintypes.LONG),
                    ("dwFlags", wintypes.DWORD), ("szExeFile", wintypes.WCHAR * 260)]
    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel.CreateToolhelp32Snapshot.argtypes = [wintypes.DWORD, wintypes.DWORD]
    kernel.CreateToolhelp32Snapshot.restype = wintypes.HANDLE
    kernel.Process32FirstW.argtypes = [wintypes.HANDLE, ctypes.POINTER(ProcessEntry)]
    kernel.Process32NextW.argtypes = [wintypes.HANDLE, ctypes.POINTER(ProcessEntry)]
    kernel.CloseHandle.argtypes = [wintypes.HANDLE]
    handle = kernel.CreateToolhelp32Snapshot(2, 0)
    if handle == ctypes.c_void_p(-1).value:
        raise ctypes.WinError(ctypes.get_last_error())
    result = []
    try:
        entry = ProcessEntry()
        entry.dwSize = ctypes.sizeof(entry)
        available = kernel.Process32FirstW(handle, ctypes.byref(entry))
        if not available:
            raise ctypes.WinError(ctypes.get_last_error())
        while available:
            if entry.szExeFile.lower() == "unity.exe":
                result.append(entry.th32ProcessID)
            available = kernel.Process32NextW(handle, ctypes.byref(entry))
        error = ctypes.get_last_error()
        if error != 18:
            raise ctypes.WinError(error)
    finally:
        kernel.CloseHandle(handle)
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("snapshot", "verify", "restore"))
    parser.add_argument("archive", type=Path)
    parser.add_argument("mirror", type=Path)
    parser.add_argument("--expected-sha", help="SHA-256 recorded when this test's archive was created")
    args = parser.parse_args()
    if args.archive.resolve() == args.mirror.resolve():
        raise ValueError("Use two distinct immutable backup paths.")
    sid = current_sid()
    if args.action == "snapshot":
        running = unity_processes()
        if running:
            raise RuntimeError(f"Exit all Unity editors before archiving cached preferences: {running}")
        data = {"purpose": "known-current-state-before-new-test",
                "originalAccountRecovered": False, "sid": sid,
                "registryPath": REGISTRY_PATH, "values": values()}
        raw = (json.dumps(data, indent=2) + "\n").encode("utf-8")
        for path in (args.archive, args.mirror):
            path.parent.mkdir(parents=True, exist_ok=True)
            with path.open("xb") as output:
                output.write(raw)
        if values() != data["values"]:
            raise RuntimeError("Registry changed during backup; retain both files and do not test.")
    else:
        raw = args.archive.read_bytes()
        if raw != args.mirror.read_bytes():
            raise RuntimeError("Immutable backups disagree; no restoration attempted.")
        if not args.expected_sha or hashlib.sha256(raw).hexdigest() != args.expected_sha:
            raise RuntimeError("Provide the SHA-256 recorded when this test's archive was created.")
        data = json.loads(raw)
        if data["sid"] != sid or data["registryPath"] != REGISTRY_PATH:
            raise RuntimeError("Backup identity does not match this Windows user and product.")
        if tuple(data["values"]) != VALUE_NAMES:
            raise RuntimeError("Backup does not contain exactly the three expected native values.")
        operations = []
        for name, item in data["values"].items():
            if type(item.get("present")) is not bool:
                raise ValueError("Backup existence flags must be booleans.")
            if not item["present"]:
                if set(item) != {"present"}:
                    raise ValueError("Absent native values cannot contain a payload.")
                operations.append((name, None, None))
                continue
            if set(item) != {"present", "type", "value"} or type(item["type"]) is not int:
                raise ValueError("Unexpected native value record shape.")
            kind = item["type"]
            if kind == winreg.REG_BINARY and isinstance(item["value"], str):
                value = base64.b64decode(item["value"], validate=True)
            elif kind == winreg.REG_DWORD and type(item["value"]) is int \
                    and 0 <= item["value"] <= 0xFFFFFFFF:
                value = item["value"]
            else:
                raise ValueError("Unexpected native backup type or payload.")
            operations.append((name, kind, value))
        if args.action == "restore":
            running = unity_processes()
            if running:
                raise RuntimeError(f"Exit all Unity editors before external restoration: {running}")
            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, REGISTRY_PATH, 0,
                                winreg.KEY_SET_VALUE) as key:
                for name, kind, value in operations:
                    if kind is None:
                        try:
                            winreg.DeleteValue(key, name)
                        except FileNotFoundError:
                            pass
                    else:
                        winreg.SetValueEx(key, name, 0, kind, value)
                winreg.FlushKey(key)
        if values() != data["values"]:
            raise RuntimeError("Native values differ from the immutable pre-test archive.")
    if args.archive.read_bytes() != raw or args.mirror.read_bytes() != raw:
        raise RuntimeError("Backup readback differs.")
    print(json.dumps({"action": args.action, "verified": True,
                      "originalAccountRecovered": False,
                      "archiveSha256": hashlib.sha256(raw).hexdigest()}))


if __name__ == "__main__":
    main()
