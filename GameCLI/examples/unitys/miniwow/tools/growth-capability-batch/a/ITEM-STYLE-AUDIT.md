# Exploration item presentation source audit — release05

This is a development review and staged correction, not independent acceptance. All writes are limited to this agent's tools directory. M owns official source-table edits/export, product integration, native repair, Metadata, compilation and candidate freeze. R owns independent Unity operation and video acceptance.

## Confirmed source and narrow corrections

`research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreUpgradeLevelView.cs`, `RefreshUpgradeCost`: current row UpgradeNeed selects the real item; `UICommonItem.Show` selects its actual item quality; enough inventory is white, insufficient inventory wraps the entire formatted balance/cost ratio in #ff0000. Only the balance uses `UIUtils.FormatNum`; the required amount remains an ordinary integer.

`Zombie/UIBuyStrengthView.cs`, `Refresh` and `OnSecond`: the currency ratio is #4fec18 when sufficient or #ff2b2b when insufficient; its image is CostItemID_Ref.SmallIcon. Recovery minutes alone use #174600. Full/recovery messages resolve the actual configured item name; insufficient currency resolves the actual configured currency name. Its original OnHide removes the timer. Target retains the existing session-owned timer and Widget cancellation/cleanup, with no popup-owned business timer.

`Zombie/UICommonItem.cs`, `Init`: item Quality selects CommonItem's quality controller. Original tbitem rows 83003, 83008, 70008 all have Quality=3; original CommonItem controller page3 selects common_bg_24. Previously authored fixed common_bg_21 was incorrect for all four batch pages. New runtime VM fields read the real item row's QualityFramePath. No redundant numeric Quality column, hardcoded runtime frame3 or new resource/config framework is introduced.

`Zombie/UIUtils.cs`, `FormatNum(double,bool)`: absolute magnitude below10000 is integral; thresholds10000/100000000/1000000000000 choose 万/亿/兆. Magnitude is truncated toward zero to one decimal, retaining the sign and F1's trailing zero. The new narrow ExploreNumberText helper reproduces the default integer consumer used by these two cost labels; it never changes inventory/economy values. It does not implement the unused isInt=false overload. Original language rows Res_wan/Res_yi/Res_zhao provide the localized unit formats.

## Official Excel merge contract

Workbook `config/propHomeBuilding.xlsx`, sheet `HomeBuildingItem`: field names row2, types row3, existing fields A:F. Append **G SmallIconPath:string**, **H QualityFramePath:string**, with English row1 explanations. The current row locations below are evidence only; locate edits by ID.

| ID (current row) | SmallIconPath | QualityFramePath |
| --- | --- | --- |
|70008 (34)|Assets/Data/Widgets/Common/Icons/CommonIcon_small_zuanshi.png|Assets/Data/Widgets/Common/Icons/common_bg_24.png|
|83003 (35)|empty; no current SmallIcon consumer|Assets/Data/Widgets/Common/Icons/common_bg_24.png|
|83008 (33)|empty; no current SmallIcon consumer|Assets/Data/Widgets/Common/Icons/common_bg_24.png|

Retain all existing item fields and rows. The only current SmallIcon consumer is the real horn payment currency70008. The unused rows intentionally remain empty; they must never be silently aliased to a big image. If future consumers need83008, original small_horn is48×48 with cropped48×39 at offset0,4; import that source through the normal pipeline then populate its row. No unused resource import is required now.

Existing common_bg_24 is reused with its GUID. Existing CommonIcon_small_zuanshi.png is48×48 and matches original padded SmallIcon in alpha and composites over black and white. Raw RGBA/PNG hashes differ only invisible RGB under zero alpha. Existing file SHA256: `2d46af41344df5a05f87babb6ccfe6151aea41f900a320522beba1673ee8f24d`. Original `extracted-resources/fairygui/CommonIcon/small_zuanshi.png` is cropped42×47, metadata offset3,1 and original48×48; the separately installed cropped small_zuanshi.png must not be used in this48×48 source slot.

