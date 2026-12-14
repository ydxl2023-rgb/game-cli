using Oathx.Widget;

/// <summary>Links the original expanded stock controls to their saved item.</summary>
public sealed class UIForgeShelf : UIWidget<VMForgeShelf>
{
    /// <summary>Emits fresh intentions using the current model.</summary>
    /// <returns>Whether all controls were bound.</returns>
    protected override bool Bind()
    {
        vm.ShelfInspect = button => Send(new ReqBlacksmithSelect { shelf = true, identity = vm.identity });
        vm.ShelfProtect = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Lock, ids = new[] { vm.identity }, locked = vm.locked
        });
        vm.ShelfBreak = button => Send(new ReqEquipmentOperation {
            action = BlacksmithAction.Dismantle, ids = new[] { vm.identity }
        });

        return true;
    }
}
