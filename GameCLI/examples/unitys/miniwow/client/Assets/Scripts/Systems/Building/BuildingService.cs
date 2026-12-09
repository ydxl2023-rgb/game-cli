/// <summary>Resolved building service values derived from the current building level.</summary>
public sealed class BuildingService
{
    /// <summary>Building that provides this service.</summary>
    public int buildingId
    { get; set; }

    /// <summary>Material consumed by the offline recipe.</summary>
    public int materialId
    { get; set; }

    /// <summary>Product produced and consumed.</summary>
    public int productId
    { get; set; }

    /// <summary>Price paid by the hero.</summary>
    public int price
    { get; set; }

    /// <summary>Service duration after the building reduction.</summary>
    public float seconds
    { get; set; }

    /// <summary>Configured recovery percentage.</summary>
    public int recoveryPercent
    { get; set; }
}