CommonText source workbook: preserve IDs for existing aliases and update their Context; add the three unit aliases through the existing max+1 convention. Formally export and generate; do not edit generated constants.

| Existing/new alias | Required Context | Runtime arguments |
| --- | --- | --- |
|TEXT_EXPLORE_LEVEL_INSUFFICIENT|{0}不足！|real cost item's NameTextID resolved through CommonText|
|TEXT_EXPLORE_HORN_LIMIT|{0}已达上限|real horn item's name|
|TEXT_EXPLORE_HORN_CURRENCY|{0}不足|real payment currency's name|
|TEXT_EXPLORE_HORN_RECOVERY|{0}分钟后，会恢复{1}个{2}|colored minutes, RefreshAmount, real horn name|
|TEXT_EXPLORE_HORN_SUCCESS|已购买{0}个{1}|OnceBuyNum, real horn name|
|TEXT_EXPLORE_HORN_REPLAY|{0}购买已结算，请勿重复领取|real horn name|
|TEXT_EXPLORE_NUMBER_WAN (new)|{0}万|source F1 truncated magnitude|
|TEXT_EXPLORE_NUMBER_YI (new)|{0}亿|source F1 truncated magnitude|
|TEXT_EXPLORE_NUMBER_ZHAO (new)|{0}兆|source F1 truncated magnitude|

Retain the existing `{0}/{1}` cost formats. No code consumer calls a nonexistent CommonText.Get(params) overload; each resolves Get(id), then string.Format.

## Native and Metadata integration order

1. Check every release05 baseSha256 before copying its exact whitelist. The new helper has null baseSha256 and must not overwrite an existing independently edited file. Historical stage trees contain older versions of unrelated shared code; never copy the whole tree.
2. Merge Excel columns/text formats, formally export configurations and regenerate code using the existing CLI pipeline. Verify new generated VM/Config properties before Unity compilation.
3. In exclusive edit mode, call `MiniwowExploreLevelSetup.RepairItemStyles(true)` then `(false)` through the established UnityCLI invocation. This preserves all current geometry, component objects and Metadata references. It renames existing nodes CostBorder→CostFrame, level reward Border→Frame, horn Border→ItemFrame, horn reward Border→Frame; updates their initial frames from formal item rows and horn currency SmallIcon from formal setting/row. Re-running is idempotent. Full Install is also updated for future regeneration but is unnecessary for this narrow repair.
4. Re-run existing `a/bind-metadata.ps1` through its formal dry-run/apply process, including the two UIExploreReward templates and the level/horn roots. Keep the existing generated VM pipeline. No map/root rebuild is necessary.
5. Compile and perform current code/architecture checks. Two current OX010 missing blank lines in RefreshLevelPage/RefreshHornPage are included, copied from current product files so the new60756 gate is preserved.

## Review and independent validation obligations

- Exported item paths and three unit aliases match their official source rows. All configured frame paths resolve real native sprites. Metadata binds CostFrame/ItemFrame/Frame to the existing Image objects; Text supports Unity rich text.
- Enough/insufficient cost labels retain actual denominator and show the correct source colors. Verify minutes color, actual item/currency names, level-cost big icon, horn-cost SmallIcon, and quality3 frame on all four actual pages.
- Number boundary expectations:9999→9999;10000→1.0万;19999→1.9万;99999999→9999.9万;100000000→1.0亿;999999999999→9999.9亿;1000000000000→1.0兆; negative counterparts preserve sign. No overflow at long.MinValue because absolute value is taken after converting to double, as in the source.
- Parent integration must preserve the60756 EventLevel gate, current transaction IDs, timers, cancellation, original layout, motion and resource GUIDs. Popup display performs no reward/debit. Reopen/restart reads committed state, reward overlays do not credit twice; M/R verify these existing flows in the candidate.
- Original source uses UIUtils.Tips for refusals. Target currently keeps its established inline feedback; that carrier difference is explicitly recorded and is not claimed identical. No unproven server red-dot condition is invented. This patch does not alter discovery probabilities, horn economic parameters, battle conditions, save semantics or public framework APIs.
