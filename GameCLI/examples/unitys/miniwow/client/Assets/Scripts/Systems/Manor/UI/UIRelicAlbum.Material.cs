using System;
using System.Collections.Generic;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;
using Excel = Config.Excel;

/// <summary>Material information, quantity controls and linked recipes.</summary>
public sealed partial class UIRelicAlbum
{
    /// <summary>Configured material identities.</summary>
    [SerializeField]
    private int[] materials;

    /// <summary>Localized names with descriptions in the following row.</summary>
    [SerializeField]
    private int[] nameKeys;

    /// <summary>Source quality borders.</summary>
    [SerializeField]
    private Sprite[] borders;

    /// <summary>Detail cost borders.</summary>
    [SerializeField]
    private Image[] costBorders;

    /// <summary>Refund quality frames.</summary>
    [SerializeField]
    private Image[] refundBorders;

    /// <summary>Converted material quality.</summary>
    [SerializeField]
    private Image exchangeBorder;

    /// <summary>Original item information.</summary>
    [SerializeField]
    private RectTransform bubble;

    /// <summary>Source arrow.</summary>
    [SerializeField]
    private RectTransform arrow;

    /// <summary>Plain plate, source plate and source header.</summary>
    [SerializeField]
    private GameObject[] bubbleModes;

    /// <summary>Name, quantity and description.</summary>
    [SerializeField]
    private Text[] bubbleLabels;

    /// <summary>Selected material.</summary>
    [SerializeField]
    private Image bubbleIcon;

    /// <summary>Quality frame.</summary>
    [SerializeField]
    private Image bubbleBorder;

    /// <summary>Source choices.</summary>
    [SerializeField]
    private Button[] routes;

    /// <summary>Source captions.</summary>
    [SerializeField]
    private Text[] routesText;

    /// <summary>Source separators.</summary>
    [SerializeField]
    private GameObject[] separators;

    /// <summary>Craft controls.</summary>
    [SerializeField]
    private Button[] crafting;

    /// <summary>Quantity selection.</summary>
    [SerializeField]
    private Slider quantity;

    /// <summary>Name, balance, addition, description and quantity.</summary>
    [SerializeField]
    private Text[] craftLabels;

    /// <summary>Required quantities and target output.</summary>
    [SerializeField]
    private Text[] ingredientCosts;

    /// <summary>Available quantities.</summary>
    [SerializeField]
    private Text[] ingredientBalances;

    /// <summary>Ingredient shortcuts.</summary>
    [SerializeField]
    private GameObject[] missing;

    /// <summary>Header, ingredients and output.</summary>
    [SerializeField]
    private Image[] recipeIcons;

    /// <summary>Recipe item borders.</summary>
    [SerializeField]
    private Image[] recipeBorders;

    /// <summary>Localized material identity and source-quality mapping.</summary>
    private readonly Dictionary<int, int> materialIndex = new Dictionary<int, int>();

    /// <summary>Ingredients of the currently displayed two-input recipe.</summary>
    private readonly int[] ingredients = new int[2];

    /// <summary>Single-unit costs in original order.</summary>
    private readonly long[] prices = new long[2];

    /// <summary>Balances displayed by the current quote.</summary>
    private readonly long[] supplies = new long[2];

    /// <summary>Material in the open bubble.</summary>
    private int inspected;

    /// <summary>Amount required for the selected operation.</summary>
    private long need;

    /// <summary>Selected recipe output.</summary>
    private int output;

