"""Compile all 112 exact port stages with the installed Windows D3D compiler; this does not operate Unity."""
from pathlib import Path
import ctypes
import hashlib
import json

HERE = Path(__file__).resolve().parent
compiler = ctypes.WinDLL('d3dcompiler_47.dll')
compile_shader = compiler.D3DCompile
compile_shader.argtypes = [ctypes.c_void_p, ctypes.c_size_t, ctypes.c_char_p, ctypes.c_void_p, ctypes.c_void_p,
                           ctypes.c_char_p, ctypes.c_char_p, ctypes.c_uint, ctypes.c_uint,
                           ctypes.POINTER(ctypes.c_void_p), ctypes.POINTER(ctypes.c_void_p)]
compile_shader.restype = ctypes.c_long


def blob_bytes(blob):
    if not blob:
        return b''
    table = ctypes.cast(blob, ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
    pointer = ctypes.WINFUNCTYPE(ctypes.c_void_p, ctypes.c_void_p)(table[3])(blob)
    size = ctypes.WINFUNCTYPE(ctypes.c_size_t, ctypes.c_void_p)(table[4])(blob)
    result = ctypes.string_at(pointer, size)
    ctypes.WINFUNCTYPE(ctypes.c_ulong, ctypes.c_void_p)(table[2])(blob)
    return result


def main():
    routes = json.loads((HERE / 'routes.json').read_text(encoding='utf-8'))
    results = []
    prefix = 'float4 _Time; float4x4 unity_ObjectToWorld; float4x4 unity_MatrixVP;\n#define UNITY_MATRIX_VP unity_MatrixVP\n'
    for row in routes['programs']:
        source = (prefix + Path(row['target']).read_text(encoding='utf-8')).encode()
        for entry, target in [(b'SourceVert', b'vs_4_0'), (b'SourceFrag', b'ps_4_0')]:
            code, errors = ctypes.c_void_p(), ctypes.c_void_p()
            status = compile_shader(source, len(source), ('original-program-' + str(row['program'])).encode(), None,
                                    None, entry, target, (1 << 12) | (1 << 13), 0,
                                    ctypes.byref(code), ctypes.byref(errors))
            binary = blob_bytes(code)
            message = blob_bytes(errors).decode(errors='replace')
            result = dict(program=row['program'], entry=entry.decode(), target=target.decode(), status=status,
                          sourceSha256=row['sourceSha256'], targetSha256=row['targetSha256'],
                          bytecodeSha256=hashlib.sha256(binary).hexdigest(), bytes=len(binary), messages=message)
            results.append(result)
            if status < 0:
                print(json.dumps(dict(program=result["program"], entry=result["entry"], messages=message)))
    report = dict(scope='Offline actual Windows D3DCompile stage semantics; Unity ShaderUtil/GPU review still required',
                  stages=len(results), failed=sum(row['status'] < 0 for row in results), results=results)
    (HERE / 'hlsl-check.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(stages=report['stages'], failed=report['failed'])))
    assert report['failed'] == 0


if __name__ == '__main__':
    main()
