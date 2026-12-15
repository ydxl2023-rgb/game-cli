using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Avatar;
using Oathx.Core;
using Oathx.Bundle.Assets;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Oathx.Battle.Render
{
    /// <summary>
    /// Loads configured appearance resources before handing an assembled shape to its owner.
    /// </summary>
    public static class ActorShapeFactory
    {
        /// <summary>
        /// Load a skeleton, equipment, attachments and animation as one presentation operation.
        /// </summary>
        /// <param name="avatar">Detached entity appearance.</param>
        /// <param name="parent">Owner root; destroying it cancels installation.</param>
        /// <param name="complete">Accept ownership of the assembled shape.</param>
        /// <param name="failed">Report a resource or assembly error.</param>
        /// <returns>The loading coroutine.</returns>
        public static Coroutine LoadAsync(UnitAvatar avatar, Transform parent,
            Func<ActorShape, bool> complete, Action<Exception> failed)
        {
            return XCoroutine.Run(ReportLoadErrors(Load(avatar, parent, complete, failed), failed));
        }

        /// <summary>Report asynchronous loader errors so the caller can release its pending request.</summary>
        /// <param name="loading">Resource acquisition and avatar assembly sequence.</param>
        /// <param name="failed">Owner failure callback.</param>
        /// <returns>The sequence with failures forwarded to its owner.</returns>
        private static IEnumerator ReportLoadErrors(IEnumerator loading, Action<Exception> failed)
        {
            while (true)
            {
                object pending;
                try
                {
                    if (!loading.MoveNext())
                        yield break;

                    pending = loading.Current;
                }
                catch (Exception error)
                {
                    failed(error);
                    yield break;
                }

                yield return pending;
            }
        }

        /// <summary>
        /// Acquire dependencies and assemble an owned instance of the cached avatar.
        /// </summary>
        /// <param name="avatar">Resolved appearance.</param>
        /// <param name="parent">Owner root.</param>
        /// <param name="complete">Ownership transfer callback.</param>
        /// <param name="failed">Failure callback.</param>
        /// <returns>The resource loading sequence.</returns>
        private static IEnumerator Load(UnitAvatar avatar, Transform parent,
            Func<ActorShape, bool> complete, Action<Exception> failed)
        {
            var paths = new List<string> { avatar.skeleton, avatar.overrideController };
            paths.AddRange(avatar.elements);
            paths.AddRange(avatar.attachments.Values.SelectMany(value => value));
            var shadowPath = string.IsNullOrEmpty(avatar.shadow)
                ? "Assets/Data/Prefabs/Common/common_unit_foot_shadow.prefab" : avatar.shadow;
            paths.Add(shadowPath);
            if (!string.IsNullOrEmpty(avatar.dissolve))
                paths.Add(avatar.dissolve);

            TextAsset catalogAsset = null;
            var catalogPath = Config.Excel.propConstById(Config.Excel.CONST_SKILL_TIMELINE_CATALOG).Value;
            yield return XRes.LoadAsync<TextAsset>(catalogPath, value => catalogAsset = (TextAsset)value);
            if (!parent)
                yield break;

            var catalog = JsonConvert.DeserializeObject<SkillPresentationCatalog>(catalogAsset.text);
            var presentations = catalog.skills.Where(
                value => value.controllerPath == avatar.overrideController).ToArray();
            foreach (var presentation in presentations)
            {
                paths.AddRange(presentation.effects.Select(value => value.path));
                paths.AddRange(presentation.hitEffects.Select(value => value.path));
                paths.AddRange(presentation.sounds.Select(value => value.path));
            }

            var battle = catalog.battlePresentation;
            paths.AddRange(battle.effects.Values.SelectMany(values => values).Select(value => value.path));
            paths.AddRange(battle.sounds.Values.Select(value => value.path));
            paths.AddRange(battle.skins.Values.Select(value => value.materialPath));
            paths.AddRange(battle.chains.Values.Select(value => value.path));
            paths.AddRange(battle.chains.Values.Where(value => !string.IsNullOrEmpty(value.hitEffectPath))
                .Select(value => value.hitEffectPath));
            paths.AddRange(battle.bullets.Values);
            paths.AddRange(battle.projectiles.Values.SelectMany(value => new[]
                { value.fireEffectPath, value.hitEffectPath }).Where(value => !string.IsNullOrEmpty(value)));

            yield return Assemble(avatar, parent, complete, failed, paths, battle, presentations, shadowPath);
        }

        /// <summary>Assemble an equipment preview without loading combat effects and audio.</summary>
        public static Coroutine LoadPreview(UnitAvatar avatar, Transform parent,
            Func<ActorShape, bool> complete, Action<Exception> failed)
        {
            var paths = new List<string> { avatar.overrideController };
            paths.AddRange(avatar.attachments.Values.SelectMany(value => value));
            var loading = Assemble(avatar, parent, complete, failed, paths, null, null, null);

            return XCoroutine.Run(ReportLoadErrors(loading, failed));
        }

        /// <summary>Build a common skinned avatar and its attachment points.</summary>
        private static IEnumerator Assemble(UnitAvatar avatar, Transform parent, Func<ActorShape, bool> complete,
            Action<Exception> failed, List<string> paths, BattlePresentationCatalog battle,
            SkillPresentationDefinition[] presentations, string shadowPath)
        {
            var names = paths.Distinct().ToArray();
            Object[] resources = null;
            yield return XRes.LoadMutliAsync(names, values => resources = values);

            if (!parent)
                yield break;

            var assets = new Dictionary<string, Object>();
            for (int i = 0; i < names.Length; i++)
            {
                if (!resources[i])
                {
                    failed(new InvalidOperationException("Missing actor resource: " + names[i]));
                    yield break;
                }

                assets.Add(names[i], resources[i]);
            }

            GameObject instance = null;
            yield return XAvatarSystem.LoadAsync(avatar.skeleton, avatar.elements.ToArray(), value =>
            {
                if (parent)
                {
                    instance = Object.Instantiate((GameObject)value, parent, false);
                    instance.SetActive(false);
                }
            });

            while (!instance && parent)
                yield return null;

            if (!parent)
                yield break;

            ActorShape shape = null;
            try
            {
                shape = new ActorShape(instance);
                shape.transform.localPosition = Vector3.zero;
                shape.transform.localRotation = Quaternion.identity;
                shape.transform.localScale = Vector3.one * (float)avatar.scale;
                if (battle != null)
                    shape.SetBattlePresentation(battle, assets);

                shape.SetAnimatorController((RuntimeAnimatorController)assets[avatar.overrideController]);
                if (presentations != null)
                    shape.SetSkillPresentations(presentations, assets);

                if (battle != null && !string.IsNullOrEmpty(avatar.dissolve))
                    shape.SetDissolve((Material)assets[avatar.dissolve]);

                foreach (var attachment in avatar.attachments)
                {
                    var bone = shape.GetBoneNogPoint(attachment.Key.ToString(CultureInfo.InvariantCulture));
                    foreach (var path in attachment.Value)
                    {
                        var element = (XAvatarAttachElement)assets[path];
                        Object.Instantiate(element.Prefab, bone, false);
                    }
                }

                if (shadowPath != null)
                {
                    var shadow = (GameObject)Object.Instantiate(assets[shadowPath], shape.transform, false);
                    shape.SetFootShadow(shadow.transform);
                }

                instance.SetActive(true);
                shape.EnableAnimator(true);
                shape.SetAnimationBool(ActorAnimationNames.fight, avatar.armed);
                shape.Play(avatar.armed ? ActorAnimationNames.fightState : ActorAnimationNames.idle);

                if (!complete(shape))
                    shape.Dispose();
            }
            catch (Exception error)
            {
                shape?.Dispose();
                failed(error);
            }
        }
    }

    /// <summary>
    /// Loads avatar resources through the application resource service.
    /// </summary>
    public sealed class ActorAvatarLoader : IAvatarLoader
    {
        /// <summary>
        /// Load avatar elements together.
        /// </summary>
        /// <param name="paths">Configured resource paths.</param>
        /// <param name="callback">Loaded resources in request order.</param>
        /// <returns>The loading coroutine.</returns>
        public Coroutine LoadMultiAsync(string[] paths, Action<Object[]> callback)
        {
            return XRes.LoadMutliAsync(paths, callback);
        }

        /// <summary>
        /// Load a typed avatar resource.
        /// </summary>
        /// <typeparam name="T">Resource type.</typeparam>
        /// <param name="path">Configured resource path.</param>
        /// <param name="callback">Loaded resource.</param>
        /// <returns>The loading coroutine.</returns>
        public Coroutine LoadAsync<T>(string path, Action<Object> callback) where T : Object
        {
            return XRes.LoadAsync<T>(path, callback);
        }

    }
}
