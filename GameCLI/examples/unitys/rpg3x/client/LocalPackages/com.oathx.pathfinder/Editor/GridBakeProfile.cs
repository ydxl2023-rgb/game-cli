using UnityEngine;

namespace Oathx.Pathfinder.Editor
{
    /// <summary>Reusable editor scan settings without scene object references.</summary>
    public sealed class GridBakeProfile : ScriptableObject
    {
        /// <summary>Serialized bounds scan parameter.</summary>
        [SerializeField]
        private Bounds bounds = new Bounds(Vector3.zero, new Vector3(32f, 20f, 32f));

        /// <summary>Serialized cellSize scan parameter.</summary>
        [SerializeField]
        private float cellSize = 1f;

        /// <summary>Serialized maxSlope scan parameter.</summary>
        [SerializeField]
        private float maxSlope = 45f;

        /// <summary>Serialized maxStep scan parameter.</summary>
        [SerializeField]
        private float maxStep = 0.5f;

        /// <summary>Serialized agentRadius scan parameter.</summary>
        [SerializeField]
        private float agentRadius = 0.3f;

        /// <summary>Serialized agentHeight scan parameter.</summary>
        [SerializeField]
        private float agentHeight = 1.8f;

        /// <summary>Serialized groundMask scan parameter.</summary>
        [SerializeField]
        private int groundMask = 1;

        /// <summary>Serialized obstacleMask scan parameter.</summary>
        [SerializeField]
        private int obstacleMask = 0;

        /// <summary>Serialized diagonal scan parameter.</summary>
        [SerializeField]
        private bool diagonal = true;

        /// <summary>Serialized erosionIterations scan parameter.</summary>
        [SerializeField]
        private int erosionIterations = 0;

        /// <summary>Copy validated scan parameters.</summary>
        /// <param name="settings">Source scan parameters.</param>
        public void Capture(GridBakeSettings settings)
        {
            settings.Validate();
            bounds = settings.bounds;
            cellSize = settings.cellSize;
            maxSlope = settings.maxSlope;
            maxStep = settings.maxStep;
            agentRadius = settings.agentRadius;
            agentHeight = settings.agentHeight;
            groundMask = settings.groundMask;
            obstacleMask = settings.obstacleMask;
            diagonal = settings.diagonal;
            erosionIterations = settings.erosionIterations;
        }

        /// <summary>Reconstruct independent scan parameters.</summary>
        /// <returns>Editable settings copy.</returns>
        public GridBakeSettings CreateSettings()
        {
            return new GridBakeSettings
            {
                bounds = bounds,
                cellSize = cellSize,
                maxSlope = maxSlope,
                maxStep = maxStep,
                agentRadius = agentRadius,
                agentHeight = agentHeight,
                groundMask = groundMask,
                obstacleMask = obstacleMask,
                diagonal = diagonal,
                erosionIterations = erosionIterations
            };
        }
    }
}
