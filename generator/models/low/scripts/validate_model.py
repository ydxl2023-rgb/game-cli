"""Read-only Blender model audit; run with --python-exit-code 1.

Example:
blender --background model.blend --python-exit-code 1 --python validate_model.py -- \
    --root Model_ROOT --target-triangles 2000 --catalog animation-catalog.json \
    --expected-actions 369 --output model-audit.json

Counts evaluated geometry in the explicitly selected delivery scope. This is
not a source-motion comparison or an independent GLB playback test.
"""
import argparse
import json
import math
import sys
from pathlib import Path

import bpy


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__)
    scope = parser.add_mutually_exclusive_group(required=True)
    scope.add_argument('--root', help='Model root object, including its descendants')
    scope.add_argument('--mesh', action='append', help='Explicit mesh object; repeat for attachments')
    parser.add_argument('--target-triangles', type=int, default=2000)
    parser.add_argument('--tolerance', type=int, default=0, help='Allowed absolute triangle deviation')
    parser.add_argument('--max-influences', type=int, default=4)
    parser.add_argument('--expected-bones', type=int)
    parser.add_argument('--expected-actions', type=int)
    parser.add_argument('--catalog', type=Path, help='JSON array of entries with an action name')
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if args.target_triangles <= 0 or args.tolerance < 0 or args.max_influences < 1:
        parser.error('Triangle target and influence limit must be positive; tolerance must be nonnegative')
    return args


def audit(args):
    errors = []
    warnings = []
    if args.root:
        root = bpy.data.objects.get(args.root)
        if root is None:
            errors.append(f'Missing model root: {args.root}')
        objects = [root, *root.children_recursive] if root else []
        meshes = [o for o in objects if o.type == 'MESH' and not o.hide_render]
    else:
        objects = []
        meshes = []
        for name in dict.fromkeys(args.mesh):
            obj = bpy.data.objects.get(name)
            if obj is None or obj.type != 'MESH':
                errors.append(f'Missing mesh object: {name}')
            else:
                meshes.append(obj)
    if not meshes:
        errors.append('No delivery mesh in the selected scope')

    rigs = {o for o in objects if o.type == 'ARMATURE'}
    mesh_results = []
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in meshes:
        armatures = [m.object for m in obj.modifiers if m.type == 'ARMATURE' and m.object]
        rigs.update(armatures)
        bone_names = {b.name for rig in armatures for b in rig.data.bones}
        group_ids = {g.index for g in obj.vertex_groups if g.name in bone_names}
        max_influences = 0
        bad_weights = []
        if armatures:
            for vertex in obj.data.vertices:
                weights = [g.weight for g in vertex.groups if g.group in group_ids and g.weight > 1e-7]
                max_influences = max(max_influences, len(weights))
                if (not weights or any(not math.isfinite(w) for w in weights)
                        or abs(sum(weights) - 1) > 1e-4 or len(weights) > args.max_influences):
                    bad_weights.append(vertex.index)
            if bad_weights:
                errors.append(f'{obj.name}: invalid skin weights at {len(bad_weights)} vertices')

        if any(not math.isfinite(v) for row in obj.matrix_world for v in row):
            errors.append(f'{obj.name}: non-finite object transform')
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        try:
            mesh.calc_loop_triangles()
            triangles = len(mesh.loop_triangles)
            if any(not math.isfinite(c) for vertex in mesh.vertices for c in vertex.co):
                errors.append(f'{obj.name}: non-finite evaluated vertex')
            if not mesh.vertices or not triangles:
                errors.append(f'{obj.name}: empty evaluated geometry')
            if not mesh.materials:
                warnings.append(f'{obj.name}: no material slots; review default/vertex-color appearance')
            elif any(p.material_index >= len(mesh.materials) or mesh.materials[p.material_index] is None
                     for p in mesh.polygons):
                errors.append(f'{obj.name}: polygon references an unassigned material')
            mesh_results.append(dict(name=obj.name, vertices=len(mesh.vertices), triangles=triangles,
                                     materialSlots=len(mesh.materials), maxInfluences=max_influences,
                                     invalidWeightVertices=len(bad_weights),
                                     invalidWeightExamples=bad_weights[:10]))
        finally:
            evaluated.to_mesh_clear()

    triangles = sum(m['triangles'] for m in mesh_results)
    if abs(triangles - args.target_triangles) > args.tolerance:
        errors.append(f'Triangle budget mismatch: {triangles}, target {args.target_triangles}, tolerance {args.tolerance}')
    for rig in rigs:
        for bone in rig.pose.bones:
            if any(not math.isfinite(v) for row in bone.matrix for v in row):
                errors.append(f'{rig.name}/{bone.name}: non-finite current bone pose')
    bone_count = sum(len(rig.data.bones) for rig in rigs)
    if args.expected_bones is not None and bone_count != args.expected_bones:
        errors.append(f'Bone count mismatch: {bone_count}, expected {args.expected_bones}')

    actions = list(bpy.data.actions)
    if args.catalog:
        try:
            entries = json.loads(args.catalog.read_text(encoding='utf-8'))
            if not isinstance(entries, list) or any(not isinstance(e, dict) or not isinstance(e.get('action'), str)
                                                    or not e['action'] for e in entries):
                raise ValueError('Catalog must be an array of objects with nonempty action names')
            names = [entry['action'] for entry in entries]
            if len(set(names)) != len(names):
                errors.append('Duplicate action names in catalog')
            missing = [name for name in names if bpy.data.actions.get(name) is None]
            if missing:
                errors.append(f'Missing catalog actions: {missing[:10]} (total {len(missing)})')
            actions = [bpy.data.actions[name] for name in names if bpy.data.actions.get(name) is not None]
        except (OSError, ValueError) as ex:
            errors.append(f'Cannot read action catalog: {ex}')
            actions = []
    if args.expected_actions is not None and len(actions) != args.expected_actions:
        errors.append(f'Action count mismatch: {len(actions)}, expected {args.expected_actions}')
    for action in actions:
        if not all(math.isfinite(v) for v in action.frame_range):
            errors.append(f'{action.name}: non-finite action frame range')
        if not action.use_fake_user and action.users == 0:
            errors.append(f'{action.name}: no persistent user; may be lost on save')

    return dict(schema='lowpoly-model-audit/1', blenderVersion=bpy.app.version_string,
                file=bpy.data.filepath, scope=dict(root=args.root, meshes=args.mesh),
                targetTriangles=args.target_triangles, tolerance=args.tolerance,
                triangles=triangles, meshes=mesh_results, bones=bone_count, actions=len(actions),
                currentPoseFinite=not any('non-finite' in e for e in errors),
                warnings=warnings, errors=errors, passed=not errors,
                limitations=['No comparison against source animation poses',
                             'No independent exported-file playback verification',
                             'No visual validation'])


def main():
    args = parse_args()
    report = audit(args)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps(report, ensure_ascii=True), flush=True)
    if not report['passed']:
        raise RuntimeError('LOWPOLY model audit failed; see the JSON report')


if __name__ == '__main__':
    main()
