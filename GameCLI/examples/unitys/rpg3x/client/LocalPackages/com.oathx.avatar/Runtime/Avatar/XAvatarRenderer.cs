using System.Collections.Generic;
using UnityEngine;

namespace Oathx.Avatar
{
    /// <summary>
    /// Provides optional avatar visibility optimization hooks.
    /// </summary>
    public class XAvatarRenderer : MonoBehaviour
    {
        /// <summary>
        /// Live templates and instances sharing each generated mesh.
        /// </summary>
        private static readonly Dictionary<Mesh, int> meshOwners = new Dictionary<Mesh, int>();

        /// <summary>
        /// Runtime mesh copied with the cached template when an avatar is instantiated.
        /// </summary>
        [SerializeField]
        private Mesh generatedMesh;

        /// <summary>
        /// Whether invisible avatars should be deactivated by renderer visibility callbacks.
        /// </summary>
        [SerializeField]
        private bool enableVisibilityOptimization = false;

        /// <summary>
        /// Register the mesh generated for a new cache template.
        /// </summary>
        /// <param name="mesh">Newly combined, runtime-owned mesh.</param>
        public void SetGeneratedMesh(Mesh mesh)
        {
            generatedMesh = mesh;
            RetainMesh();
        }

        /// <summary>
        /// Retain a generated mesh when cloning a cached avatar.
        /// </summary>
        private void Awake()
        {
            if (generatedMesh)
                RetainMesh();
        }

        /// <summary>
        /// Release the native mesh after both its cache entry and final view are gone.
        /// </summary>
        private void OnDestroy()
        {
            if (!generatedMesh)
                return;

            int remaining = meshOwners[generatedMesh] - 1;
            if (remaining == 0)
            {
                meshOwners.Remove(generatedMesh);
                Destroy(generatedMesh);
            }
            else
            {
                meshOwners[generatedMesh] = remaining;
            }
        }

        /// <summary>
        /// Share ownership without changing the generated geometry.
        /// </summary>
        private void RetainMesh()
        {
            meshOwners.TryGetValue(generatedMesh, out var count);
            meshOwners[generatedMesh] = count + 1;
        }

        /// <summary>
        /// Handles the renderer becoming invisible to all cameras.
        /// </summary>
        private void OnBecameInvisible()
        {
            if (!enableVisibilityOptimization)
                return;

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Handles the renderer becoming visible to a camera.
        /// </summary>
        private void OnBecameVisible()
        {
            if (!enableVisibilityOptimization)
                return;

            gameObject.SetActive(true);
        }
    }
}
