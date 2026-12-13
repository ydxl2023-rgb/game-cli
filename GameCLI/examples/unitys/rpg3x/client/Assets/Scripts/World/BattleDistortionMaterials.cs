using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Oathx.Battle.Render
{
    /// <summary>Owns pipeline-compatible materials on one transient effect instance.</summary>
    public sealed class BattleDistortionMaterials : MonoBehaviour
    {
        /// <summary>Private clones released with the effect.</summary>
        private readonly List<Material> materials = new List<Material>();

        /// <summary>Replace legacy grab passes only on instantiated renderers.</summary>
        /// <param name="instance">Transient effect hierarchy.</param>
        public static void Prepare(GameObject instance)
        {
            if (!GraphicsSettings.currentRenderPipeline)
                return;

            BattleDistortionMaterials owner = null;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                bool changed = false;
                for (int index = 0; index < slots.Length; index++)
                {
                    var original = slots[index];
                    if (!original || original.shader.name != "HC/Particles/Distortion")
                        continue;

                    if (!owner)
                        owner = instance.AddComponent<BattleDistortionMaterials>();

                    var material = new Material(original);
                    material.shader = Resources.Load<Shader>("Shaders/Effects/DistortionURP");
                    owner.materials.Add(material);
                    slots[index] = material;
                    changed = true;
                }
                if (changed)
                    renderer.sharedMaterials = slots;
            }
        }

        /// <summary>Release transient material clones with the particle hierarchy.</summary>
        private void OnDestroy()
        {
            foreach (var material in materials)
                Destroy(material);
        }
    }
}
