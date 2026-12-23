"""Launch only this diagnostic in a standalone copy of the Unity Mono runtime."""
import ctypes as c
import os
from pathlib import Path
import sys

runtime, app, config, output = map(Path, sys.argv[1:])
if c.sizeof(c.c_void_p) != 8:
    raise RuntimeError("x64 Python required")
handle = os.add_dll_directory(str(runtime / "EmbedRuntime"))
mono = c.CDLL(str(runtime / "EmbedRuntime/mono-2.0-sgen.dll"))
ptr, text, integer = c.c_void_p, c.c_char_p, c.c_int


def bind(name, result, *args):
    fun = getattr(mono, name)
    fun.argtypes = args
    fun.restype = result
    return fun


bind("mono_set_dirs", None, text, text)(os.fsencode(runtime / "lib"), os.fsencode(runtime / "etc"))
bind("mono_config_parse", None, text)(None)
domain = bind("mono_jit_init_version", ptr, text, text)(b"FrameworkProbe", b"v4.0.30319")
if not domain:
    raise RuntimeError("Mono initialization failed")
bind("mono_add_internal_call", None, text, ptr)(b"FrameworkProbe::Size", mono.mono_object_get_size)
params = list(map(os.fsencode, (app, config, output)))
assembly = bind("mono_domain_assembly_open", ptr, ptr, text)(domain, params[0])
if not assembly:
    raise RuntimeError("Probe not found")
argv = (text * (len(params) + 1))(*params)
result = bind("mono_jit_exec", integer, ptr, ptr, integer, c.POINTER(text))(domain, assembly, len(params), argv)
bind("mono_jit_cleanup", None, ptr)(domain)
sys.exit(result)
