using UnityEngine;
using UnityEngine.Serialization;

namespace Oathx.Battle.Render
{
    /// <summary>Preserves authored effect settings without the legacy Lua lifecycle.</summary>
    public sealed class LegacyEffectSettings : MonoBehaviour
    {
        /// <summary>Original parenting override.</summary>
        [FormerlySerializedAs("forceUnfollow")]
        [SerializeField]
        private bool detach;

        /// <summary>Original automatic completion policy.</summary>
        [FormerlySerializedAs("autoDestroy")]
        [SerializeField]
        private bool automatic = true;

        /// <summary>Original default lifetime; animation events may override it.</summary>
        [FormerlySerializedAs("playTime")]
        [SerializeField]
        private float lifetime = 5f;

        /// <summary>Original chained-effect trigger time.</summary>
        [FormerlySerializedAs("triggerNextTime")]
        [SerializeField]
        private float triggerTime = 3f;

        /// <summary>Whether the authored effect detaches from its bone.</summary>
        public bool forceUnfollow
        { get { return detach; } }

        /// <summary>Whether automatic completion releases the effect.</summary>
        public bool autoDestroy
        { get { return automatic; } }

        /// <summary>Authored default lifetime.</summary>
        public float playTime
        { get { return lifetime; } }

        /// <summary>Authored chain trigger time.</summary>
        public float triggerNextTime
        { get { return triggerTime; } }
    }
}
