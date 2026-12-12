"""Port each missing original compiled GLSL program without merging its arithmetic into a replacement effect."""
from pathlib import Path
import hashlib
import json
import re

HERE = Path(__file__).resolve().parent
AUDIT = HERE.parent / 'projectile-audit'
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def declaration(line):
    match = re.fullmatch(r'(uniform|attribute|varying)\s+(?:(lowp|mediump|highp)\s+)?(\w+)\s+(\w+)(\[\d+\])?;', line.strip())
    if not match:
        return None
    kind, precision, native_type, name, array = match.groups()
    mapped = native_type.replace('vec', 'float')
    if precision == 'mediump' and native_type.startswith('vec'):
        mapped = native_type.replace('vec', 'half')
    if precision == 'mediump' and native_type == 'float':
        mapped = 'half'
    # ShaderLab serializes these source flag properties as Float. Preserve their numeric 0/1 tests.
    if kind == 'uniform' and native_type == 'int':
        mapped = 'float'
    return dict(kind=kind, precision=precision, type=mapped, originalType=native_type, name=name, array=array or '')


def convert(text):
    text = re.sub(r'\bmediump\s+vec([234])', r'half\1', text)
    text = re.sub(r'\bmediump\s+float', 'half', text)
    text = re.sub(r'\b(?:highp|lowp)\s+', '', text)
    text = re.sub(r'\bvec([234])', r'float\1', text)
    text = text.replace('texture2D(', 'tex2D(').replace('fract(', 'frac(')
    dimensions = {name: int(size or 1) for _, size, name in re.findall(
        r"\b(float|half|int|bool)([234]?)\s+(\w+)", text)}
    dimensions['_UVNoiseIntensity'] = 1

    def constructor(match):
        size, argument, variable, swizzle = match.groups()
        dimension = len(swizzle) if swizzle else dimensions.get(variable)
        if dimension == 1:
            return '(' + argument + ').' + 'x' * int(size)
        return match.group(0)

    return re.sub(r'\bfloat([234])\(((\w+)(?:\.([xyzwrgba]+))?)\)', constructor, text)


def parse_stage(source, stage):
    body = source.split('#ifdef ' + stage + '\n', 1)[1]
    if stage == 'VERTEX':
        body = body.split('#ifdef FRAGMENT', 1)[0]
    # Both native stages end with their outer #endif and contain no conditional arithmetic.
    body = body.rsplit('#endif', 1)[0]
    header, function = body.split('void main()\n', 1)
    declarations = [value for line in header.splitlines() if (value := declaration(line))]
    locals_ = [line for line in header.splitlines() if re.match(
        r'^(?:(?:mediump|highp|lowp)\s+)?(?:vec[234]|float|int|bool)\s+\w+;', line)]
    assert not re.search(r'^\s*#', function, re.M)
    return declarations, '\n'.join(locals_), function


def port_program(program, source):
    vertex, vertex_locals, vertex_function = parse_stage(source, 'VERTEX')
    fragment, fragment_locals, fragment_function = parse_stage(source, 'FRAGMENT')
    uniforms = {}
    for row in vertex + fragment:
        if row['kind'] == 'uniform':
            old = uniforms.setdefault(row['name'], row)
            assert old == row, (program, row['name'])
    inputs = [row for row in vertex if row['kind'] == 'attribute']
    varyings = [row for row in vertex if row['kind'] == 'varying']
    assert {(row['name'], row['type']) for row in varyings} == {
        (row['name'], row['type']) for row in fragment if row['kind'] == 'varying'}
    lines = ['// Original program ' + str(program) + ', source GLSL SHA256 '
             + hashlib.sha256(source.encode()).hexdigest()]
    for row in uniforms.values():
        if row['name'] == '_Time' or row['name'].startswith('hlslcc_mtx4x4'):
            continue
        lines.append(row['type'] + ' ' + row['name'] + row['array'] + ';')
    lines += ['struct SourceInput', '{']
    for row in inputs:
        semantic = row['name'].removeprefix('in_')
        lines.append('    ' + row['type'] + ' ' + row['name'] + ' : ' + semantic + ';')
    lines += ['};', 'struct SourceOutput', '{', '    float4 position : SV_POSITION;']
    for row in varyings:
        semantic = row['name'].removeprefix('vs_')
        lines.append('    ' + row['type'] + ' ' + row['name'] + ' : ' + semantic + ';')
    lines += ['};', 'SourceOutput SourceVert(SourceInput input)', '{', '    SourceOutput output = (SourceOutput)0;',
              '    float4x4 sourceObjectToWorld = transpose(unity_ObjectToWorld);',
              '    float4x4 sourceMatrixVP = transpose(UNITY_MATRIX_VP);']
    native_vertex = convert(vertex_locals + '\n' + vertex_function.strip()[1:-1])
    native_vertex = native_vertex.replace('hlslcc_mtx4x4unity_ObjectToWorld', 'sourceObjectToWorld')
    native_vertex = native_vertex.replace('hlslcc_mtx4x4unity_MatrixVP', 'sourceMatrixVP')
    native_vertex = re.sub(r'\bgl_Position\b', 'output.position', native_vertex)
    for row in inputs:
        native_vertex = re.sub(r'\b' + row['name'] + r'\b', 'input.' + row['name'], native_vertex)
    for row in varyings:
        native_vertex = re.sub(r'\b' + row['name'] + r'\b', 'output.' + row['name'], native_vertex)
    native_vertex = native_vertex.replace('return;', 'return output;')
    lines += [native_vertex.strip(), '}', 'half4 SourceFrag(SourceOutput input) : SV_Target', '{', '    half4 output = 0;']
    native_fragment = convert(fragment_locals + '\n' + fragment_function.strip()[1:-1])
    for row in varyings:
        native_fragment = re.sub(r'\b' + row['name'] + r'\b', 'input.' + row['name'], native_fragment)
    native_fragment = native_fragment.replace('SV_Target0', 'output').replace('return;', 'return output;')
    lines += [native_fragment.strip(), '}']
    return '\n'.join(lines) + '\n', dict(program=program, uniforms=list(uniforms.values()), vertexInputs=inputs,
                                        interpolators=varyings)


