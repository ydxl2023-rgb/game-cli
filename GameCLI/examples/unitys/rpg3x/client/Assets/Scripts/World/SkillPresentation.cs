using System;
using System.Collections.Generic;
using Oathx.Battle;
using UnityEngine;

namespace Oathx.Battle.Render
{
    /// <summary>Exported SkillPresentationCatalog data without runtime ownership.</summary>
    [Serializable]
    public sealed class SkillPresentationCatalog
    {
        /// <summary>Resource bindings used by static battle effects.</summary>
        public BattlePresentationCatalog battlePresentation
        { get; set; } = new BattlePresentationCatalog();

        /// <summary>Authored skill timelines.</summary>
        public List<SkillPresentationDefinition> skills
        { get; set; } = new List<SkillPresentationDefinition>();

    }

    /// <summary>Exported SkillPresentationDefinition data without runtime ownership.</summary>
    [Serializable]
    public sealed class SkillPresentationDefinition
    {
        /// <summary>Authored controllerPath value.</summary>
        public string controllerPath
        { get; set; }

        /// <summary>Authored animation value.</summary>
        public string animation
        { get; set; }

        /// <summary>Authored duration value.</summary>
        public double duration
        { get; set; }

        /// <summary>Authored events value.</summary>
        public List<SkillPresentationEvent> events
        { get; set; } = new List<SkillPresentationEvent>();

        /// <summary>Authored effects value.</summary>
        public List<SkillEffectDefinition> effects
        { get; set; } = new List<SkillEffectDefinition>();

        /// <summary>Original reaction effects grouped by the logical hit frame identifier.</summary>
        public List<SkillEffectDefinition> hitEffects
        { get; set; } = new List<SkillEffectDefinition>();

        /// <summary>Authored sounds value.</summary>
        public List<SkillSoundDefinition> sounds
        { get; set; } = new List<SkillSoundDefinition>();

    }

    /// <summary>Exported SkillPresentationEvent data without runtime ownership.</summary>
    [Serializable]
    public sealed class SkillPresentationEvent
    {
        /// <summary>Authored time value.</summary>
        public double time
        { get; set; }

        /// <summary>Authored kind value.</summary>
        public SkillEventKind kind
        { get; set; }

        /// <summary>Authored dataId value.</summary>
        public int dataId
        { get; set; }

        /// <summary>Original attack frame dispatch type.</summary>
        public SkillAttackCheckType checkType
        { get; set; }

    }

    /// <summary>Exported SkillEffectDefinition data without runtime ownership.</summary>
    [Serializable]
    public sealed class SkillEffectDefinition
    {
        /// <summary>Authored id value.</summary>
        public int id
        { get; set; }

        /// <summary>Authored path value.</summary>
        public string path
        { get; set; }

        /// <summary>Authored bone value.</summary>
        public string bone
        { get; set; }

        /// <summary>Authored follow value.</summary>
        public int follow
        { get; set; }

        /// <summary>World-space clearance for upright effects above a target's head.</summary>
        public float overheadOffset
        { get; set; }

        /// <summary>Authored duration value.</summary>
        public float duration
        { get; set; }

    }

    /// <summary>Exported SkillSoundDefinition data without runtime ownership.</summary>
    [Serializable]
    public sealed class SkillSoundDefinition
    {
        /// <summary>Authored id value.</summary>
        public int id
        { get; set; }

        /// <summary>Authored path value.</summary>
        public string path
        { get; set; }

        /// <summary>Authored loop value.</summary>
        public bool loop
        { get; set; }

    }

}
