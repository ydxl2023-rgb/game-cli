using System;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Widget;
using UnityEditor;
using UnityEngine;

/// <summary>Reads exact native Metadata identities around real Inspector selection and repaint.</summary>
public static class WidgetInspectorReviewObserver
{
    /// <summary>Reads all authored fields without generating or modifying native assets.</summary>
    /// <param name="path">Explicit formal prefab asset path.</param>
    /// <returns>Stable field type, target and component reference identities.</returns>
    public static string Snapshot(string path)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!root)
            throw new InvalidOperationException("Native prefab is unavailable: " + path);

        return JsonConvert.SerializeObject(new
        {
            path,
            guid = AssetDatabase.AssetPathToGUID(path),
            selected = Selection.activeObject ? Identity(Selection.activeObject) : null,
            metadata = root.GetComponentsInChildren<Metadata>(true).Select(metadata => new
            {
                identity = Identity(metadata),
                widget = metadata.GetComponents<IWidget>().Select(widget => widget.GetType().Name),
                metadata.className,
                metadata.classGuid,
                fields = metadata.metadatas.Select(field => new
                {
                    field.name,
                    field.type,
                    field.hash,
                    targets = field.targets?.Select(target => target ? Identity(target) : null),
                    components = field.components?.Select(component => component ? Identity(component) : null)
                })
            })
        });
    }

    /// <summary>Selects only an actual native page or child widget for subsequent desktop Inspector review.</summary>
    /// <param name="path">Explicit formal prefab asset path.</param>
    /// <param name="typeName">Actual existing widget type requested by the reviewer.</param>
    /// <returns>The selected native identity and read-only metadata snapshot.</returns>
    public static string Select(string path, string typeName)
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var widget = root.GetComponentsInChildren<IWidget>(true).Single(value => value.GetType().Name == typeName);
        Selection.activeObject = widget.gameObject;
        EditorGUIUtility.PingObject(widget.gameObject);

        return Snapshot(path);
    }

    /// <summary>Reads native identities without relying on hierarchy names as object authority.</summary>
    /// <param name="value">Existing asset object.</param>
    /// <returns>Its stable serialized identity.</returns>
    private static string Identity(UnityEngine.Object value)
    {
        return GlobalObjectId.GetGlobalObjectIdSlow(value).ToString();
    }
}
