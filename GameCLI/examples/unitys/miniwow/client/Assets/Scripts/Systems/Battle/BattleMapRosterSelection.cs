using UnityEngine;

/// <summary>Forwards one native fixed footer button to its parent-owned map selection.</summary>
public sealed class BattleMapRosterSelection : MonoBehaviour
{
    /// <summary>Explicitly authored parent presentation.</summary>
    [SerializeField]
    private BattleMapRosterView roster;

    /// <summary>Original fixed slot index; identity is resolved on each click.</summary>
    [SerializeField]
    private int slot;

    /// <summary>Selects the actual current occupant without capturing a stale hero identity.</summary>
    public void Select()
    {
        roster.SelectSlot(slot);
    }
}
