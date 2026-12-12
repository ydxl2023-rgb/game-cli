"""Render the original GLSL directly through a separate ANGLE/EGL compiler, never through the port generator."""
from pathlib import Path
import argparse
import ctypes as C
import hashlib
import json
import os
from array import array
from math import isfinite
from PIL import Image

HERE = Path(__file__).resolve().parent


def validate_clock_domains(frame):
    state = frame['timeRestoration']
    assert state['cpuVerified'] and state['gpuVerified'] and frame['cpuAndGpuTimeRestored']
    for name in ['cpuAfterCpuRestore', 'cpuAfterGpuRestore', 'cpuAfterGpuReadback']:
        assert max(abs(a-b) for a,b in zip(state[name],state['cpuBefore'])) <= 1e-6, name
    assert max(abs(a-b) for a,b in zip(state['gpuAfterRestore'],state['gpuBefore'])) <= 1e-5


def validate_inputs(frame, native):
    materials = json.loads((HERE.parent / 'projectile-shaders/materials.json').read_text(encoding='utf-8'))
    row = next(row for row in materials['representatives'] if row['program'] == frame['program'])
    assert row['rawSha256'] == frame['originalMaterialSha256']
    raw = row['raw']['m_SavedProperties']
    floats, colors, textures = map(dict, [raw['m_Floats'], raw['m_Colors'], raw['m_TexEnvs']])
    expected = {name: [value, 0, 0, 0] for name, value in floats.items()}
    expected.update({name: [value[component] for component in 'rgba'] for name, value in colors.items()})
    expected.update({name+'_ST': [value['m_Scale']['x'], value['m_Scale']['y'],
        value['m_Offset']['x'], value['m_Offset']['y']] for name, value in textures.items()})
    bindings = dict(row['textures'])
    if frame['profile'] != 'original':
        expected.update(dict(_Ani=[1,1,.17,-.23], _Ani2=[1,1,-.13,.19], _Ani3=[1,1,.09,-.11],
            _MainRotate=[31,.2,0,0], _MaskRotate=[23,-.3,0,0], _DisRotate=[17,.23,0,0],
            _DisAni1=[1,1,.11,.07], _UVNoiseAni=[1.4,.6,.07,-.11], _AddColor=[1,.7,.9,.9],
            _AddColor2=[1,.8,.6,1], _AddColor3=[1,1,1,1], _MaskPower=[1,0,0,0],
            _UVNoiseIntensity=[1.1,0,0,0], _Amount=[.13,0,0,0], _StartAmount=[.14,0,0,0],
            _DissolveScale=[.25,0,0,0], _IsSoftDissolve=[int(frame['profile']=='stress-soft'),0,0,0],
            _ClipBox=[.1,-.15,2,2] if frame['profile']=='clip-world' else [0,0,0,0]))
        bindings['_UVNoiseTex'] = next(row for row in materials['representatives'] if row['program']==50)['textures']['_UVNoiseTex']
    assert frame['textureBindings'] == bindings
    assert native['colorSpace'] == 'Gamma', 'This first fixture explicitly validates the actual Gamma product candidate.'
    for definition in frame['uniformDefinitions']:
        name = definition['name']
        if name not in frame['uniformValues']:
            continue
        values = frame['uniformValues'][name]
        assert name in expected, name
        count = 4 if definition['originalType']=='vec4' else 1
        for actual, value in zip(values[:count], expected[name][:count]):
            tolerance = 1e-5 + abs(value)/(2048 if definition['type'].startswith('half') else 8388608)
            assert abs(actual-value) <= tolerance, ('native GPU input differs',frame['program'],frame['profile'],name,actual,value)
    validate_clock_domains(frame)
    requested = dict(original=.37, **{'stress-hard':1.3,'stress-soft':2.7,'clip-world':1.9,'viewport':.73})[frame['profile']]
    assert abs(frame['time'][1]-requested) <= 1e-5
    assert frame['blendSrc'] == floats['_BlendModeSrc'] and frame['blendDst'] == floats['_BlendModeDst']
    assert frame['cull'] == floats['_CullMode']


