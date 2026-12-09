using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Consumes battle visuals without feeding collision or timing back into simulation.</summary>
    public sealed class BattlePresentation : IDisposable
    {
        /// <summary>Resolved authored resources.</summary>
        private readonly BattlePresentationCatalog catalog;

        /// <summary>Preloaded shared asset handles.</summary>
        private readonly IReadOnlyDictionary<string, UnityEngine.Object> resources;

        /// <summary>Actor presentation lookup owned by the display world.</summary>
        private readonly Func<int, ActorShape> findShape;

        /// <summary>Owned transient visuals by logical identity.</summary>
        private readonly Dictionary<long, Visual> visuals = new Dictionary<long, Visual>();

        /// <summary>Detached projectile launch and impact visuals.</summary>
        private readonly List<GameObject> oneShots = new List<GameObject>();

        /// <summary>Bind existing resources without acquiring gameplay authority.</summary>
        /// <param name="definitions">Authored resource definitions.</param>
        /// <param name="assets">Preloaded resources.</param>
        /// <param name="lookup">Actor presentation lookup.</param>
        public BattlePresentation(BattlePresentationCatalog definitions,
            IReadOnlyDictionary<string, UnityEngine.Object> assets, Func<int, ActorShape> lookup)
        {
            catalog = definitions;
            resources = assets;
            findShape = lookup;
        }

        /// <summary>Apply a logical presentation command.</summary>
        /// <param name="command">Immutable logical command.</param>
        public void Apply(BattleVisualCommand command)
        {
            if (command.kind == BattleVisualKind.Stop)
            {
                if (command.impacted && visuals.TryGetValue(command.visualId, out var impact)
                    && impact.command.kind == BattleVisualKind.Bullet
                    && !string.IsNullOrEmpty(impact.projectile.hitEffectPath))
                {
                    var offset = command.targetActorId == 0 ? Vector3.zero
                        : Bone(command.targetActorId, impact.command.targetBone).position
                            - findShape(command.targetActorId).transform.position;
                    PlayOneShot((GameObject)resources[impact.projectile.hitEffectPath],
                        ToVector(command.position) + offset);
                }
                Stop(command.visualId);

                return;
            }
            if (command.kind == BattleVisualKind.MoveBullet)
            {
                if (visuals.TryGetValue(command.visualId, out var bullet))
                {
                    var position = ToVector(command.position);
                    var targetOffset = command.targetActorId == 0 ? bullet.sourceOffset
                        : Bone(command.targetActorId, bullet.command.targetBone).position
                            - findShape(command.targetActorId).transform.position;
                    var presented = position + Vector3.Lerp(bullet.sourceOffset, targetOffset, command.progress.Float);
                    var movement = presented - bullet.root.transform.position;
                    if (movement.sqrMagnitude > 0f && bullet.projectile.euler)
                        bullet.root.transform.rotation = Quaternion.LookRotation(movement);
                    bullet.root.transform.position = presented;
                }

                return;
            }
            if (command.kind == BattleVisualKind.Play)
            {
                findShape(command.targetActorId).Play(command.path);

                return;
            }

            var visual = new Visual
            {
                command = command,
                root = new GameObject("BattleVisual_" + command.visualId),
                duration = command.duration.Float
            };

            visual.root.SetActive(false);

            switch (command.kind)
            {
                case BattleVisualKind.Effect:
                    var options = catalog.effects[command.path];
                    var effect = options[command.level > 0 ? command.level - 1 : 0];
                    var prefab = (GameObject)resources[effect.path];
                    var bone = findShape(command.targetActorId).GetBoneNogPoint(effect.bone);
                    var instance = UnityEngine.Object.Instantiate(prefab, visual.root.transform, false);
                    PrepareInstance(instance);
                    var settings = instance.GetComponent<LegacyEffectSettings>();
                    bool follow = effect.follow == 1 && !(settings && settings.forceUnfollow);
                    instance.transform.SetPositionAndRotation(bone.position,
                        effect.follow == 1 ? bone.rotation
                            : findShape(command.targetActorId).GetBoneNogPoint("6").rotation);
                    instance.transform.Rotate(prefab.transform.rotation.eulerAngles);
                    if (follow)
                        visual.root.transform.SetParent(bone, false);
                    instance.transform.SetParent(visual.root.transform, true);
                    instance.transform.localScale = prefab.transform.localScale;
                    if (effect.follow != 1)
                        instance.transform.Translate(prefab.transform.position, Space.World);
                    break;
                case BattleVisualKind.Sound:
                    var sound = catalog.sounds[command.path];
                    var audio = visual.root.AddComponent<AudioSource>();
                    audio.clip = (AudioClip)resources[sound.path];
                    audio.loop = sound.loop;
                    visual.duration = sound.loop ? -1f : audio.clip.length;
                    break;
                case BattleVisualKind.Bullet:
                    var projectilePrefab = (GameObject)resources[catalog.bullets[command.path]];
                    var projectile = UnityEngine.Object.Instantiate(projectilePrefab,
                        visual.root.transform, false);
                    projectile.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    PrepareInstance(projectile);
                    visual.projectile = catalog.projectiles[command.path];
                    visual.sourceOffset = Bone(command.sourceActorId, command.sourceBone).position
                        - findShape(command.sourceActorId).transform.position;
                    visual.root.transform.position = ToVector(command.position) + visual.sourceOffset;
                    var destinationOffset = command.targetActorId == 0 ? visual.sourceOffset
                        : Bone(command.targetActorId, command.targetBone).position
                            - findShape(command.targetActorId).transform.position;
                    var direction = ToVector(command.targetPosition) + destinationOffset
                        - visual.root.transform.position;
                    if (direction.sqrMagnitude > 0f)
                        visual.root.transform.rotation = Quaternion.LookRotation(direction);
                    if (!string.IsNullOrEmpty(visual.projectile.fireEffectPath))
                        PlayOneShot((GameObject)resources[visual.projectile.fireEffectPath],
                            visual.root.transform.position);
                    visual.duration = -1f;
                    break;
                case BattleVisualKind.Chain:
                    visual.chain = catalog.chains[command.path];
                    var chain = UnityEngine.Object.Instantiate((GameObject)resources[visual.chain.path],
                        visual.root.transform, false);
                    PrepareInstance(chain);
                    visual.line = chain.GetComponentInChildren<LineRenderer>(true);
                    visual.line.useWorldSpace = true;
                    if (command.mode == 1 && command.actorIds.Length > 1)
                        visual.duration *= command.actorIds.Length - 1;
                    if (!string.IsNullOrEmpty(visual.chain.hitEffectPath))
                    {
                        var hit = UnityEngine.Object.Instantiate((GameObject)resources[visual.chain.hitEffectPath],
                            visual.root.transform, false);
                        PrepareInstance(hit);
                        visual.hit = hit.transform;
                        hit.transform.position = Bone(command.targetActorId, command.targetBone).position
                            + new Vector3(visual.chain.offsetX, visual.chain.offsetY, visual.chain.offsetZ);
                    }
                    break;
                case BattleVisualKind.Skin:
                    visual.skin = catalog.skins[command.path];
                    if (visual.duration == 0f)
                        visual.duration = -1f;
                    visual.curve = new AnimationCurve(visual.skin.curveKeys.Select(value =>
                        new Keyframe(value[0], value[1], value[2], value[3])).ToArray());
                    var shape = findShape(command.targetActorId);
                    foreach (var renderer in shape.transform.GetComponentsInChildren<Renderer>())
                    {
                        if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer))
                            continue;
                        if (!renderer.sharedMaterials.Any(value => value && value.renderQueue < 2450))
                            continue;

                        var overlay = new GameObject("SkinOverlay");
                        overlay.layer = renderer.gameObject.layer;
                        overlay.transform.SetParent(renderer.transform, false);
                        visual.overlays.Add(overlay);
                        Renderer copy;
                        if (renderer is SkinnedMeshRenderer skinned)
                        {
                            var mesh = overlay.AddComponent<SkinnedMeshRenderer>();
                            mesh.sharedMesh = skinned.sharedMesh;
                            mesh.bones = skinned.bones;
                            mesh.rootBone = skinned.rootBone;
                            mesh.localBounds = skinned.localBounds;
                            for (int index = 0; index < skinned.sharedMesh.blendShapeCount; index++)
                                mesh.SetBlendShapeWeight(index, skinned.GetBlendShapeWeight(index));
                            copy = mesh;
                        }
                        else
                        {
                            overlay.AddComponent<MeshFilter>().sharedMesh
                                = renderer.GetComponent<MeshFilter>().sharedMesh;
                            copy = overlay.AddComponent<MeshRenderer>();
                        }

                        var material = new Material((Material)resources[visual.skin.materialPath]);
                        var original = renderer.sharedMaterials.FirstOrDefault(value => value
                            && value.HasProperty("_NormalMap"));
                        if (original && material.HasProperty("_ReplaceNormalMap"))
                            material.SetTexture("_ReplaceNormalMap", original.GetTexture("_NormalMap"));
                        visual.materials.Add(material);
                        copy.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                    }
                    break;
                default:
                    UnityEngine.Object.Destroy(visual.root);
                    throw new InvalidOperationException("Unknown battle visual command.");
            }

            foreach (var collider in visual.root.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            visual.particles = visual.root.GetComponentsInChildren<ParticleSystem>(true);
            visuals.Add(command.visualId, visual);
            visual.root.SetActive(true);
            foreach (var audio in visual.root.GetComponentsInChildren<AudioSource>())
                audio.Play();
        }

        /// <summary>Advance presentation lifetimes and animated endpoints only.</summary>
        /// <param name="deltaTime">Render time step.</param>
        public void Update(float deltaTime)
        {
            var finished = new List<long>();
            foreach (var pair in visuals)
            {
                var visual = pair.Value;
                visual.elapsed += deltaTime;
                if (visual.chain != null)
                    UpdateChain(visual);
                if (visual.skin != null)
                {
                    float value = visual.curve.Evaluate(visual.elapsed);
                    foreach (var material in visual.materials)
                    {
                        foreach (var parameter in visual.skin.parameters)
                            material.SetFloat(parameter, value);
                    }
                }
                bool expired = visual.duration > 0f && visual.elapsed >= visual.duration;
                bool particlesEnded = visual.duration == 0f
                    && visual.particles.All(value => !value || !value.IsAlive(true));
                if (!visual.root || expired || particlesEnded)
                    finished.Add(pair.Key);
            }
            foreach (var identity in finished)
                Stop(identity);
            for (int index = oneShots.Count - 1; index >= 0; index--)
            {
                var instance = oneShots[index];
                if (!instance || instance.GetComponentsInChildren<ParticleSystem>(true)
                    .All(value => !value.IsAlive(true)))
                {
                    UnityEngine.Object.Destroy(instance);
                    oneShots.RemoveAt(index);
                }
            }
        }

        /// <summary>Release visuals attached to a departing actor.</summary>
        /// <param name="actorId">Departing actor identity.</param>
        public void RemoveActor(int actorId)
        {
            foreach (var pair in visuals.ToArray())
            {
                var command = pair.Value.command;
                if (command.sourceActorId == actorId || command.targetActorId == actorId
                    || command.actorIds != null && command.actorIds.Contains(actorId))
                    Stop(pair.Key);
            }
        }

        /// <summary>Release all owned presentation without modifying shared assets.</summary>
        public void Dispose()
        {
            foreach (var identity in visuals.Keys.ToArray())
                Stop(identity);
            foreach (var instance in oneShots)
                UnityEngine.Object.Destroy(instance);
            oneShots.Clear();
        }

        /// <summary>Disable package gameplay components before activating a cloned prefab.</summary>
        /// <param name="instance">Inactive cloned prefab.</param>
        public static void PrepareInstance(GameObject instance)
        {
            BattleDistortionMaterials.Prepare(instance);

            foreach (var component in instance.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var name = component.GetType().Name;
                MonoBehaviour replacement = null;
                if (name == "XBulletComponent")
                    replacement = component.gameObject.AddComponent<LegacyBulletSettings>();
                else if (name == "XTransformer")
                    replacement = component.gameObject.AddComponent<LegacyEffectTransform>();
                else if (name == "XEffectComponent")
                    replacement = component.gameObject.AddComponent<LegacyEffectSettings>();
                else if (name != "XEffectLineRender" && name != "XEffectUVChainRender")
                    continue;

                component.enabled = false;
                if (replacement)
                {
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(component), replacement);
                    replacement.enabled = true;
                }
            }
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
        }

        /// <summary>Resolve an exported skeleton binding.</summary>
        /// <param name="actorId">Actor identity.</param>
        /// <param name="boneId">Authored bone identity.</param>
        /// <returns>Current attachment transform.</returns>
        private Transform Bone(int actorId, int boneId)
        {
            var shape = findShape(actorId);

            return boneId == 0 ? shape.transform : shape.GetBoneNogPoint(boneId.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Update a visual line from current rendered skeletons.</summary>
        /// <param name="visual">Line visual.</param>
        private void UpdateChain(Visual visual)
        {
            var command = visual.command;
            var points = new List<Vector3>();
            if (command.actorIds != null && command.actorIds.Length > 1)
            {
                if (command.mode == 1 && command.duration.Float > 0f)
                {
                    int segment = Mathf.Min((int)(visual.elapsed / command.duration.Float),
                        command.actorIds.Length - 2);
                    points.Add(Bone(command.actorIds[segment], command.targetBone).position + ToVector(command.offset));
                    points.Add(Bone(command.actorIds[segment + 1], command.targetBone).position
                        + ToVector(command.offset));
                }
                else
                {
                    foreach (int actorId in command.actorIds)
                        points.Add(Bone(actorId, command.targetBone).position + ToVector(command.offset));
                }
            }
            else
            {
                var start = Bone(command.sourceActorId, command.sourceBone).position;
                var end = Bone(command.targetActorId, command.targetBone).position;
                CollectLine(points, start, end, visual.chain.displacement, visual.chain.detail);
                points.Add(end);
            }
            if (visual.hit)
                visual.hit.position = Bone(command.targetActorId, command.targetBone).position
                    + new Vector3(visual.chain.offsetX, visual.chain.offsetY, visual.chain.offsetZ);
            visual.line.positionCount = points.Count;
            visual.line.SetPositions(points.Select(value => value + Vector3.up * visual.chain.yOffset).ToArray());
        }

        /// <summary>Reproduce the original visual midpoint displacement.</summary>
        /// <param name="points">Output vertices.</param>
        /// <param name="start">Segment start.</param>
        /// <param name="end">Segment end.</param>
        /// <param name="displacement">Remaining visual noise.</param>
        /// <param name="detail">Minimum visual subdivision.</param>
        private static void CollectLine(List<Vector3> points, Vector3 start, Vector3 end,
            float displacement, float detail)
        {
            if (displacement < Mathf.Max(detail, 0.001f))
                points.Add(start);
            else
            {
                var midpoint = (start + end) * 0.5f + new Vector3(UnityEngine.Random.value - 0.5f,
                    UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f) * displacement;
                CollectLine(points, start, midpoint, displacement * 0.5f, detail);
                CollectLine(points, midpoint, end, displacement * 0.5f, detail);
            }
        }

        /// <summary>Play an authored launch or impact particle without gameplay callbacks.</summary>
        /// <param name="prefab">Authored particle prefab.</param>
        /// <param name="position">Logical launch or impact position.</param>
        private void PlayOneShot(GameObject prefab, Vector3 position)
        {
            var instance = new GameObject("BattleParticle");
            instance.SetActive(false);
            instance.transform.SetPositionAndRotation(position, prefab.transform.rotation);
            var particleObject = UnityEngine.Object.Instantiate(prefab, instance.transform, false);
            PrepareInstance(particleObject);
            foreach (var particle in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.loop = false;
            }
            oneShots.Add(instance);
            instance.SetActive(true);
        }

        /// <summary>Destroy one completed or cancelled visual.</summary>
        /// <param name="identity">Logical visual identity.</param>
        private void Stop(long identity)
        {
            if (!visuals.TryGetValue(identity, out var visual))

                return;

            foreach (var overlay in visual.overlays)
                UnityEngine.Object.Destroy(overlay);
            foreach (var material in visual.materials)
                UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(visual.root);
            visuals.Remove(identity);
        }

        /// <summary>Convert only at the presentation boundary.</summary>
        /// <param name="value">Logical point.</param>
        /// <returns>Unity presentation point.</returns>
        private static Vector3 ToVector(F64Vector3D value)
        {
            return new Vector3(value.X.Float, value.Y.Float, value.Z.Float);
        }

        /// <summary>Owned visual resources and render-local progress.</summary>
        private sealed class Visual
        {
            /// <summary>Logical presentation command.</summary>
            public BattleVisualCommand command;

            /// <summary>Owned visual root.</summary>
            public GameObject root;

            /// <summary>Visual lifetime in seconds.</summary>
            public float duration;

            /// <summary>Elapsed presentation time.</summary>
            public float elapsed;

            /// <summary>Initial launch-bone offset from the rendered actor root.</summary>
            public Vector3 sourceOffset;

            /// <summary>Serialized projectile presentation settings.</summary>
            public BattleProjectileDefinition projectile;

            /// <summary>Owned particle systems.</summary>
            public ParticleSystem[] particles;

            /// <summary>Authored chain settings.</summary>
            public BattleChainDefinition chain;

            /// <summary>Owned line renderer.</summary>
            public LineRenderer line;

            /// <summary>Chain endpoint particle transform.</summary>
            public Transform hit;

            /// <summary>Authored skin settings.</summary>
            public BattleSkinDefinition skin;

            /// <summary>Skin parameter curve.</summary>
            public AnimationCurve curve;

            /// <summary>Owned renderer overlays.</summary>
            public List<GameObject> overlays = new List<GameObject>();

            /// <summary>Owned material instances.</summary>
            public List<Material> materials = new List<Material>();

        }
    }
}
