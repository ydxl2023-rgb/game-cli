using Oathx.Widget;

/// <summary>Localized task completion announcement.</summary>
public partial class VMTaskFinish : VM
{
    /// <summary>Description of the task whose completion was committed.</summary>
    [Binding(typeof(SyncText))]
    string title;
}
