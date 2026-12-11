using System;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Stable recipe presentation shared by original product and material cells.</summary>
public partial class VMInnItem : VM
{
    /// <summary>Actual output product, independent of current list position.</summary>
    public int productId
    { get; set; }

    /// <summary>Parent-owned display selection or explicit crafting intention.</summary>
    public Func<int, Button, bool> selected
    { get; set; }

    /// <summary>Whether this raw material represents the existing contextual guide target.</summary>
    public bool isGuideTarget
    { get; set; }

    /// <summary>Current native visual position used only by the original material flight.</summary>
    public Vector3 sourcePosition
    { get; set; }

    /// <summary>Actual original item artwork.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;

    /// <summary>Committed inventory count.</summary>
    [Binding(typeof(SyncText))]
    string stock;

    /// <summary>Actual configured sale price; empty for raw materials.</summary>
    [Binding(typeof(SyncText))]
    string price;

    /// <summary>Original selection outline.</summary>
    [Binding(typeof(SyncVisible))]
    bool selection;

    /// <summary>Original contextual missing-material bubble.</summary>
    [Binding(typeof(SyncVisible))]
    bool shortage;

    /// <summary>Accepts input when no foreground manual production is playing.</summary>
    [Binding(typeof(SyncInteractable))]
    bool selectInteractable;

    /// <summary>Stable recipe selection or production input.</summary>
    [Binding]
    ButtonClick selectClick;
}
