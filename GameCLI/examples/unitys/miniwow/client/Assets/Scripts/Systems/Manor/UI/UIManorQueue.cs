using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One bound job in the territory queue.</summary>
public sealed class UIManorQueue : UIWidget<VMManorQueue>
{
    /// <summary>Travel control shown only on a different map.</summary>
    [SerializeField]
    private GameObject visit;

    /// <summary>Owner ribbon.</summary>
    [SerializeField]
    private Image ribbon;

    /// <summary>Local and visiting territory ribbon art.</summary>
    [SerializeField]
    private Sprite[] ribbonArt;

    /// <summary>Attack and defense names.</summary>
    [SerializeField]
    private Text[] players;

    /// <summary>Portrait and empty indicators for each side.</summary>
    [SerializeField]
    private GameObject[] parts;

    /// <summary>Travel direction indicators.</summary>
    [SerializeField]
    private GameObject[] arrows;

    /// <summary>Apply the source controllers for the current job.</summary>
    /// <returns>Whether the current row was bound.</returns>
    protected override bool Bind()
    {
        Player(0, vm.attackName);
        Player(1, vm.defendName);
        ribbon.sprite = ribbonArt[vm.owner == 1 ? 0 : 1];
        arrows[0].SetActive(vm.speed > 0);
        arrows[1].SetActive(vm.speed < 0);
        visit.SetActive(vm.canVisit);

        return true;
    }

    /// <summary>Release the row before destruction.</summary>
    private void OnDestroy()
    {
        if (vm)
            Unref(vm);
    }

    /// <summary>Select an occupied or vacant side.</summary>
    /// <param name="side">Attack or defense slot.</param>
    /// <param name="caption">Current lord name, empty if absent.</param>
    private void Player(int side, string caption)
    {
        bool occupied = !string.IsNullOrEmpty(caption);
        players[side].text = caption;
        parts[4 * side].SetActive(occupied);
        for (int i = 1; i < 4; ++i)
            parts[4 * side + i].SetActive(!occupied);
    }
}
