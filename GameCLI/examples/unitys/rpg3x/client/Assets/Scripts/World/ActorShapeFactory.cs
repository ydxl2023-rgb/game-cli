using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
            return XCoroutine.Run(Load(avatar, parent, complete, failed));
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
            if (!string.IsNullOrEmpty(avatar.shadow))
                paths.Add(avatar.shadow);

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
                shape.SetAnimatorController((RuntimeAnimatorController)assets[avatar.overrideController]);

                foreach (var attachment in avatar.attachments)
                {
                    var bone = shape.GetBoneNogPoint(attachment.Key.ToString(CultureInfo.InvariantCulture));
                    foreach (var path in attachment.Value)
                    {
                        var element = (XAvatarAttachElement)assets[path];
                        Object.Instantiate(element.Prefab, bone, false);
                    }
                }

                if (!string.IsNullOrEmpty(avatar.shadow))
                    Object.Instantiate(assets[avatar.shadow], shape.transform, false);

                instance.SetActive(true);
                shape.EnableAnimator(true);
                shape.SetAnimationBool(ActorAnimationNames.fight, avatar.armed);
                shape.Play(ActorAnimationNames.idle);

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