class OriginalGles:
    def __init__(self, directory, width=96, height=96):
        self.directory = Path(directory)
        self.search = os.add_dll_directory(str(self.directory))
        self.egl = C.WinDLL(str(self.directory / 'libEGL.dll'))
        self.gl = C.WinDLL(str(self.directory / 'libGLESv2.dll'))
        self.width, self.height = width, height
        self.functions = {}
        self.textures = {}
        self.force_sampler = {}
        self.sampler_measurements = []

        def egl(name, result, args):
            function = getattr(self.egl, name)
            function.restype, function.argtypes = result, args
            return function

        self.display = egl('eglGetDisplay', C.c_void_p, [C.c_void_p])(None)
        major, minor = C.c_int(), C.c_int()
        assert egl('eglInitialize', C.c_uint, [C.c_void_p, C.POINTER(C.c_int), C.POINTER(C.c_int)])(
            self.display, C.byref(major), C.byref(minor)), 'eglInitialize failed'
        assert egl('eglBindAPI', C.c_uint, [C.c_uint])(0x30A0)
        attributes = (C.c_int * 15)(0x3033, 1, 0x3040, 0x40, 0x3024, 8, 0x3023, 8, 0x3022, 8,
                                    0x3021, 8, 0x3025, 0, 0x3038)
        config, count = C.c_void_p(), C.c_int()
        assert egl('eglChooseConfig', C.c_uint, [C.c_void_p, C.POINTER(C.c_int), C.POINTER(C.c_void_p),
                                               C.c_int, C.POINTER(C.c_int)])(
            self.display, attributes, C.byref(config), 1, C.byref(count)) and count.value
        pbuffer = (C.c_int * 5)(0x3057, width, 0x3056, height, 0x3038)
        self.surface = egl('eglCreatePbufferSurface', C.c_void_p, [C.c_void_p, C.c_void_p, C.POINTER(C.c_int)])(
            self.display, config, pbuffer)
        context_attributes = (C.c_int * 3)(0x3098, 3, 0x3038)
        self.context = egl('eglCreateContext', C.c_void_p, [C.c_void_p, C.c_void_p, C.c_void_p,
                                                        C.POINTER(C.c_int)])(
            self.display, config, None, context_attributes)
        assert self.context and self.surface
        assert egl('eglMakeCurrent', C.c_uint, [C.c_void_p, C.c_void_p, C.c_void_p, C.c_void_p])(
            self.display, self.surface, self.surface, self.context)
        get_string = self.function('glGetString', C.c_char_p, [C.c_uint])
        self.info = dict(renderer=get_string(0x1F01).decode(), vendor=get_string(0x1F00).decode(),
                         version=get_string(0x1F02).decode(), shadingLanguage=get_string(0x8B8C).decode(),
                         extensions=get_string(0x1F03).decode().split(), eglVersion=[major.value, minor.value],
                         dlls=[dict(path=str(self.directory / name), sha256=hashlib.sha256(
                             (self.directory / name).read_bytes()).hexdigest()) for name in ['libEGL.dll', 'libGLESv2.dll']])
        self.info['softwareRenderer'] = any(name.lower() in self.info['renderer'].lower()
            for name in ['swiftshader', 'llvmpipe', 'software', 'basic render', 'warp'])
        self.frame_texture = self.texture(0x8814, width, height, None, 0x1406)
        self.framebuffer = C.c_uint()
        self.function('glGenFramebuffers', None, [C.c_int, C.POINTER(C.c_uint)])(1, C.byref(self.framebuffer))
        self.function('glBindFramebuffer', None, [C.c_uint, C.c_uint])(0x8D40, self.framebuffer)
        self.function('glFramebufferTexture2D', None, [C.c_uint, C.c_uint, C.c_uint, C.c_uint, C.c_int])(
            0x8D40, 0x8CE0, 0x0DE1, self.frame_texture, 0)
        status = self.function('glCheckFramebufferStatus', C.c_uint, [C.c_uint])(0x8D40)
        assert status == 0x8CD5, ('RGBA32F framebuffer incomplete', hex(status))

    def function(self, name, result, args):
        if name not in self.functions:
            function = getattr(self.gl, name)
            function.restype, function.argtypes = result, args
            self.functions[name] = function
        return self.functions[name]

    def texture(self, internal_format, width, height, pixels, pixel_type=0x1401):
        value = C.c_uint()
        self.function('glGenTextures', None, [C.c_int, C.POINTER(C.c_uint)])(1, C.byref(value))
        self.function('glBindTexture', None, [C.c_uint, C.c_uint])(0x0DE1, value)
        self.function('glTexImage2D', None, [C.c_uint, C.c_int, C.c_int, C.c_int, C.c_int, C.c_int,
                                          C.c_uint, C.c_uint, C.c_void_p])(
            0x0DE1, 0, internal_format, width, height, 0, 0x1908, pixel_type, pixels)
        parameter = self.function('glTexParameteri', None, [C.c_uint, C.c_uint, C.c_int])
        parameter(0x0DE1, 0x2801, 0x2600)
        parameter(0x0DE1, 0x2800, 0x2600)
        parameter(0x0DE1, 0x2802, 0x812F)
        parameter(0x0DE1, 0x2803, 0x812F)
        return value.value

    def compile(self, kind, source):
        shader = self.function('glCreateShader', C.c_uint, [C.c_uint])(kind)
        pointer = C.c_char_p(source.encode())
        self.function('glShaderSource', None, [C.c_uint, C.c_int, C.POINTER(C.c_char_p), C.c_void_p])(
            shader, 1, C.byref(pointer), None)
        self.function('glCompileShader', None, [C.c_uint])(shader)
        status = C.c_int()
        self.function('glGetShaderiv', None, [C.c_uint, C.c_uint, C.POINTER(C.c_int)])(shader, 0x8B81, C.byref(status))
        if not status.value:
            log = C.create_string_buffer(16384)
            self.function('glGetShaderInfoLog', None, [C.c_uint, C.c_int, C.c_void_p, C.c_void_p])(
                shader, len(log), None, log)
            raise RuntimeError(log.value.decode())
        return shader

    def program(self, raw_source):
        vertex = raw_source.split('#ifdef VERTEX\n', 1)[1].split('#ifdef FRAGMENT', 1)[0].rsplit('#endif', 1)[0].strip()
        fragment = raw_source.split('#ifdef FRAGMENT\n', 1)[1].rsplit('#endif', 1)[0].strip()
        stages = [self.compile(0x8B31, vertex), self.compile(0x8B30, fragment)]
        program = self.function('glCreateProgram', C.c_uint, [])()
        attach = self.function('glAttachShader', None, [C.c_uint, C.c_uint])
        for stage in stages:
            attach(program, stage)
        self.function('glLinkProgram', None, [C.c_uint])(program)
        status = C.c_int()
        self.function('glGetProgramiv', None, [C.c_uint, C.c_uint, C.POINTER(C.c_int)])(program, 0x8B82, C.byref(status))
        if not status.value:
            log = C.create_string_buffer(16384)
            self.function('glGetProgramInfoLog', None, [C.c_uint, C.c_int, C.c_void_p, C.c_void_p])(
                program, len(log), None, log)
            raise RuntimeError(log.value.decode())
        for stage in stages:
            self.function('glDeleteShader', None, [C.c_uint])(stage)
        return program

    def close(self):
        self.egl.eglMakeCurrent.argtypes = [C.c_void_p] * 4
        self.egl.eglMakeCurrent(self.display, None, None, None)
        for name, value in [('eglDestroyContext', self.context), ('eglDestroySurface', self.surface)]:
            function = getattr(self.egl, name)
            function.argtypes = [C.c_void_p, C.c_void_p]
            function(self.display, value)
        self.egl.eglTerminate.argtypes = [C.c_void_p]
        self.egl.eglTerminate(self.display)
        self.search.close()

    def load_source_texture(self, row, linear, anisotropic):
        key = (row['destination'], linear, anisotropic)
        if key in self.textures:
            return self.textures[key]
        value = C.c_uint()
        self.function('glGenTextures', None, [C.c_int, C.POINTER(C.c_uint)])(1, C.byref(value))
        self.function('glBindTexture', None, [C.c_uint, C.c_uint])(0x0DE1, value)
        upload = self.function('glTexImage2D', None, [C.c_uint, C.c_int, C.c_int, C.c_int, C.c_int, C.c_int,
                                                  C.c_uint, C.c_uint, C.c_void_p])
        internal = 0x8C43 if linear and row['sourceColorSpace'] == 1 else 0x8058
        for mip in row['mips']:
            path = Path(mip['source'])
            assert hashlib.sha256(path.read_bytes()).hexdigest() == mip['sha256']
            image = Image.open(path).convert('RGBA').transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            data = C.create_string_buffer(image.tobytes())
            upload(0x0DE1, mip['level'], internal, mip['width'], mip['height'], 0, 0x1908, 0x1401, data)
        settings = row['sourceSettings']
        assert settings['m_MipBias'] == 0, 'Nonzero source mip bias requires an explicit API contract.'
        parameter = self.function('glTexParameteri', None, [C.c_uint, C.c_uint, C.c_int])
        filters = {0: (0x2600, 0x2700), 1: (0x2601, 0x2701), 2: (0x2601, 0x2703)}
        mag, minimum = filters[settings['m_FilterMode']]
        parameter(0x0DE1, 0x2800, mag)
        parameter(0x0DE1, 0x2801, minimum if row['sourceMipCount'] > 1 else mag)
        wraps = {0: 0x2901, 1: 0x812F, 2: 0x8370}
        parameter(0x0DE1, 0x2802, wraps[settings['m_WrapU']])
        parameter(0x0DE1, 0x2803, wraps[settings['m_WrapV']])
        requested = settings['m_Aniso']
        if anisotropic == 'ForceEnable':
            assert requested in self.force_sampler, ('No exact bound D3D11 sampler evidence for source level', requested)
            measured = self.force_sampler[requested]
            assert measured['filter'] == 85, ('Expected independently measured D3D11 anisotropic filter', measured)
            level = measured['maxAnisotropy']
            assert 1 < level <= 16
            if row['sourceMipCount'] > 1:
                parameter(0x0DE1, 0x2801, 0x2703)
        else:
            assert anisotropic in ['Disable', 'Enable']
            level = 1 if anisotropic == 'Disable' else requested
        if level > 1:
            assert 'GL_EXT_texture_filter_anisotropic' in self.info['extensions']
            self.function('glTexParameterf', None, [C.c_uint, C.c_uint, C.c_float])(0x0DE1, 0x84FE, level)
        observed_level = C.c_float()
        self.function('glGetTexParameterfv', None, [C.c_uint,C.c_uint,C.POINTER(C.c_float)])(
            0x0DE1,0x84FE,C.byref(observed_level))
        observed_filter = C.c_int()
        self.function('glGetTexParameteriv', None, [C.c_uint,C.c_uint,C.POINTER(C.c_int)])(
            0x0DE1,0x2801,C.byref(observed_filter))
        assert abs(observed_level.value-max(1,level)) <= 1e-6
        if anisotropic == 'ForceEnable' and row['sourceMipCount'] > 1:
            assert observed_filter.value == 0x2703
        self.sampler_measurements.append(dict(texture=row['destination'],requestedAniso=requested,
            effectiveAniso=observed_level.value,glMinFilter=observed_filter.value,quality=anisotropic))
        self.textures[key] = value.value
        return value.value

    def render(self, frame, native):
        source = Path(frame['sourceGlsl'])
        assert hashlib.sha256(source.read_bytes()).hexdigest() == frame['sourceGlslSha256']
        program = self.program(source.read_text(encoding='utf-8'))
        self.function('glUseProgram', None, [C.c_uint])(program)
        location = self.function('glGetUniformLocation', C.c_int, [C.c_uint, C.c_char_p])
        vector = self.function('glUniform4fv', None, [C.c_int, C.c_int, C.POINTER(C.c_float)])
        uniform_float = self.function('glUniform1f', None, [C.c_int, C.c_float])
        uniform_int = self.function('glUniform1i', None, [C.c_int, C.c_int])
        for name, data in [('_Time', frame['time']),
            ('hlslcc_mtx4x4unity_ObjectToWorld', [frame['objectToWorldRows'][r][c] for c in range(4) for r in range(4)]),
            ('hlslcc_mtx4x4unity_MatrixVP', [frame['viewProjectionRows'][r][c] for c in range(4) for r in range(4)])]:
            pointer = location(program, name.encode())
            if pointer >= 0:
                values = (C.c_float * len(data))(*data)
                vector(pointer, len(data)//4, values)
        definitions = {row['name']: row for row in frame['uniformDefinitions']}
        for name, data in frame['uniformValues'].items():
            pointer = location(program, name.encode())
            if pointer < 0:
                continue
            kind = definitions[name]['originalType']
            if kind == 'int':
                uniform_int(pointer, int(data[0]))
            elif kind == 'float':
                uniform_float(pointer, data[0])
            else:
                assert kind == 'vec4', kind
                vector(pointer, 1, (C.c_float * 4)(*data))
        source_textures = {row['destination']: row for row in native['textureImports']}
        samplers = [row['name'] for row in frame['uniformDefinitions'] if row['originalType'] == 'sampler2D']
        for index, name in enumerate(samplers):
            self.function('glActiveTexture', None, [C.c_uint])(0x84C0 + index)
            path = frame['textureBindings'].get(name)
            if path:
                texture = self.load_source_texture(source_textures[path], native['colorSpace'] == 'Linear',
                                                   native['anisotropicFiltering'])
            else:
                # Only program98's original zero-intensity noise input is unbound. Its source default is gray.
                assert frame['program'] == 98 and frame['profile'] == 'original' and name == '_UVNoiseTex'
                assert frame['uniformValues']['_UVNoiseIntensity'][0] == 0
                texture = self.texture(0x8814, 1, 1, (C.c_float * 4)(.5, .5, .5, .5), 0x1406)
            self.function('glBindTexture', None, [C.c_uint, C.c_uint])(0x0DE1, texture)
            uniform_int(location(program, name.encode()), index)
        low, high = (-.25, 1.25) if frame['stressUv'] else (0, 1)
        vertices = []
        for x, y, u, v in [(-1, -1, low, low), (1, -1, high, low), (1, 1, high, high), (-1, 1, low, high)]:
            vertices.extend([x, y, 0, 1, u, v, .11, .22, .33, .44, 0, 0, 1, 1, 1, frame['vertexColor']])
        buffer = C.c_uint()
        self.function('glGenBuffers', None, [C.c_int, C.POINTER(C.c_uint)])(1, C.byref(buffer))
        self.function('glBindBuffer', None, [C.c_uint, C.c_uint])(0x8892, buffer)
        data = (C.c_float * len(vertices))(*vertices)
        self.function('glBufferData', None, [C.c_uint, C.c_size_t, C.c_void_p, C.c_uint])(
            0x8892, C.sizeof(data), data, 0x88E4)
        enabled = []
        for index, name in enumerate(['in_POSITION0', 'in_TEXCOORD0', 'in_TEXCOORD1', 'in_COLOR0']):
            attribute = self.function('glGetAttribLocation', C.c_int, [C.c_uint, C.c_char_p])(program, name.encode())
            if attribute < 0:
                continue
            self.function('glEnableVertexAttribArray', None, [C.c_uint])(attribute)
            self.function('glVertexAttribPointer', None, [C.c_uint, C.c_int, C.c_uint, C.c_uint,
                                                        C.c_int, C.c_void_p])(
                attribute, 4, 0x1406, 0, 64, C.c_void_p(index * 16))
            enabled.append(attribute)
        self.function('glBindBuffer', None, [C.c_uint, C.c_uint])(0x8893, 0)
        indices = (C.c_ushort * 6)(0, 2, 1, 0, 3, 2)
        enable = self.function('glEnable', None, [C.c_uint])
        disable = self.function('glDisable', None, [C.c_uint])
        for capability in [0x0B71, 0x0B90, 0x0C11, 0x0B44]:
            disable(capability)
        if frame['cull']:
            enable(0x0B44)
            self.function('glFrontFace', None, [C.c_uint])(0x0900)
            self.function('glCullFace', None, [C.c_uint])(0x0405 if frame['cull'] == 2 else 0x0404)
        assert frame['blendSrc'] == 5 and frame['blendDst'] in (1, 10)
        enable(0x0BE2)
        self.function('glBlendFunc', None, [C.c_uint, C.c_uint])(0x0302, 1 if frame['blendDst'] == 1 else 0x0303)
        self.function('glViewport', None, [C.c_int]*4)(0, 0, self.width, self.height)
        self.function('glClearColor', None, [C.c_float]*4)(*native['clear'])
        self.function('glClear', None, [C.c_uint])(0x4000)
        self.function('glViewport', None, [C.c_int]*4)(*map(int, frame['viewport']))
        self.function('glDrawElements', None, [C.c_uint, C.c_int, C.c_uint, C.c_void_p])(4, 6, 0x1403, indices)
        self.function('glFinish', None, [])()
        pixels = array('f', [0]) * (self.height * self.width * 4)
        self.function('glReadPixels', None, [C.c_int]*4 + [C.c_uint, C.c_uint, C.c_void_p])(
            0, 0, self.width, self.height, 0x1908, 0x1406, pixels.buffer_info()[0])
        error = self.function('glGetError', C.c_uint, [])()
        assert error == 0, hex(error)
        for attribute in enabled:
            self.function('glDisableVertexAttribArray', None, [C.c_uint])(attribute)
        self.function('glDeleteBuffers', None, [C.c_int, C.POINTER(C.c_uint)])(1, C.byref(buffer))
        self.function('glDeleteProgram', None, [C.c_uint])(program)
        return pixels


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--angle', default='C:/Users/Admin/AppData/Local/Programs/Microsoft VS Code/b26542a094')
    parser.add_argument('--sampler-evidence', type=Path, help='Actual Unity D3D11 bound-texture sampler snapshot.')
    parser.add_argument('--native', type=Path, help='A-produced native.json; render direct original GLSL using its GPU inputs.')
    args = parser.parse_args()
    context = OriginalGles(args.angle)
    try:
        print(json.dumps({key: value for key, value in context.info.items() if key != 'extensions'}))
        if args.native:
            native = json.loads(args.native.read_text(encoding='utf-8-sig'))
            if native['anisotropicFiltering'] == 'ForceEnable':
                assert args.sampler_evidence, 'ForceEnable requires the independently captured bound D3D11 sampler evidence.'
                document = json.loads(args.sampler_evidence.read_text(encoding='utf-8-sig'))
                assert document['ok'] is True
                evidence = document['result']
                assert evidence['qualityBefore'] == evidence['qualityAfter'] == 'ForceEnable'
                assert evidence['api'] == native['graphicsApi'] == 'Direct3D11'
                assert evidence['device'] == native['graphicsDevice']
                for sample in evidence['samples']:
                    assert sample['quality'] == 'ForceEnable' and sample['requestedFilter'] == 'Bilinear'
                    matched = [slot for slot in sample['slots'] if slot['matchedTarget'] and slot['hasSampler']]
                    assert len(matched) == 1, 'Require the exact target texture and its bound sampler, not unrelated state.'
                    context.force_sampler[sample['requestedTextureAniso']] = matched[0]
                assert set([1,2]).issubset(context.force_sampler)
            assert native['width'] == context.width and native['height'] == context.height
            assert not context.info['softwareRenderer'], 'Software reference cannot count as a GPU measurement.'
            witness = native['rasterWitness']
            assert witness['analyticMaxError'] <= .00001
            output = args.native.parent / 'original-glsl'
            output.mkdir(exist_ok=True)
            results = []
            for frame in native['frames']:
                validate_inputs(frame, native)
                path = Path(frame['pixels'])
                assert hashlib.sha256(path.read_bytes()).hexdigest() == frame['pixelsSha256']
                expected = context.render(frame, native)
                actual = array('f')
                actual.frombytes(path.read_bytes())
                assert len(actual) == len(expected) == context.width * context.height * 4
                if witness['flipReadbackY']:
                    stride = context.width * 4
                    actual = array('f', (value for y in reversed(range(context.height))
                        for value in actual[y*stride:(y+1)*stride]))
                mismatch_count, maximum_rgb, maximum_alpha, leak, active_pixels = 0, 0, 0, 0, 0
                x0, y0, width, height = map(int, frame['viewport'])
                for pixel in range(context.width * context.height):
                    mismatch = False
                    y, x = divmod(pixel, context.width)
                    for channel in range(4):
                        offset = pixel * 4 + channel
                        a, b = actual[offset], expected[offset]
                        assert isfinite(a) and isfinite(b), (frame['program'], frame['profile'], pixel, channel)
                        delta = abs(a - b)
                        mismatch |= delta > (2/255 + abs(b)/512 if channel < 3 else 2/255)
                        if channel < 3:
                            maximum_rgb = max(maximum_rgb, delta)
                        else:
                            maximum_alpha = max(maximum_alpha, delta)
                        if not (x0 <= x < x0 + width and y0 <= y < y0 + height):
                            leak = max(leak, abs(a - native['clear'][channel]))
                    mismatch_count += bool(mismatch)
                    active_pixels += any(abs(expected[pixel*4+c]-native['clear'][c]) > 1e-5 for c in range(4))
                target = output / path.name
                target.write_bytes(expected.tobytes())
                def preview(values, filename):
                    rgba = bytes(round(min(1, max(0, values[pixel*4+channel]))*255) if channel<3 else 255
                        for pixel in range(context.width*context.height) for channel in range(4))
                    Image.frombytes('RGBA', (context.width,context.height), rgba).transpose(
                        Image.Transpose.FLIP_TOP_BOTTOM).save(filename)
                preview(expected, target.with_suffix('.reference.png'))
                preview(actual, target.with_suffix('.native.png'))
                preview(array('f', (abs(a-b)*16 for a,b in zip(actual,expected))), target.with_suffix('.difference-x16.png'))
                worst = max(range(len(expected)),key=lambda index:abs(actual[index]-expected[index]))
                worst_pixel = worst//4
                results.append(dict(program=frame['program'], profile=frame['profile'], directOriginalGlsl=True,
                    originalPixels=str(target), originalPixelsSha256=hashlib.sha256(target.read_bytes()).hexdigest(),
                    mismatchPixels=mismatch_count, totalPixels=context.width*context.height,
                    referenceActivePixels=active_pixels,
                    maxAbsRgb=maximum_rgb, maxAbsAlpha=maximum_alpha,
                    worstPixel=dict(x=worst_pixel%context.width,y=worst_pixel//context.width,
                        native=list(actual[worst_pixel*4:worst_pixel*4+4]),
                        original=list(expected[worst_pixel*4:worst_pixel*4+4])),
                    viewportOutsideMaxError=leak, strictPixelGate=mismatch_count == 0 and leak <= 1e-6))
            coverage = {str(program): max(row['referenceActivePixels'] for row in results if row['program']==program)>=32
                        for program in {row['program'] for row in results}}
            report = dict(scope='Independent original-language GPU pixel comparison; independent R still owns acceptance',
                accepted=False, nativeManifestSha256=hashlib.sha256(args.native.read_bytes()).hexdigest(),
                driver=context.info, samplerEvidenceSha256=hashlib.sha256(args.sampler_evidence.read_bytes()).hexdigest() if args.sampler_evidence else None,
                effectiveSamplers=context.sampler_measurements, tolerances=dict(rgb='2/255 + abs(original)/512', alpha='2/255',
                    outsidePhysicalViewport='1e-6', noPerFrameAlignment=True, noEdgeExemption=True),
                allStrictPixelGates=all(row['strictPixelGate'] for row in results),
                visibleReferenceCoverage=coverage, allProgramsExcited=all(coverage.values()), frames=results)
            (args.native.parent / 'original-glsl-comparison.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf-8')
            print(json.dumps(dict(frames=len(results), strictPixelFailures=sum(not row['strictPixelGate'] for row in results))))
            return
        routes = json.loads((HERE.parent / 'projectile-shaders/routes.json').read_text(encoding='utf-8'))
        compiled = []
        for row in routes['programs']:
            program = context.program(Path(row['source']).read_text(encoding='utf-8'))
            context.function('glDeleteProgram', None, [C.c_uint])(program)
            compiled.append(row['program'])
        (HERE / 'original-gles-compile.json').write_text(json.dumps(dict(driver=context.info, compiled=compiled,
            directOriginalGlsl=True, targetPortUsedAsReference=False, pixelComparisonPerformed=False), indent=2)+'\n', encoding='utf-8')
        print(json.dumps(dict(originalProgramsCompiled=len(compiled))))
    finally:
        context.close()


if __name__ == '__main__':
    main()
