using System.Linq;
using Newtonsoft.Json;
using Oathx.Widget.Editor;
using UnityEditor;

/// <summary>Uses the existing native settings mechanism to register the installed extension synchronizers.</summary>
public static class BattleStructureInspectorSetup
{
    /// <summary>Persists only the actual required assembly in this independent product's Widget settings.</summary>
    public static string Configure()
    {
        var settings = WidgetSettings.Instance;
        var before = settings.injectAssemblyNames.ToArray();
        if (!before.Contains("Oathx.Widget.Extension"))
            settings.injectAssemblyNames = before.Concat(new[] { "Oathx.Widget.Extension" }).ToArray();
        WidgetSettings.Save(true);
        WidgetMetadataInspector.TryCollectSyncTypes();

        return JsonConvert.SerializeObject(new { before, after = settings.injectAssemblyNames,
            fancyClick = WidgetMetadataInspector.GetBindTypeName("SyncFancyGridClick"),
            fancyList = WidgetMetadataInspector.GetBindTypeName("SyncFancyGridScrollView") });
    }

    /// <summary>Clears only previously archived Console entries before the final clean regression.</summary>
    public static void ClearArchivedConsole()
    {
        var type = typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
        type.GetMethod("Clear").Invoke(null, null);
    }

    /// <summary>Deselects the inspected asset after recording its before/after metadata.</summary>
    public static void Deselect()
    {
        Selection.activeObject = null;
    }
}
