using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Present an existing scene building without changing its authored geometry.</summary>
    public sealed class BuildingShape : ActorShape
    {
        /// <summary>Original renderers receiving private visual overrides.</summary>
        private readonly Renderer[] renderers;

        /// <summary>Operational effects hidden when the building has no health.</summary>
        private readonly Transform effects;

        /// <summary>Optional paired models share the same permanent navigation footprint.</summary>
        private readonly Transform intact;
        private readonly Transform ruined;

        /// <summary>Original material colors by renderer and material slot.</summary>
        private readonly Color[][] colors;

        /// <summary>Center attachment for received effects and projectiles.</summary>
        private readonly Transform center;

        /// <summary>Effect height relative to the logical ground center.</summary>
        private readonly float effectHeight;

        /// <summary>Reusable per-instance material overrides.</summary>
        private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();

        /// <summary>Bind the loaded scene model in place.</summary>
        /// <param name="instance">Original scene building.</param>
        /// <param name="bounds">Original world renderer bounds before adding presentation objects.</param>
        public BuildingShape(GameObject instance, Bounds bounds) : base(instance)
        {
            intact = instance.transform.Find("Intact");
            ruined = instance.transform.Find("Ruined");
            renderers = intact && ruined ? new[] { intact.GetComponent<MeshRenderer>() }
                : instance.GetComponentsInChildren<MeshRenderer>(true);
            effects = new GameObject("BuildingEffects").transform;
            effects.SetParent(instance.GetComponentInChildren<MeshFilter>().transform, false);
            foreach (var fire in instance.GetComponentsInChildren<CampfireView>(true))
                fire.transform.SetParent(effects, true);

            var wisps = instance.transform.Find("RisingWisps");
            if (wisps)
                wisps.SetParent(effects, true);

            colors = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var materials = renderers[i].sharedMaterials;
                colors[i] = new Color[materials.Length];
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    var material = materials[slot];
                    colors[i][slot] = material.HasProperty("_BaseColor")
                        ? material.GetColor("_BaseColor") : material.color;
                }
            }

            center = new GameObject("BuildingCenter").transform;
            center.SetParent(instance.transform, false);
            center.position = bounds.center;
            effectHeight = bounds.center.y - bounds.min.y;
        }

        /// <summary>Use the fixed building center for received effects.</summary>
        /// <param name="point">Authored actor attachment identity.</param>
        /// <returns>Building effect anchor.</returns>
        public override Transform GetBoneNogPoint(string point)
        {
            return center;
        }

        /// <summary>Place projectile impacts above their logical footprint point without pivot drift.</summary>
        /// <param name="bone">Authored attachment identity.</param>
        /// <returns>Vertical effect offset from the building ground plane.</returns>
        public override Vector3 GetEffectOffset(string bone)
        {
            return Vector3.up * effectHeight;
        }

        /// <summary>Retain original scene placement rather than moving to the logical center.</summary>
        /// <param name="position">Logical navigation position.</param>
        public override void SetPosition(Vector3 position)
        {
        }

        /// <summary>Darken the existing building as health falls.</summary>
        /// <param name="current">Current health.</param>
        /// <param name="maximum">Maximum health.</param>
        public override void SetHealth(float current, float maximum)
        {
            if (intact && ruined)
            {
                intact.gameObject.SetActive(current > 0f);
                ruined.gameObject.SetActive(current <= 0f);
            }

            effects.gameObject.SetActive(current > 0f);
            float brightness = current <= 0f ? 0.25f : Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(current / maximum));
            for (int i = 0; i < renderers.Length; i++)
            {
                for (int slot = 0; slot < colors[i].Length; slot++)
                {
                    var color = colors[i][slot];
                    color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a);
                    properties.Clear();
                    renderers[i].GetPropertyBlock(properties, slot);
                    properties.SetColor("_BaseColor", color);
                    properties.SetColor("_Color", color);
                    renderers[i].SetPropertyBlock(properties, slot);
                }
            }
        }

        /// <summary>Keep the destroyed shell and its existing navigation footprint.</summary>
        public override void PlayDeath()
        {
            SetHealth(0f, 1f);
        }
    }
}