    /// <summary>Bind the source links and direct quantity controls.</summary>
    private void BindMaterials()
    {
        for (int i = 0; i < materials.Length; i++)
            materialIndex.Add(materials[i], i);

        routesText[0].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_COMPOSE);
        routesText[1].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_CHANGE);
        routesText[2].text = CommonText.Get(Excel.TEXT_RELIC_ALBUM_TAX);
        routes[0].onClick.AddListener(() => Request(RelicAlbumAction.Recipe, inspected));
        routes[1].onClick.AddListener(() => Request(RelicAlbumAction.Exchange, inspected));
        routes[2].onClick.AddListener(() => Request(RelicAlbumAction.Tax));
        crafting[0].onClick.AddListener(() => quantity.value -= 1);
        crafting[1].onClick.AddListener(() => quantity.value += 1);
        crafting[2].onClick.AddListener(() => quantity.value = 1);
        crafting[3].onClick.AddListener(() => quantity.value += 10);
        crafting[4].onClick.AddListener(() => quantity.value += 100);
        crafting[5].onClick.AddListener(() => quantity.value += 1000);
        crafting[6].onClick.AddListener(SubmitRecipe);
        crafting[7].onClick.AddListener(() => Request(RelicAlbumAction.Cost, ingredients[0]));
        crafting[8].onClick.AddListener(() => Request(RelicAlbumAction.Cost, ingredients[1]));
        quantity.onValueChanged.AddListener(QuantityChanged);
    }

    /// <summary>Show a real item bubble over the tapped ingredient or progression cost.</summary>
    /// <param name="village">Current inventory.</param>
    /// <param name="id">Selected material.</param>
    private void InspectCost(HomeVillageEntity village, int id)
    {
        RectTransform anchor;
        if (layers[7].activeSelf)
        {
            int index = Array.IndexOf(ingredients, id);
            anchor = (RectTransform)crafting[7 + index].transform;
            need = prices[index] * (int)quantity.value;
        }
        else
        {
            int index = Array.IndexOf(items, id);
            anchor = (RectTransform)costs[index].transform;
            var quote = village.QuoteRelic(mode, selected, revision);
            if (!quote.costs.TryGetValue(id, out need))
                return;
        }

        inspected = id;
        int position = materialIndex[id];
        bubbleIcon.sprite = art[id];
        bubbleBorder.sprite = borders[position];
        bubbleLabels[0].text = CommonText.Get(nameKeys[position]);
        bubbleLabels[1].text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_HAVE), village.Count(id));
        bubbleLabels[2].text = CommonText.Get(nameKeys[position] + 1);
        routes[0].gameObject.SetActive(Excel.relicCraftConfig.ContainsKey(id));
        routes[1].gameObject.SetActive(village.TryRelicConversionQuality(id, out _));
        routes[2].gameObject.SetActive(id == 70001);
        int count = 0;
        for (int i = 0; i < routes.Length; i++)
        {
            if (!routes[i].gameObject.activeSelf)
                continue;

            var rect = (RectTransform)routes[i].transform;
            rect.anchoredPosition = new Vector2(227, -26 - 66 * count) * 1.5f;
            separators[i].SetActive(i == 0 && routes[1].gameObject.activeSelf);
            count++;
        }

        for (int i = 0; i < bubbleModes.Length; i++)
            bubbleModes[i].SetActive((i == 0) == (count == 0));

        float height = (count == 0 ? 280 : 360 + 66 * (count - 1)) * 1.5f;
        bubbleModes[1].GetComponent<RectTransform>().sizeDelta = new Vector2(744, height);
        Reveal(8);
        var panel = overlays[8];
        panel.localScale = overlays[2].localScale;
        var target = panel.InverseTransformPoint(anchor.TransformPoint(new Vector2(0, anchor.rect.yMax)));
        float center = Mathf.Clamp(target.x, -156, 156);
        bubble.anchoredPosition = new Vector2(center, target.y + height + 24);
        arrow.anchoredPosition = new Vector2(372 + target.x - center, -height - 8);
    }

    /// <summary>Open the current recipe and show the requested shortage.</summary>
    /// <param name="village">Inventory at the moment the link was used.</param>
    /// <param name="id">Recipe key.</param>
    private void Recipe(HomeVillageEntity village, int id)
    {
        layers[8].SetActive(false);
        output = id;
        quantity.SetValueWithoutNotify(Mathf.Clamp((float)(need - village.Count(id)), 1, 1000));
        RefreshRecipe(village);
        Reveal(7);
    }

    /// <summary>Read authoritative unit costs and material balances after a linked conversion.</summary>
    /// <param name="village">Current state.</param>
    private void RefreshRecipe(HomeVillageEntity village)
    {
        var quote = village.QuoteRelicMaterial(output, 1, revision);
        int position = materialIndex[output];
        recipeIcons[0].sprite = recipeIcons[3].sprite = art[output];
        recipeBorders[0].sprite = recipeBorders[3].sprite = borders[position];
        craftLabels[0].text = CommonText.Get(nameKeys[position]);
        craftLabels[1].text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_HAVE), village.Count(output));
        craftLabels[3].text = CommonText.Get(nameKeys[position] + 1);
        int index = 0;
        foreach (var pair in quote.costs)
        {
            ingredients[index] = pair.Key;
            prices[index] = pair.Value;
            supplies[index] = village.Count(pair.Key);
            recipeIcons[index + 1].sprite = art[pair.Key];
            recipeBorders[index + 1].sprite = borders[materialIndex[pair.Key]];
            ingredientBalances[index].text = string.Format(CommonText.Get(Excel.TEXT_RELIC_ALBUM_STOCK),
                supplies[index]);
            index++;
        }

        QuantityChanged(quantity.value);
    }

    /// <summary>Preview the requested batch without changing the inventory.</summary>
    /// <param name="value">Integral slider value.</param>
    private void QuantityChanged(float value)
    {
        int amount = Mathf.RoundToInt(value);
        bool affordable = true;
        for (int i = 0; i < prices.Length; i++)
        {
            long total = prices[i] * amount;
            bool low = total > supplies[i];
            affordable &= !low;
            string color = low ? "#ff2b2b" : "#4fec18";
            ingredientCosts[i].text = $"<color={color}>{total}/{prices[i]}</color>";
            bool more = low && Excel.relicCraftConfig.ContainsKey(ingredients[i]);
            missing[i * 2].SetActive(more);
            missing[i * 2 + 1].SetActive(more);
        }

        string tint = affordable ? "#4fec18" : "#ff2b2b";
        craftLabels[2].text = $"<color={tint}>+{amount}</color>";
        craftLabels[4].text = $"<color={tint}>{amount}</color>";
        ingredientCosts[2].text = craftLabels[4].text;
    }

    /// <summary>Submit a single revision-checked batch.</summary>
    private void SubmitRecipe()
    {
        Post(new ReqRelicAlbum
        {
            action = RelicAlbumAction.Craft,
            id = output,
            amount = Mathf.RoundToInt(quantity.value),
            revision = revision
        });
    }
}
