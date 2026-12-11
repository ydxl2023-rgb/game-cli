using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static MiniwowExploreLevelSetup;

/// <summary>Authors the original BuyStrengthPage and Common RewardPage for the necessary horn supply.</summary>
public static class MiniwowExploreSupplySetup
{
    /// <summary>Original720-wide source to approved1080-wide conversion.</summary>
    private const float units = 1.5f;

    /// <summary>Product-owned exploration assets.</summary>
    private const string folder = "Assets/Data/Widgets/Explore/";

    /// <summary>Saves only the reviewed supply popup and its original success overlay.</summary>
    /// <param name="source">Selected decoded source components.</param>
    /// <param name="sprites">Recovered original bitmap assets.</param>
    internal static void Build(JObject source, Dictionary<string, Sprite> sprites)
    {
        BuildSupply(source, sprites);
        BuildReward(source, sprites);
    }

    /// <summary>Authors original inventory, recovery, bundle, cost and daily-allowance sections.</summary>
    /// <param name="source">Selected decoded source components.</param>
    /// <param name="sprites">Recovered original bitmap assets.</param>
    private static void BuildSupply(JObject source, Dictionary<string, Sprite> sprites)
    {
        var original = Component(source, "BuyStrengthPage");
        var root = Page("UIExploreHorn", false, true);
        root.AddComponent<UIExploreHorn>();
        try
        {
            var canvas = SourceCanvas(root);
            var panel = Node("Panel", canvas, Child(original, "n35"));
            var popup = Component(source, "CommonPopupMiddle");
            Picture("Backing", panel, Child(popup, "n0"), sprites["common_bg_9_1"], new Vector2(677, 682));
            Picture("Ribbon", panel, Child(popup, "n2"), sprites["common_title_21"]);
            string panelTitle = (string)Child(original, "n35")["instanceProperties"]
                .Single(item => (string)item["target"] == "title" && (int)item["property"] == 0)["value"];
            var title = Label("PanelTitle", panel, Child(popup, "title"), panelTitle);
            title.rectTransform.sizeDelta = new Vector2(330, title.rectTransform.sizeDelta.y);
            foreach (var child in original["children"].Where(item => (int)item["kind"] == 0))
                Picture((string)child["name"], canvas, child, sprites[(string)child["sourceName"]]);

            Label("Recovery", canvas, Child(original, "descTxt"), string.Empty);
            Label("ItemDescription", canvas, Child(original, "n43"), (string)Child(original, "n43")["text"]);
            Label("Remaining", canvas, Child(original, "numTxt"), string.Empty);
            var item = Node("Item", canvas, Child(original, "itemCom"));
            var setting = FormalRows("ExploreHornSetting").Properties().First().Value;
            Item(item, source, (int)setting["ItemID"], "ItemFrame");
            var cost = Node("CostLabel", canvas, Child(original, "costLabel"));
            var costSource = Component(source, "CostLabel");
            var costIcon = Node("CostIcon", cost, Child(costSource, "icon")).gameObject.AddComponent<Image>();
            costIcon.preserveAspect = true;
            costIcon.raycastTarget = false;
            costIcon.sprite = ItemSprite((int)setting["CostItemID"], "SmallIconPath");
            var costLabel = Label("Cost", cost, Child(costSource, "title"), string.Empty);
            costLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            var bar = Node("CapacityProgress", canvas, Child(original, "bar"));
            var barSource = Component(source, "StaminaBar");
            Picture("Background", bar, Child(barSource, "n0"), sprites["terr_bg_9"]);
            var fill = Picture("Fill", bar, Child(barSource, "bar"), sprites["terr_bg_9_1"]);
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.rectTransform.anchoredPosition = Vector2.zero;
            var slider = bar.gameObject.AddComponent<Slider>();
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            var capacity = Label("Capacity", bar, Child(barSource, "title"), string.Empty);
            capacity.rectTransform.sizeDelta = new Vector2(240, capacity.rectTransform.sizeDelta.y);
            capacity.rectTransform.pivot = new Vector2(.5f, .5f);
            capacity.rectTransform.anchoredPosition = new Vector2(236.5f, -12) * units;
            capacity.alignment = TextAnchor.MiddleCenter;

            var buy = Node("BuyBtn", canvas, Child(original, "buyBtn"));
            var buttonSource = Component(source, "CommonButtonBig");
            Picture("Backing", buy, Child(buttonSource, "back"), ButtonBacking(source,
                Child(original, "buyBtn"), sprites));
            var buyLabel = Label("Title", buy, Child(buttonSource, "title"),
                (string)Child(original, "buyBtn")["instanceTitle"]);
            ApplyControllerColor(buyLabel, Child(buttonSource, "title"), 1, "1");
            buyLabel.rectTransform.pivot = new Vector2(.5f, .5f);
            buyLabel.rectTransform.anchoredPosition = new Vector2(140, -55.5f) * units;
            buyLabel.alignment = TextAnchor.MiddleCenter;
            Hit("BuyClick", buy);
            var close = Node("CloseBtn", canvas, Child(original, "closeBtn"));
            var closeSource = Component(source, "CloseButton");
            foreach (var child in closeSource["children"].Where(item => item["sourceName"] != null))
                Picture((string)child["name"], close, child, sprites[(string)child["sourceName"]]);

            Hit("CloseClick", close);
            var feedback = Rect("Feedback", canvas);
            feedback.anchoredPosition = new Vector2(120, -1066) * units;
            feedback.sizeDelta = new Vector2(480, 40) * units;
            var message = feedback.gameObject.AddComponent<Text>();
            ApplyText(message, Child(original, "descTxt"));
            message.fontSize = 27;
            message.alignment = TextAnchor.MiddleCenter;
            message.text = string.Empty;
            PrefabUtility.SaveAsPrefabAsset(root, folder + "UIExploreHorn.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Authors the source common reward panel, original arrival clips and one actual bundle row.</summary>
    /// <param name="source">Selected decoded source components.</param>
    /// <param name="sprites">Recovered original bitmap assets.</param>
    private static void BuildReward(JObject source, Dictionary<string, Sprite> sprites)
    {
        var original = Component(source, "RewardPage");
        var root = Page("UIExploreHornReward", true);
        root.AddComponent<UIExploreHornReward>();
        try
        {
            var canvas = SourceCanvas(root);
            var panel = Node("Panel", canvas, Child(original, "n15"));
            var panelSource = Component(source, "RewardPanel");
            var targets = new Dictionary<string, RectTransform>();
            foreach (var child in panelSource["children"])
            {
                string name = (string)child["name"];
                Sprite sprite;
                if ((int)child["kind"] == 0)
                    sprite = sprites[(string)child["sourceName"]];
                else
                {
                    string url = (string)child["loader"]?["url"];
                    var asset = source["assets"].Single(item => (string)item["url"] == url);
                    sprite = sprites[(string)asset["name"]];
                }

                var image = Picture(name, panel, child, sprite);
                if (name == "n15")
                    image.rectTransform.sizeDelta = new Vector2(720, 871) * units;

                targets[name] = image.rectTransform;
            }

            Motion(panel, panelSource, targets, ExploreRewardAnimationNames.panel);
            foreach (var child in original["children"].Where(item => (int)item["kind"] == 0))
                Picture((string)child["name"], canvas, child, sprites[(string)child["sourceName"]]);
            foreach (var child in original["children"].Where(item => (int)item["kind"] == 6))
            {
                var caption = Label((string)child["name"], canvas, child, (string)child["text"]);
                if ((string)child["name"] == "n1")
                {
                    var rectangle = caption.rectTransform;
                    rectangle.SetParent(canvas.parent, false);
                    rectangle.anchorMin = rectangle.anchorMax = new Vector2(.5f, 0);
                    rectangle.pivot = new Vector2(.5f, 0);
                    rectangle.anchoredPosition = new Vector2(0, 66) * units;
                    caption.alignment = TextAnchor.MiddleCenter;
                }
            }

            var rewards = Node("Rewards", canvas, Child(original, "itemList"));
            rewards.sizeDelta = new Vector2(168, 168) * units;
            var viewport = Full("Viewport", rewards);
            var content = Full("Content", viewport);
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var scroll = rewards.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = false;
            var template = Rect("RewardTemplate", viewport);
            template.sizeDelta = new Vector2(148, 148) * units;
            template.gameObject.AddComponent<UIExploreReward>();
            var itemSource = Component(source, "RewardItem");
            var item = Node("item", template, Child(itemSource, "item"));
            var setting = FormalRows("ExploreHornSetting").Properties().First().Value;
            Item(item, source, (int)setting["ItemID"], "Frame");
            Motion(template, itemSource, new Dictionary<string, RectTransform>
            {
                ["item"] = item
            }, ExploreRewardAnimationNames.item);
            template.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, folder + "UIExploreHornReward.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Authors the original item border, shared icon target and amount caption.</summary>
    /// <param name="owner">Existing original item rectangle.</param>
    /// <param name="source">Decoded original components.</param>
    /// <param name="itemID">Actual item identity from the formal horn setting.</param>
    /// <param name="frameName">Formal VM binding target for the actual quality frame.</param>
    private static void Item(RectTransform owner, JObject source, int itemID, string frameName)
    {
        var itemSource = Component(source, "CommonItem");
        Picture(frameName, owner, Child(itemSource, "border"), ItemSprite(itemID, "QualityFramePath"));
        var icon = Full("Icon", owner).gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        Label("Amount", owner, Child(itemSource, "title"), string.Empty);
    }

    /// <summary>Reuses the existing original-track baker and target package's supported easing curves.</summary>
    /// <param name="owner">Original motion owner.</param>
    /// <param name="source">Original component transition definition.</param>
    /// <param name="targets">Exact authored transition targets.</param>
    /// <param name="name">Stable named animation clip.</param>
    private static void Motion(RectTransform owner, JToken source,
        Dictionary<string, RectTransform> targets, string name)
    {
        var transition = source["transitions"].Single(item => (string)item["name"] == "in");
        var clip = MiniwowBattleMapCellSetup.BuildClip(name, transition, targets, owner, source);
        string path = folder + name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(clip, existing);
            Object.DestroyImmediate(clip);
            clip = existing;
        }
        else
            AssetDatabase.CreateAsset(clip, path);

        var motion = owner.gameObject.AddComponent<Animation>();
        motion.playAutomatically = false;
        motion.AddClip(clip, name);
        var player = owner.gameObject.AddComponent<ExploreRewardMotion>();
        var fields = new SerializedObject(player);
        fields.FindProperty("motion").objectReferenceValue = motion;
        fields.FindProperty("clipName").stringValue = name;
        fields.ApplyModifiedPropertiesWithoutUndo();
    }
}
