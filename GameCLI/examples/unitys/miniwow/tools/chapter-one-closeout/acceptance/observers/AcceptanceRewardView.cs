using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Observes actual reward icon instances and localized captions without altering presentation.</summary>
public static class AcceptanceRewardView
{
    /// <summary>Captures live reward artwork, caption text and actual visibility.</summary>
    /// <returns>Real instantiated UI objects, not serialized template-only evidence.</returns>
    public static string Snapshot()
    {
        return new JObject
        {
            ["frame"] = Time.frameCount,
            ["icons"] = JArray.FromObject(UnityEngine.Object.FindObjectsOfType<Image>(true)
                .Where(image => image.name == "RewardIcon(Clone)").Select(image => new
                {
                    active = image.gameObject.activeInHierarchy,
                    sprite = image.sprite ? AssetDatabase.GetAssetPath(image.sprite) : null,
                    image.color.a
                })),
            ["captions"] = JArray.FromObject(UnityEngine.Object.FindObjectsOfType<Text>(true)
                .Where(text => text.name == "RewardCaption(Clone)").Select(text => new
                {
                    active = text.gameObject.activeInHierarchy,
                    text.text,
                    text.color.a
                }))
        }.ToString();
    }
}
