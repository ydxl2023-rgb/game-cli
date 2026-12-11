using Oathx.Widget;

/// <summary>The original material image for one independent committed-batch flight.</summary>
public partial class VMHospitalMaterialFlight : VM
{
    /// <summary>Actual original artwork owned by this flight's existing sprite synchronizer.</summary>
    [Binding(typeof(SyncSprite))]
    string icon;
}
