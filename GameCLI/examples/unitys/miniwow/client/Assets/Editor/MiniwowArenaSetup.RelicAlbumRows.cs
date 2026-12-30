using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Construct the album using the supplied component hierarchy.</summary>
public static partial class MiniwowArenaSetup
{
    /// <summary>Use a single light over a permanent unlit star.</summary>
    private static Image[] AlbumStars(RectTransform list)
    {
        var result = new Image[5];
        float left = (list.sizeDelta.x / unit - 208) / 2;
        for (int i = 0; i < result.Length; i++)
        {
            var star = Row(list, "RelicStar", i, left + 42 * i, 0);
            result[i] = Paint(At(star, "n29"));
        }

        return result;
    }

    /// <summary>Use the original horizontal fragment fill.</summary>
    private static Image AlbumFill(Transform bar)
    {
        var image = Paint(At(bar, "bar"));
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        return image;
    }

    /// <summary>Bind fixed cell references once in the authoring scene.</summary>
    private static UIRelicAlbumSlot AlbumSlot(RectTransform cell)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Data/Widgets/Explore/ExploreLevelGrayscale.mat");
        if (!material || !material.shader || !material.HasProperty("_GrayPhase") || material.GetFloat("_GrayPhase") != 1)
            throw new System.IO.InvalidDataException("Missing full grayscale for unowned relics.");

        var slot = cell.gameObject.AddComponent<UIRelicAlbumSlot>();
        var fields = new SerializedObject(slot);
        fields.FindProperty("frame").objectReferenceValue = Paint(At(cell, "n15"));
        fields.FindProperty("inset").objectReferenceValue = Paint(At(cell, "n16"));
        fields.FindProperty("icon").objectReferenceValue = Paint(At(cell, "icon"));
        fields.FindProperty("unownedMaterial").objectReferenceValue = material;
        fields.FindProperty("rank").objectReferenceValue = Label(cell, "level");
        fields.FindProperty("levelBadge").objectReferenceValue = At(cell, "n13").gameObject;
        fields.FindProperty("fragments").objectReferenceValue = At(cell, "pieceBar").gameObject;
        fields.FindProperty("fill").objectReferenceValue = AlbumFill(At(cell, "pieceBar"));
        fields.FindProperty("quantity").objectReferenceValue = Label(cell, "pieceBar/title");
        var stars = At(cell, "stars");
        fields.FindProperty("starRow").objectReferenceValue = stars.gameObject;
        var targets = fields.FindProperty("lights");
        var lights = AlbumStars(stars);
        targets.arraySize = lights.Length;
        for (int i = 0; i < lights.Length; i++)
            targets.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];

        fields.ApplyModifiedPropertiesWithoutUndo();
        return slot;
    }

    /// <summary>Author the reusable three-column entry and the batch comparison strip.</summary>
    private static void AlbumCard(RectTransform root)
    {
        root.sizeDelta = new Vector2(188, 230) * unit;
        Draw(root, "CatalogueRelicItem");
        Add("slot", AlbumSlot(At(root, "relicCom/relic")));
        Add("title", Label(root, "relicCom/name", "caption")).alignment = TextAnchor.MiddleCenter;
        At(root, "relicCom/prob").gameObject.SetActive(false);
        Add("inspect", Click(root));
        Add("indicators", At(root, "newRedDot").gameObject);
        Add("indicators", AlbumDot(root, "CatalogueRelicItem", "upLvRedDot"));
        Add("indicators", AlbumDot(root, "CatalogueRelicItem", "upStarRedDot"));
        var strip = Row(root, "UpStarRelicItem", 0, 0, 0);
        At(strip, "relic").gameObject.SetActive(false);
        Add("comparison", strip.gameObject);
        Add("previous", Label(strip, "oldStar"));
        Add("current", Label(strip, "newStar"));
    }

    /// <summary>Restore the set title, member strip and two visible effects.</summary>
    private static void AlbumSet(RectTransform root)
    {
        root.sizeDelta = new Vector2(687, 354) * unit;
        Draw(root, "RelicSetContainer");
        Add("info", Click(root, "infoBtn"));
        Add("title", Label(root, "setName"));
        Add("ribbon", Paint(At(root, "n0")));
        for (int i = 0; i < 3; i++)
        {
            var cell = Row(At(root, "sets"), "RelicSetCell3", i, i * 194, 0);
            At(cell, "clickBtn").gameObject.SetActive(false);
            Add("items", Click(cell));
            Add("cells", AlbumSlot(At(cell, "relic")));
        }

        for (int i = 0; i < 2; i++)
        {
            var row = Row(At(root, "conditions"), "RelicSetUnlockDescCom", i, 0, i * 42);
            Add("conditions", Label(row, "desc1"));
            Add("conditions", Label(row, "desc2"));
            Add("states", At(row, "n3").gameObject);
            Add("states", At(row, "n5").gameObject);
        }
    }

    /// <summary>Author a draggable surplus slider with a full-width raycast surface.</summary>
    private static void AlbumSource(RectTransform root)
    {
        root.sizeDelta = new Vector2(578, 135) * unit;
        Draw(root, "ConvertItem");
        Add("fragment", Paint(At(root, "item/icon")));
        var track = At(root, "slider");
        var background = Paint(track);
        background.color = Color.clear;
        background.raycastTarget = true;
        var slider = Add("amount", track.gameObject.AddComponent<Slider>());
        var fill = At(track, "bar");
        var grip = At(track, "grip");
        var area = Rect(track, "Travel", 23, 0, 394, 24);
        fill.SetParent(area, false);
        Stretch(fill);
        grip.SetParent(area, false);
        grip.anchorMin = grip.anchorMax = new Vector2(.5f, .5f);
        grip.anchoredPosition = Vector2.zero;
        slider.fillRect = fill;
        slider.handleRect = grip;
        slider.targetGraphic = Paint(At(grip, "n0"));
        slider.targetGraphic.raycastTarget = true;
        slider.wholeNumbers = true;
        slider.value = 0;
    }
}
