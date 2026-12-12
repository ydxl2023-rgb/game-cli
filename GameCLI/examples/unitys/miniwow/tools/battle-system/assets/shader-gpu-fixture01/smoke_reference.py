"""Exercise the independent original-language renderer on real source inputs; this is not a Unity pixel comparison."""
from pathlib import Path
import json
import math
from gles_reference import OriginalGles

HERE = Path(__file__).resolve().parent
SOURCE = HERE.parent / 'projectile-shaders'


def main():
    materials = json.loads((SOURCE / 'materials.json').read_text(encoding='utf-8'))
    routes = json.loads((SOURCE / 'routes.json').read_text(encoding='utf-8'))
    originals = {row['program']: row for row in materials['representatives']}
    shader = json.loads(Path(routes['shaderSource']['path']).read_text(encoding='utf-8'))
    defaults = {row['m_Name']: [row['m_DefValue[' + str(index) + ']'] for index in range(4)]
                for row in shader['m_ParsedForm']['m_PropInfo']['m_Props']}
    native = dict(width=96, height=96, colorSpace='Gamma', anisotropicFiltering='Enable',
                  textureImports=materials['textureImports'], clear=[.03125, .0625, .125, .25])
    context = OriginalGles('C:/Users/Admin/AppData/Local/Programs/Microsoft VS Code/b26542a094')
    results = []
    try:
        for row in routes['programs']:
            original = originals[row['program']]
            properties = original['raw']['m_SavedProperties']
            floats, colors, texenvs = map(dict, [properties['m_Floats'], properties['m_Colors'], properties['m_TexEnvs']])
            uniforms = {}
            for uniform in row['uniforms']:
                name = uniform['name']
                if name == '_Time' or name.startswith('hlslcc_') or uniform['originalType'] == 'sampler2D':
                    continue
                if name.endswith('_ST'):
                    tex = texenvs[name[:-3]]
                    value = [tex['m_Scale']['x'], tex['m_Scale']['y'], tex['m_Offset']['x'], tex['m_Offset']['y']]
                elif name in colors:
                    value = [colors[name][component] for component in 'rgba']
                elif name in floats:
                    value = [floats[name], 0, 0, 0]
                else:
                    value = defaults[name]
                uniforms[name] = value
            frame = dict(program=row['program'], profile='original', sourceGlsl=row['source'],
                sourceGlslSha256=row['sourceSha256'], time=[.0185, .37, .74, 1.11],
                objectToWorldRows=[[int(i == j) for j in range(4)] for i in range(4)],
                viewProjectionRows=[[int(i == j) for j in range(4)] for i in range(4)],
                uniformValues=uniforms, uniformDefinitions=row['uniforms'], textureBindings=original['textures'],
                stressUv=False, vertexColor=1, viewport=[0, 0, 96, 96],
                blendSrc=floats['_BlendModeSrc'], blendDst=floats['_BlendModeDst'], cull=floats['_CullMode'])
            values = context.render(frame, native)
            assert all(math.isfinite(value) for value in values), row['program']
            results.append(dict(program=row['program'], finitePixels=96*96, minimum=min(values), maximum=max(values)))
        (HERE / 'reference-render-smoke.json').write_text(json.dumps(dict(driver=context.info,
            directOriginalGlsl=True, sourceProgramsRendered=len(results), actualPortPixelsCompared=False,
            accepted=False, results=results), indent=2)+'\n', encoding='utf-8')
        print(json.dumps(dict(originalProgramsRendered=len(results), noUnityComparison=True)))
    finally:
        context.close()


if __name__ == '__main__':
    main()
