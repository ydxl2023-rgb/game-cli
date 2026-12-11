using Oathx.Widget;
using UnityEngine;

/// <summary>Bindings for skill learning presentation.</summary>
public partial class VMSkillHero : VM
{
    /// <summary>Configured hero portrait.</summary>
    [Binding(typeof(SyncImage))]
    string portrait;

    /// <summary>Original hero selection enlarges the portrait instead of adding a button backdrop.</summary>
    [Binding(typeof(SyncScale))]
    Vector3 scale;
}
