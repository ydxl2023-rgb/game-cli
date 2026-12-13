using Oathx.Widget;

/// <summary>Owns the metadata binding for one fixed original probability row.</summary>
public sealed class UIRecruitLevelRow : UIWidget<VMRecruitLevelRow>
{
    /// <summary>Releases the row's binding with the owning page.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }
}
