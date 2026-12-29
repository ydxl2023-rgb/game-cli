using System;
using System.Collections.Generic;

namespace Oathx.Battle.Render
{
    /// <summary>Exported BattlePresentationCatalog resource mapping.</summary>
    public sealed class BattlePresentationCatalog
    {
        /// <summary>Persistent effects keyed by talent and released with the buff instance.</summary>
        public Dictionary<int, string> talentAuras
        { get; set; } = new Dictionary<int, string>();

        /// <summary>Short combat cues keyed by the learned talent.</summary>
        public Dictionary<int, TalentVisualDefinition> talents
        { get; set; } = new Dictionary<int, TalentVisualDefinition>();

        /// <summary>Authored effects value.</summary>
        public Dictionary<string, List<SkillEffectDefinition>> effects
        { get; set; } = new Dictionary<string, List<SkillEffectDefinition>>();

        /// <summary>Authored sounds value.</summary>
        public Dictionary<string, SkillSoundDefinition> sounds
        { get; set; } = new Dictionary<string, SkillSoundDefinition>();

        /// <summary>Authored skins value.</summary>
        public Dictionary<string, BattleSkinDefinition> skins
        { get; set; } = new Dictionary<string, BattleSkinDefinition>();

        /// <summary>Authored chains value.</summary>
        public Dictionary<string, BattleChainDefinition> chains
        { get; set; } = new Dictionary<string, BattleChainDefinition>();

        /// <summary>Authored bullets value.</summary>
        public Dictionary<string, string> bullets
        { get; set; } = new Dictionary<string, string>();

        /// <summary>Original projectile settings independent of imported compatibility components.</summary>
        public Dictionary<string, BattleProjectileDefinition> projectiles
        { get; set; } = new Dictionary<string, BattleProjectileDefinition>();

        /// <summary>Original projectile speeds supplied to logical world configuration.</summary>
        public Dictionary<string, double> projectileSpeeds
        { get; set; } = new Dictionary<string, double>();

        /// <summary>Original projectile lifetime limits supplied to logical world configuration.</summary>
        public Dictionary<string, double> projectileLifetimes
        { get; set; } = new Dictionary<string, double>();

    }

    /// <summary>Exported BattleSkinDefinition resource mapping.</summary>
    public sealed class BattleSkinDefinition
    {
        /// <summary>Authored materialPath value.</summary>
        public string materialPath
        { get; set; }

        /// <summary>Authored parameters value.</summary>
        public string[] parameters
        { get; set; } = Array.Empty<string>();

        /// <summary>Authored curveKeys value.</summary>
        public float[][] curveKeys
        { get; set; } = Array.Empty<float[]>();

        /// <summary>Authored multiply value.</summary>
        public bool multiply
        { get; set; }

    }

    /// <summary>Exported BattleChainDefinition resource mapping.</summary>
    public sealed class BattleChainDefinition
    {
        /// <summary>Authored path value.</summary>
        public string path
        { get; set; }

        /// <summary>Authored detail value.</summary>
        public float detail
        { get; set; } = 1f;

        /// <summary>Authored displacement value.</summary>
        public float displacement
        { get; set; } = 15f;

        /// <summary>Authored yOffset value.</summary>
        public float yOffset
        { get; set; }

        /// <summary>Authored offsetX value.</summary>
        public float offsetX
        { get; set; }

        /// <summary>Authored offsetY value.</summary>
        public float offsetY
        { get; set; }

        /// <summary>Authored offsetZ value.</summary>
        public float offsetZ
        { get; set; }

        /// <summary>Authored hitEffectPath value.</summary>
        public string hitEffectPath
        { get; set; }

    }

}
