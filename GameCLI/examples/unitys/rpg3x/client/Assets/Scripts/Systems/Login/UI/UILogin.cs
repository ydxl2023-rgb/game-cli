using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Legacy login controls adapted to the current widget lifecycle.
/// </summary>
[Config("Assets/Data/Widgets/Login/Login.prefab", WidgetLayer.center, cacheWidget: false)]
public class UILogin : UIWidget<VMLogin>
{
    /// <summary>
    /// Native server dropdown, explicitly bound in the prefab.
    /// </summary>
    [SerializeField]
    private Dropdown serverDropdown;

    /// <summary>
    /// Detached catalog identifiers matching displayed option indices.
    /// </summary>
    private readonly List<int> serverIds = new List<int>();

    /// <summary>
    /// Release the native dropdown listener when its VM is released.
    /// </summary>
    /// <param name="refVM">View model being released.</param>
    public override void Unref(VM refVM)
    {
        if (ReferenceEquals(vm, refVM) && serverDropdown)
            serverDropdown.onValueChanged.RemoveListener(OnServerChanged);

        base.Unref(refVM);
    }

    /// <summary>
    /// Render detached server options and the selected value.
    /// </summary>
    /// <param name="entity">Current login state.</param>
    /// <returns>True when the page was refreshed.</returns>
    public bool Invalidate(LoginEntity entity)
    {
        if (!vm)
            return false;

        if (!entity)
            return false;

        var entries = entity.GetServers();
        var options = new List<Dropdown.OptionData>();
        serverIds.Clear();
        int selectedIndex = 0;
        foreach (var entry in entries)
        {
            if (entry.id == entity.selectedServer)
                selectedIndex = serverIds.Count;

            serverIds.Add(entry.id);
            options.Add(new Dropdown.OptionData(entry.name));
        }

        serverDropdown.options = options;
        serverDropdown.SetValueWithoutNotify(selectedIndex);
        serverDropdown.RefreshShownValue();
        serverDropdown.interactable = !entity.enteringHome;
        vm.CanEnter = entity.CanEnter();
        vm.Message = entity.messageId == Config.Excel.LOGIN_PREVIEW
            ? string.Empty : CommonText.Get(entity.messageId);

        return true;
    }

    /// <summary>
    /// Connect the two legacy interactions.
    /// </summary>
    /// <returns>True when required references are available.</returns>
    protected override bool Bind()
    {
        if (!serverDropdown)
            return false;

        vm.EnterClick = Send<ReqLoginEnterGame>;
        serverDropdown.onValueChanged.RemoveListener(OnServerChanged);
        serverDropdown.onValueChanged.AddListener(OnServerChanged);

        return true;
    }

    /// <summary>
    /// Publish the selected identifier without changing business state in UI.
    /// </summary>
    /// <param name="index">Selected dropdown option.</param>
    private void OnServerChanged(int index)
    {
        if (index >= 0 && index < serverIds.Count)
            Send(new ReqLoginSelectServer { serverId = serverIds[index] });
    }
}

/// <summary>
/// Request entry with the current selection.
/// </summary>
public sealed class ReqLoginEnterGame : UIRequestEvent
{
}

/// <summary>
/// Request a configured server selection.
/// </summary>
public sealed class ReqLoginSelectServer : UIRequestEvent
{
    /// <summary>
    /// Catalog identifier selected by the player.
    /// </summary>
    public int serverId
    { get; set; }
}
