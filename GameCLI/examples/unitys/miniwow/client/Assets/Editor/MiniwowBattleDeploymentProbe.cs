using System.Linq;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Read-only diagnostics for deployment ownership and independent profession controls.</summary>
public static class MiniwowBattleDeploymentProbe
{
    /// <summary>Captures active party views and the original portal caster separately.</summary>
    /// <returns>Native view identities and renderer state, without changing player data.</returns>
    public static string Inspect()
    {
        var world = UnityEngine.Object.FindObjectsOfType<SkeletonAnimation>()
            .Where(actor => actor.skeletonDataAsset && Relevant(actor.skeletonDataAsset.name))
            .Select(actor => new {
                path = Path(actor.transform), model = actor.skeletonDataAsset.name,
                source = actor.skeletonDataAsset.skeletonJSON.name,
                active = actor.gameObject.activeInHierarchy,
                renderer = actor.GetComponent<MeshRenderer>().enabled
            }).ToArray();
        var graphics = UnityEngine.Object.FindObjectsOfType<SkeletonGraphic>()
            .Select(actor => new {
                path = Path(actor.transform), model = actor.skeletonDataAsset.name,
                source = actor.skeletonDataAsset.skeletonJSON.name,
                active = actor.gameObject.activeInHierarchy,
                animation = actor.AnimationState.GetCurrent(0)?.Animation.Name,
                position = actor.transform.position.ToString(), scale = actor.transform.localScale.ToString()
            }).ToArray();
        var cells = UnityEngine.Object.FindObjectsOfType<Text>()
            .Where(text => text.name.Contains("ProfessionText"))
            .Select(text => new { text.name, text.text, text.fontSize }).ToArray();

        var filters = UnityEngine.Object.FindObjectsOfType<Image>()
            .Where(item => item.name.StartsWith("GatherProfessionCell")
                || item.name.StartsWith("Member"))
            .Select(item => new {
                item.name, enabled = item.enabled,
                sprite = item.sprite ? item.sprite.name : null, tint = item.color.ToString()
            }).ToArray();

        var levels = UnityEngine.Object.FindObjectsOfType<Text>()
            .Where(text => text.name.StartsWith("GatherLevel") || text.name.StartsWith("ResultLevel"))
            .Select(text => new {
                text.name, text.text, active = text.isActiveAndEnabled,
                parent = Path(text.transform.parent), sibling = text.transform.GetSiblingIndex(),
                scale = text.transform.localScale.ToString()
            }).ToArray();

        return JsonConvert.SerializeObject(new {
            render = new { width = Screen.width, height = Screen.height },
            world, graphics, cells, filters, levels
        });
    }

    /// <summary>Checks source asset names used by owned hero renderers.</summary>
    /// <param name="name">Native asset name.</param>
    /// <returns>Whether its owning skeleton requires source-level inspection.</returns>
    private static bool Relevant(string name)
    {
        return name.Contains("20025") || name.Contains("20029") || name.Contains("20033")
            || name.Contains("mage") || name == "Skeleton";
    }

    /// <summary>Records the exact owning hierarchy for diagnostic evidence.</summary>
    /// <param name="node">Visible object transform.</param>
    /// <returns>Full hierarchy path.</returns>
    private static string Path(Transform node)
    {
        string result = node.name;
        while (node.parent)
        {
            node = node.parent;
            result = node.name + "/" + result;
        }

        return result;
    }
}
