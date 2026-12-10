using System;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One original medicine or material card identified by its actual recipe.</summary>
public partial class VMHospitalItem : VM
{
    /// <summary>Actual output identity, independent of the visible list position.</summary>
    public int productId
    { get; set; }

    /// <summary>Owning page's explicit selection or production intention.</summary>
    public Func<int, Button, bool> selected
    { get; set; }

    /// <summary>Whether this material owns the existing first-recipe guide.</summary>
    public bool isGuideTarget
    { get; set; }

    /// <summary>Current visual origin for the post-commit material flight.</summary>
    public Vector3 sourcePosition
    { get; set; }

    /// <summary>Current original offset used only to anchor the material information bubble.</summary>
    public Vector3 sourceBubblePosition
    { get; set; }

    /// <summary>Current native card dimensions used only by its original material flight.</summary>
    public Vector2 sourceSize
    { get; set; }

    /// <summary>Original item artwork path.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Committed inventory quantity.</summary>
    [Binding(typeof(SyncText))]
    string stock;

    /// <summary>Final service price, empty for a material.</summary>
    [Binding(typeof(SyncText))]
    string price;

    /// <summary>Original selected-medicine arrow.</summary>
    [Binding(typeof(SyncVisible))]
    bool selection;

    /// <summary>Original last-material shortage bubble.</summary>
    [Binding(typeof(SyncVisible))]
    bool shortage;

    /// <summary>Whether this material's foreground production has finished.</summary>
    [Binding(typeof(SyncInteractable))]
    bool selectInteractable;

    /// <summary>Stable medicine selection or production input.</summary>
    [Binding]
    ButtonClick selectClick;
}
