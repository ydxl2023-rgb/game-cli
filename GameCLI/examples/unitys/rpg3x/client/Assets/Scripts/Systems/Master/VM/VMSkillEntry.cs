using Oathx.Widget;
using UnityEngine;

/// <summary>Bindings for skill learning presentation.</summary>
public partial class VMSkillEntry : VM
{
    /// <summary>Presentation binding for skillName.</summary>
    [Binding(typeof(SyncText))]
    string skillName;

    /// <summary>Presentation binding for description.</summary>
    [Binding(typeof(SyncText))]
    string description;

    /// <summary>Presentation binding for icon.</summary>
    [Binding(typeof(SyncImage))]
    string icon;

    /// <summary>Presentation binding for learnVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool learnVisible;

    /// <summary>Presentation binding for learnedVisible.</summary>
    [Binding(typeof(SyncVisible))]
    bool learnedVisible;

    /// <summary>Presentation binding for learnClick.</summary>
    [Binding]
    ButtonClick learnClick;

    /// <summary>Original background material for the learning state.</summary>
    [Binding(typeof(SyncMaterial))]
    Material backgroundMaterial;
}

