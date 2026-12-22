"""Run a standalone managed benchmark with the x64 runtime from the matching Unity installation."""
import ctypes as c
from pathlib import Path
import os
import sys

runtime = Path(sys.argv[1]).resolve()
if c.sizeof(c.c_void_p) != 8:
    raise RuntimeError("Use x64 Python")
directory = os.add_dll_directory(str(runtime / "EmbedRuntime"))
mono = c.CDLL(str(runtime / "EmbedRuntime/mono-2.0-sgen.dll"))
ptr, text, integer = c.c_void_p, c.c_char_p, c.c_int


def bind(name, result, *args):
    fn = getattr(mono, name)
    fn.argtypes = args
    fn.restype = result
    return fn


bind("mono_set_dirs", None, text, text)(os.fsencode(runtime / "lib"), os.fsencode(runtime / "etc"))
bind("mono_config_parse", None, text)(None)
domain = bind("mono_jit_init_version", ptr, text, text)(b"MiniwowBench", b"v4.0.30319")
if not domain:
    raise RuntimeError("Could not initialize Mono")
parameters = [os.fsencode(arg) for arg in sys.argv[2:]]
assembly = bind("mono_domain_assembly_open", ptr, ptr, text)(domain, parameters[0])
if not assembly:
    raise RuntimeError("Cannot load benchmark")
argv = (text * (len(parameters) + 1))(*parameters)
code = bind("mono_jit_exec", integer, ptr, ptr, integer, c.POINTER(text))(domain, assembly, len(parameters), argv)
bind("mono_jit_cleanup", None, ptr)(domain)
sys.exit(code)
