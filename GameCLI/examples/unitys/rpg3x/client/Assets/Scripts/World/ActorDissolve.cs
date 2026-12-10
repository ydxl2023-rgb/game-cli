using System;
using System.Collections.Generic;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Owns original cubic death clipping without changing shared materials.</summary>
    public sealed class ActorDissolve : IDisposable
    {
        /// <summary>Original non-hero death effect duration in seconds.</summary>
        public const float duration = 6f;

        /// <summary>Model hidden when its visual dissolution finishes.</summary>
        private readonly GameObject model;

        /// <summary>Original renderer slots restored before releasing private materials.</summary>
        private readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();

        /// <summary>Owned material instances animated by this effect.</summary>
        private readonly List<Material> materials = new List<Material>();

        /// <summary>Elapsed presentation time.</summary>
        private float elapsed;

        /// <summary>Remaining circular shadow opacity on the same clock as dissolution.</summary>
        public float opacity
        {
            get
            {
                return 1f - elapsed / duration;
            }
        }

        /// <summary>Replace opaque body and equipment slots with private death materials.</summary>
        /// <param name="instance">Owned character model.</param>
        /// <param name="template">Shared original material.</param>
        public ActorDissolve(GameObject instance, Material template)
        {
            model = instance;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer)
                    continue;

                var slots = renderer.sharedMaterials;
                originals.Add(renderer, slots);
                var replacements = (Material[])slots.Clone();
                for (int index = 0; index < slots.Length; index++)
                {
                    var source = slots[index];
                    if (!source || source.renderQueue > 2000)
                        continue;

                    var material = new Material(template);
                    if (source.HasProperty("_BaseMap"))
                        material.SetTexture("_MainTex", source.GetTexture("_BaseMap"));
                    else if (source.HasProperty("_MainTex"))
                        material.SetTexture("_MainTex", source.GetTexture("_MainTex"));

                    material.SetFloat("_Clip", 0f);
                    materials.Add(material);
                    replacements[index] = material;
                }

                renderer.sharedMaterials = replacements;
            }
        }

        /// <summary>Advance the original zero-to-two InCubic clipping curve.</summary>
        /// <param name="deltaTime">Presentation seconds since the previous frame.</param>
        public void Update(float deltaTime)
        {
            elapsed = Mathf.Min(duration, elapsed + deltaTime);
            float progress = elapsed / duration;
            foreach (var material in materials)
                material.SetFloat("_Clip", 2f * progress * progress * progress);

            if (elapsed >= duration)
                model.SetActive(false);
        }

        /// <summary>Restore borrowed renderer slots and release all owned material copies.</summary>
        public void Dispose()
        {
            foreach (var pair in originals)
            {
                if (pair.Key)
                    pair.Key.sharedMaterials = pair.Value;
            }

            originals.Clear();
            foreach (var material in materials)
                UnityEngine.Object.Destroy(material);

            materials.Clear();
        }
    }
}
