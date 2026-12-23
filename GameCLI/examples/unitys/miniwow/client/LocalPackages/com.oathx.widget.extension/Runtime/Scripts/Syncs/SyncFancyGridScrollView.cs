using UnityEngine;

namespace Oathx.Widget
{

    [Binding(typeof(FancyGridScrollView))]
    public class SyncFancyGridScrollView : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (!(component is FancyGridScrollView grid))
                throw new System.ArgumentNullException($"The bound component {component.GetType().Name} and synchronizer [FancyGridView] do not match");

            grid.BindSource(value as IContainer);
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is FancyGridScrollView grid && grid)
                    grid.BindSource(null);
            }
        }
    }

    public delegate bool FancyGridClick(FancyGridScrollView sender, int index);

    [Binding(typeof(FancyGridScrollView))]
    public class SyncFancyGridClick : ISyncAction
    {
        public void Sync(string propertyName, object value, Property property, Component component)
        {
            if (component is FancyGridScrollView c)
            {
                if (value is FancyGridClick click)
                {
                    c.SetCellClicked((v) => {
                        click?.Invoke(c, v);
                    });
                }
                else
                {
                    throw new System.InvalidCastException($"Sync property {propertyName} to {c.name} failure" +
                           $" Invalid cast {value.GetType()} to {typeof(FancyGridClick).Name}");
                }
            }
        }

        public void UnSync(Property property)
        {
            foreach (var component in property.components)
            {
                if (component is FancyGridScrollView grid && grid)
                    grid.SetCellClicked(null);
            }
        }
    }
}