def property_line(row):
    name, description = row['m_Name'], row['m_Description'].replace('"', "'")
    defaults = [row['m_DefValue[' + str(index) + ']'] for index in range(4)]
    kind = row['m_Type']
    if kind == 4:
        return f'        {name} ("{description}", 2D) = "{row["m_DefTexture"]["m_DefaultName"]}" {{}}'
    if kind in (0, 1):
        value = '(' + ','.join(format(value, '.9g') for value in defaults) + ')'
        flags = '[HDR] ' if row['m_Flags'] & 16 else ''
        return f'        {flags}{name} ("{description}", {"Color" if kind == 0 else "Vector"}) = {value}'
    assert kind in (2, 3), (name, kind)
    return f'        {name} ("{description}", Float) = {format(defaults[0], ".9g")}'


def main():
    audit = read(AUDIT / 'mechanisms.json')
    programs = audit['summary']['additionalProgramsOutsideInstalledPorts']
    assert len(programs) == 56
    shader_source = Path(audit['shaderSource']['path'])
    assert digest(shader_source) == audit['shaderSource']['sha256']
    shader = read(shader_source)
    properties = shader['m_ParsedForm']['m_PropInfo']['m_Props']
    property_names = {row['m_Name'] for row in properties}
    code, rows = [], []
    (HERE / 'programs').mkdir(exist_ok=True)
    for index, program in enumerate(programs):
        source_path = AUDIT / ('program-' + str(program) + '.glsl')
        source = source_path.read_text(encoding='utf-8')
        target, row = port_program(program, source)
        path = HERE / 'programs' / ('program-' + str(program) + '.hlsl')
        path.write_text(target, encoding='utf-8')
        row.update(source=str(source_path), sourceSha256=digest(source_path), target=str(path),
                   targetSha256=digest(path), keyword='SOURCE_PROGRAM_' + str(program))
        materials = [material for material in audit['materials'] if program in material['programs']]
        row['sourceKeywords'] = materials[0]['keywords']
        row['materials'] = [dict(cab=material['cab'], pathId=material['pathId'], sha256=material['rawSha256'],
                                 name=material['name'], consumers=material['consumers']) for material in materials]
        for uniform in row['uniforms']:
            name = uniform['name']
            if name in ('_Time',) or name.startswith('hlslcc_mtx4x4') or name.endswith('_ST'):
                continue
            assert name in property_names, (program, name)
        rows.append(row)
        code += [('        #if ' if index == 0 else '        #elif ') + 'defined(' + row['keyword'] + ')', target]
    code += ['        #else', '        #error Exact_original_program_keyword_is_required', '        #endif']
    header = '''// Mechanical operation-preserving ports of 56 exact original UberParticleShader programs.
// No existing shader, material, prefab, GUID or chapter resource is replaced.
Shader "Miniwow/SourceBattleProjectileParticle"
{
    Properties
    {
'''
    properties_block = '\n'.join(property_line(row) for row in properties)
    pipeline = '''
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="true" }
        Cull [_CullMode]
        ZWrite [_ZWriteMode]
        ZTest [_ZTestMode]
        Blend [_BlendModeSrc] [_BlendModeDst]
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Pass
        {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex SourceVert
            #pragma fragment SourceFrag
'''
    pipeline += '            #pragma shader_feature_local __ UISTENCILCUT\n'
    axis = '            #pragma multi_compile_local ' + ' '.join('SOURCE_PROGRAM_' + str(program) for program in programs)
    target = header + properties_block + pipeline + axis + '\n            #include "UnityCG.cginc"\n'
    target += '\n'.join(code) + '\n            ENDCG\n        }\n    }\n}\n'
    shader_path = HERE / 'SourceBattleProjectileParticle.shader'
    shader_path.write_text(target, encoding='utf-8')
    result = dict(scope='56 exact original missing shader programs; mechanism only, no later native particle content',
                  shaderSource=audit['shaderSource'], sourceAuditSha256=digest(AUDIT / 'mechanisms.json'),
                  shader=dict(source=str(shader_path), sha256=digest(shader_path),
                              destination='Assets/Data/Widgets/Battle/SourceBattleProjectileParticle.shader'),
                  programs=rows)
    (HERE / 'routes.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(programs=len(rows), shaderBytes=shader_path.stat().st_size, shaderSha256=digest(shader_path))))


if __name__ == '__main__':
    main()
