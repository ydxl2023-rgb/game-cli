# ItemTier source proposal — not applied

Only offline proposal files in this directory changed. The frozen 062 input, source tables, C# product, prefab and mechanism document remain untouched.

Actual source: `UICommonEquipment.Refresh` formats `cfgHeroEquip.Tier*10` through language key `Common_Lv="{0}级"`. Current five product Recipe.Level and original Tier are each 1, so current VM's numeric `10` is correct in this narrow scope. This does not establish Level=Tier for other recipes; no Tier column is proposed for the current fix.

`ItemTier` Common item `oyj41geiuwn` has no root pivot. Background is Common image `shop_title_1`, item `zp4obk34j2`; existing Unity `Assets/Data/Widgets/Common/Icons/shop_title_1.png` is byte-identical to original packed PNG (original has no padding difference). Exact source/installed SHA and GUID metadata are in `source-structure.json`.

Parent CommonEquipment scale .5 combined with 1.5 canvas is .75. From final equipment visual origin439.5/88.5, source tierLabel(-2,-1) gives top-left438/87.75. Source background69×42 gives51.75×31.5; source text69×37 gives51.75×27.75. Source font22 must retain inherited .75 scale (visual16.5) rather than rounding the font and shifting boundaries.

If R requires this U1 fix, formally dry-run/generate `UIBlacksmithHero.proposed.json`. It introduces only EquipmentTierGroup and its original background; existing EquipmentTier VM binding stays. Bind background to the already installed source Sprite, then use the native fragment below to preserve .75 root scale and source22 font. Add one stable CommonText row from CommonText.proposed.json (30644 is a proposal; M must check collisions) and change the existing row projection to `string.Format(CommonText.Get(Config.Excel.TEXT_BLACKSMITH_EQUIPMENT_LEVEL), recipe.Level*10)`. No new VM binding or gameplay dependency.

Suggested native authoring, after formal generation:

```csharp
var tierGroup = (RectTransform)rowNodes["EquipmentTierGroup"];
tierGroup.anchorMin = tierGroup.anchorMax = new Vector2(0, 1);
tierGroup.pivot = new Vector2(0, 1);
tierGroup.anchoredPosition = new Vector2(-1.5f, .75f);
tierGroup.sizeDelta = new Vector2(69, 42);
tierGroup.localScale = Vector3.one * .75f;
var tierText = rowNodes["EquipmentTier"].GetComponent<Text>();
var tierRect = tierText.rectTransform;
tierRect.anchorMin = tierRect.anchorMax = new Vector2(0, 1);
tierRect.pivot = new Vector2(0, 1);
tierRect.anchoredPosition = Vector2.zero;
tierRect.sizeDelta = new Vector2(69, 37);
tierRect.localScale = Vector3.one;
tierText.fontSize = 22;
tierText.fontStyle = FontStyle.Bold;
tierText.alignment = TextAnchor.MiddleCenter;
tierText.horizontalOverflow = HorizontalWrapMode.Wrap;
tierText.verticalOverflow = VerticalWrapMode.Truncate;
tierText.resizeTextForBestFit = false;
tierText.color = new Color32(114, 70, 22, 255);
// Native Outline effectColor=(255,210,89), effectDistance=(2,-2), scaled by parent .75.
// Background fills group69x42 at sibling0 and uses exact installed shop_title_1 Sprite.
```

M/R decides necessity from real owned equipment screenshots and source inspection. The proposal does not claim a product fix or acceptance pass.
