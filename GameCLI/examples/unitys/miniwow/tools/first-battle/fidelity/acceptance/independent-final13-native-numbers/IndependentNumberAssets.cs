using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reads the real prefab references without creating, editing or saving assets.</summary>
public static class IndependentNumberAssets
{
    /// <summary>Private serialization inspection flags.</summary>
    private const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reads a serialized field from its concrete runtime type.</summary>
    private static T Read<T>(object item, string field)
    {
        return (T)item.GetType().GetField(field, flags).GetValue(item);
    }

    /// <summary>Returns original atlas, metrics, child Graphic and CanvasRenderer bindings.</summary>
    public static string Inspect()
    {
        var result = new JArray();
        foreach (string style in new[] { "BattleText_Damage", "BattleText_Heal", "BattleText_Common" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/BattleEntry/Numbers/" + style + ".prefab");
            var indicator = prefab.GetComponent<BattleNumberIndicator>();
            var rows = new JArray();
            foreach (var graphic in prefab.GetComponentsInChildren<Graphic>(true))
            {
                var color = (Color32)graphic.color;
                var rect = graphic.rectTransform;
                var row = new JObject { ["name"] = graphic.name, ["type"] = graphic.GetType().Name,
                    ["canvasRenderer"] = graphic.GetComponent<CanvasRenderer>() ? true : false,
                    ["texture"] = AssetDatabase.GetAssetPath(graphic.mainTexture),
                    ["textureSize"] = new JArray(graphic.mainTexture.width, graphic.mainTexture.height),
                    ["rectSize"] = new JArray(rect.sizeDelta.x, rect.sizeDelta.y),
                    ["color"] = new JArray(color.r,color.g,color.b,color.a),
                    ["raycastTarget"] = graphic.raycastTarget };
                var number = graphic as BattleBitmapText;
                if (number)
                {
                    row["sourceSize"] = Read<int>(number,"sourceSize");
                    row["formatSize"] = Read<int>(number,"formatSize");
                    row["letterSpacing"] = Read<int>(number,"letterSpacing");
                    row["units"] = Read<float>(number,"units");
                    var glyphs = new JArray();
                    foreach (object glyph in Read<Array>(number,"glyphs"))
                    {
                        Rect bounds = Read<Rect>(glyph,"bounds");
                        Rect uv = Read<Rect>(glyph,"uv");
                        glyphs.Add(new JObject { ["character"] = Read<int>(glyph,"character"),
                            ["bounds"] = new JArray(bounds.x,bounds.y,bounds.width,bounds.height),
                            ["uv"] = new JArray(uv.x,uv.y,uv.width,uv.height),
                            ["advance"] = Read<int>(glyph,"advance"), ["lineHeight"] = Read<int>(glyph,"lineHeight") });
                    }
                    row["glyphs"] = glyphs;
                }
                var image = graphic as Image;
                if (image && image.sprite)
                    row["spriteUv"] = new JArray(image.sprite.uv.Select(value => new JArray(value.x,value.y)));
                rows.Add(row);
            }
            result.Add(new JObject { ["style"] = style, ["duration"] = Read<AnimationClip>(indicator,"transition").length,
                ["originalSize"] = new JArray(Read<Vector2>(indicator,"originalSize").x,Read<Vector2>(indicator,"originalSize").y),
                ["pivotAsAnchor"] = Read<bool>(indicator,"pivotAsAnchor"), ["graphics"] = rows });
        }
        return result.ToString();
    }
}
