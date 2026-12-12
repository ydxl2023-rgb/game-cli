"""Decode the four active mainline particle Animator controllers into exact native curve inputs."""
from pathlib import Path
import hashlib
import json
import math
import struct
import sys
import zlib

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def sample(track, time):
    start, coefficients = max((entry for entry in track if entry[0] <= time + 1e-7), key=lambda entry: entry[0])
    delta = 0 if start < 0 else max(0, time - start)
    a, b, c, d = coefficients
    return ((a * delta + b) * delta + c) * delta + d


def main():
    audit_path = HERE.parent / 'projectile-audit/mechanisms.json'
    audit = read(audit_path)
    directory = SOURCE / 'extracted-resources/assets/data/effects/anim'
    catalog_path = directory / '_subassets/AssetBundle/share_assets_data_effects_anim.bundle__e550e386defa.json'
    catalog = {row['asset']['m_PathID']: path for path, row in read(catalog_path)['m_Container']}
    result = []
    null_controllers = []
    checked = 0
    for root in audit['roots']:
        for component in root['extraComponents']:
            if component['type'] != 'Animator':
                continue
            identity = component['raw']['m_Controller']['m_PathID']
            if not identity:
                null_controllers.append(dict(particle=root['particle'], source=component))
                continue
            controller_path = directory / (Path(catalog[identity]).name + '.json')
            controller = read(controller_path)
            layers = controller['m_Controller']['m_LayerArray']
            machine = controller['m_Controller']['m_StateMachineArray'][0]['data']
            states = machine['m_StateConstantArray']
            assert len(layers) == len(states) == 1 and machine['m_DefaultState'] == 0
            state = states[0]['data']
            assert not state['m_TransitionConstantArray'] and not machine['m_AnyStateTransitionConstantArray']
            assert not controller['m_Controller']['m_Values']['data']['m_ValueArray']
            clip_id = controller['m_AnimationClips'][0]['m_PathID']
            clip_path = directory / (Path(catalog[clip_id]).name + '.json')
            clip = read(clip_path)
            encoded = clip['m_MuscleClip']['m_Clip']['data']
            stream = encoded['m_StreamedClip']
            assert encoded['m_DenseClip']['m_CurveCount'] == 0 and not encoded['m_ConstantClip']['data']
            tracks = [[] for _ in range(stream['curveCount'])]
            raw = struct.pack('<' + 'I' * len(stream['data']), *stream['data'])
            offset = 0
            while offset < len(raw):
                time, count = struct.unpack_from('<fi', raw, offset)
                offset += 8
                for _ in range(count):
                    index, *coefficients = struct.unpack_from('<i4f', raw, offset)
                    offset += 20
                    tracks[index].append((time, coefficients))
            bundle = Path(root['bundle']['path'])
            extended = Path(chr(92) * 2 + '?' + chr(92) + str(bundle.resolve()))
            env = UnityPy.load(extended.read_bytes())
            original = next(obj for obj in env.objects if obj.assets_file.name == root['sourceCab']
                            and str(obj.path_id) == root['rootPathId'])
            nodes = []
            paths = {}

            def walk(pointer, parent, is_root=False):
                transform = pointer.read()
                game_object = transform.m_GameObject.read()
                path = '' if is_root else (parent + '/' if parent else '') + game_object.m_Name
                tree = pointer.read_typetree()
                nodes.append(dict(path=path, name=game_object.m_Name, active=bool(game_object.m_IsActive),
                                  position=tree['m_LocalPosition'], rotation=tree['m_LocalRotation'],
                                  scale=tree['m_LocalScale']))
                assert paths.setdefault(zlib.crc32(path.encode()), path) == path
                for child in transform.m_Children:
                    walk(child, path)

            walk(original.read().m_Component[0].component, '', True)
            animator_path = component['path'].split('/', 2)[2] if component['path'].count('/') > 1 else ''
            if animator_path:
                nodes = [dict(node, path=node['path'][len(animator_path):].lstrip('/')) for node in nodes
                         if node['path'] == animator_path or node['path'].startswith(animator_path + '/')]
                paths = {zlib.crc32(node['path'].encode()): node['path'] for node in nodes}
            duration = clip['m_MuscleClip']['m_StopTime']
            curves = []
            index = 0
            for binding in clip['m_ClipBindingConstant']['genericBindings']:
                assert binding['typeID'] in (1, 4)
                target_path = paths.get(binding['path'])
                if binding['typeID'] == 4:
                    assert binding['attribute'] == 1
                    properties = ['m_LocalPosition.' + axis for axis in 'xyz']
                else:
                    assert binding['attribute'] == zlib.crc32(b'm_IsActive')
                    properties = ['m_IsActive']
                for prop in properties:
                    track = tracks[index]
                    discrete = prop == 'm_IsActive'
                    times = sorted({0.0, duration} | {time for time, _ in track if 0 <= time <= duration})
                    keys = []
                    for time in times:
                        previous = max((entry for entry in track if entry[0] < time), key=lambda entry: entry[0], default=track[0])
                        current = max((entry for entry in track if entry[0] <= time), key=lambda entry: entry[0])
                        delta = max(0, time - previous[0]) if previous[0] >= 0 else 0
                        a, b, c, _ = previous[1]
                        incoming = 0 if discrete else (3 * a * delta + 2 * b) * delta + c
                        keys.append(dict(time=time, value=sample(track, time), inTangent=incoming,
                                         outTangent=0 if discrete else current[1][2]))
                    samples = [dict(time=time, value=sample(track, time)) for time in sorted(
                        {duration * step / 32 for step in range(33)} | set(times))]
                    # Independent polynomial/Hermite equivalence before sending native curves to Unity.
                    for point in samples:
                        time = point['time']
                        if discrete or time == duration:
                            continue
                        right = next(key for key in keys[1:] if key['time'] > time)
                        left = keys[keys.index(right) - 1]
                        delta = right['time'] - left['time']
                        t = (time - left['time']) / delta
                        value = (2*t*t*t-3*t*t+1)*left['value'] + (t*t*t-2*t*t+t)*delta*left['outTangent']
                        value += (-2*t*t*t+3*t*t)*right['value'] + (t*t*t-t*t)*delta*right['inTangent']
                        assert abs(value - point['value']) < 0.001, (root['particle'], prop, time, value, point['value'])
                        checked += 1
                    curves.append(dict(path=target_path, sourcePathHash=binding['path'],
                                       component='GameObject' if discrete else 'Transform',
                                       property=prop, discrete=discrete, keys=keys, expectedSamples=samples,
                                       missingOriginalTarget=target_path is None))
                    index += 1
            assert index == stream['curveCount']
            names = dict(controller['m_TOS'])
            result.append(dict(particle=root['particle'], animatorPath=animator_path, sourceAnimator=component,
                controllerSource=str(controller_path), controllerSha256=digest(controller_path), controllerRaw=controller,
                clipSource=str(clip_path), clipSha256=digest(clip_path), clipRaw=clip,
                state=dict(name=names[state['m_NameID']], speed=state['m_Speed'], cycleOffset=state['m_CycleOffset'],
                           writeDefaultValues=state['m_WriteDefaultValues']),
                clip=dict(name=clip['m_Name'], duration=duration, frameRate=clip['m_SampleRate'],
                          loop=clip['m_MuscleClip']['m_LoopTime'], curves=curves), nodes=nodes,
                destination='Assets/Data/Widgets/Battle/SourceAnimations/' + clip['m_Name']))
    payload = dict(scope='Original particle animation capability inputs only; no later chapter native particle content',
                   sourceAuditSha256=digest(audit_path), sourceCatalogSha256=digest(catalog_path),
                   activeControllers=result, nullControllers=null_controllers, polynomialSamplesChecked=checked)
    (HERE / 'source.json').write_text(json.dumps(payload, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(controllers=len(result), nullControllers=len(null_controllers),
                          curves=sum(len(row['clip']['curves']) for row in result), polynomialSamplesChecked=checked)))


if __name__ == '__main__':
    main()
