using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Plays construction before replacing a building's visual mesh in place.</summary>
    public sealed class FacilityRepairView
    {
        /// <summary>Existing scene mesh retaining its pivot and navigation components.</summary>
        private readonly MeshFilter filter;

        /// <summary>Existing renderer retaining its battle health property block.</summary>
        private readonly MeshRenderer renderer;

        /// <summary>Complete model authored at the same local pivot.</summary>
        private readonly MeshFilter model;

        /// <summary>Complete model's shared palette materials.</summary>
        private readonly Material[] materials;

        /// <summary>Per-renderer window emission shares the damage tint block.</summary>
        private readonly MaterialPropertyBlock windows = new MaterialPropertyBlock();

        /// <summary>Normalized construction appearance loaded with the world.</summary>
        private readonly GameObject effectTemplate;

        /// <summary>World-owned effect parent.</summary>
        private readonly Transform parent;

        /// <summary>Original building envelope used to place the effect.</summary>
        private readonly Bounds bounds;

        /// <summary>Configured presentation duration in seconds.</summary>
        public float duration { get; }

        /// <summary>Separate damaged decorations removed with the completed appearance.</summary>
        private readonly GameObject[] damagedObjects;

        /// <summary>Live construction instance, or null outside construction.</summary>
        private GameObject effect;

        /// <summary>Persistent effects authored under the completed model.</summary>
        private GameObject ambient;

        /// <summary>Recipe-driven plume on the completed building.</summary>
        private ParticleSystem cookingSmoke;

        /// <summary>Presentation time remaining; paused with the world.</summary>
        public float remaining { get; private set; }

        /// <summary>Whether construction is currently visible.</summary>
        public bool isRepairing
        {
            get
            {
                return effect;
            }
        }

        /// <summary>Whether the complete mesh is installed.</summary>
        public bool isComplete
        {
            get
            {
                return filter.sharedMesh == model.sharedMesh;
            }
        }

        /// <summary>Bind a single-mesh building without changing authored scene transforms.</summary>
        /// <param name="target">Existing building root.</param>
        /// <param name="complete">Complete model with a matching local pivot.</param>
        /// <param name="construction">Normalized original construction effect.</param>
        /// <param name="owner">World-owned parent.</param>
        /// <param name="envelope">Original world bounds.</param>
        /// <param name="seconds">Configured construction duration.</param>
        /// <param name="remnants">Authored damaged parts hidden after construction.</param>
        public FacilityRepairView(Transform target, GameObject complete, GameObject construction,
            Transform owner, Bounds envelope, float seconds, GameObject[] remnants)
        {
            filter = target.GetComponentInChildren<MeshFilter>();
            renderer = filter.GetComponent<MeshRenderer>();
            model = complete.GetComponentInChildren<MeshFilter>();
            materials = model.GetComponent<MeshRenderer>().sharedMaterials;
            effectTemplate = construction;
            parent = owner;
            bounds = envelope;
            duration = seconds;
            damagedObjects = remnants;
        }

        /// <summary>Begin visual construction after the server has committed the repair.</summary>
        public void Begin()
        {
            effect = CreateConstruction(bounds, filter.name);
            remaining = duration;
        }

        /// <summary>Play the same construction effect without replacing an unlocked building's mesh.</summary>
        /// <param name="area">World-space envelope of the work site.</param>
        /// <param name="site">Scene or simulation identity.</param>
        /// <returns>Effect owned by the current construction.</returns>
        public GameObject CreateConstruction(Bounds area, string site)
        {
            var instance = Object.Instantiate(effectTemplate, parent, false);
            instance.name = "FacilityConstruction_" + site;
            instance.transform.position = new Vector3(area.center.x, area.min.y, area.center.z);
            instance.transform.localScale = Vector3.one * Mathf.Max(area.size.x, area.size.z);

            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
                particles.Play(false);

            return instance;
        }

        /// <summary>Advance construction without changing persistent task data.</summary>
        /// <param name="deltaTime">Running world presentation time.</param>
        public void Update(float deltaTime)
        {
            if (effect)
            {
                remaining -= deltaTime;
                if (remaining <= 0f)
                    Complete();
            }
        }

        /// <summary>Install the saved complete state immediately or after construction.</summary>
        public void Complete()
        {
            filter.sharedMesh = model.sharedMesh;
            renderer.sharedMaterials = materials;
            foreach (var part in damagedObjects)
                part.SetActive(false);

            Dispose();
            var template = model.transform.Find("AmbientEffects");
            if (template)
            {
                var effects = filter.transform.Find("BuildingEffects");
                ambient = Object.Instantiate(template.gameObject, effects ? effects : filter.transform, false);
                var outlet = ambient.transform.Find("InnChimney/CookingSmoke");
                if (outlet)
                    cookingSmoke = outlet.GetComponent<ParticleSystem>();
            }
        }

        /// <summary>Stop new puffs at completion while existing ones drift away.</summary>
        public void SetCooking(bool active)
        {
            if (cookingSmoke)
            {
                var emission = cookingSmoke.emission;
                if (emission.enabled != active)
                    emission.enabled = active;
            }
        }

        /// <summary>Light only the masked panes of a completed, standing building.</summary>
        /// <param name="lit">Whether the building has power at night.</param>
        /// <param name="intensity">Multiplier for the authored pane emission.</param>
        public void SetWindowLight(bool lit, float intensity = 1f)
        {
            var material = materials[0];
            if (!isComplete || !material.IsKeywordEnabled("_EMISSION"))
                return;

            renderer.GetPropertyBlock(windows, 0);
            windows.SetColor("_EmissionColor", lit ? material.GetColor("_EmissionColor") * intensity : Color.black);
            renderer.SetPropertyBlock(windows, 0);
        }

        /// <summary>Keep particle and tool animation clocks aligned with world pause.</summary>
        /// <param name="paused">Whether presentation should freeze.</param>
        public void SetPaused(bool paused)
        {
            if (ambient)
            {
                foreach (var particles in ambient.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (paused)
                        particles.Pause(false);
                    else
                        particles.Play(false);
                }
            }

            if (effect)
                PauseConstruction(effect, paused);
        }

        /// <summary>Synchronize construction tools and particles with world pause.</summary>
        /// <param name="instance">Live construction effect.</param>
        /// <param name="paused">Whether the world is paused.</param>
        public static void PauseConstruction(GameObject instance, bool paused)
        {
            foreach (var animator in instance.GetComponentsInChildren<Animator>(true))
                animator.speed = paused ? 0f : 1f;

            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (paused)
                    particles.Pause(false);
                else
                    particles.Play(false);
            }
        }

        /// <summary>Release an interrupted or finished construction appearance.</summary>
        public void Dispose()
        {
            if (ambient)
                Object.Destroy(ambient);

            ambient = null;
            cookingSmoke = null;
            if (effect)
                Object.Destroy(effect);

            effect = null;
            remaining = 0f;
        }
    }
}
