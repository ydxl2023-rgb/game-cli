# D03 original PassedBoss condition captions

Original `PlayerProxy.GetConditionDesc(PassedBoss)` reads `TbBattle.Data(condition.Value)`, concatenates localized `SceneName` and `BattleName`, and appends `通关`. The requested fix restores that exact name order. It does not add stage101003 combat or any fourth chapter activity.

## Ready M operations after R returns Unity

1. Run `python -X utf8 <this-directory>/verify_boss_names.py --root <miniwow-root>` before applying. This checks the entire request against the retained original tables, verifies NumID309400–309436 are free, and checks actual worksheet addresses: current highest used column P/16, Q1/Q2/Q3 absent.
2. Run `python -X utf8 <miniwow-root>/tools/multi-party-battle/configure.py <this-directory>/configuration-request.json`. Its already approved `extend_schema` only stages new Q1/Q2/Q3 description/name/int type cells, preserves existing cell values, and records backup/hash/assertion evidence. It does not use openpyxl to write workbooks. All39 new business values, 37 new complete-sentence CommonText rows then use its existing UnityCLI dry-run/write path.
3. Export with the existing `pwsh.exe -File <miniwow-root>/tools/town/export-scene-config.ps1`; preserve/check any actual foreign translations before using the exporter, as required by the existing project convention.
4. Apply `boss-condition-ui.patch`. The UI uses the newly generated integer name pointer, the existing CommonText.Get(int) overload directly. No generated C# is edited by hand; no VM field or Metadata change is needed.
5. Run `python -X utf8 <this-directory>/verify_boss_names.py --root <miniwow-root> --exported --output <evidence.json>`, then current code/architecture/Unity compilation and Console checks.

## Configuration scope

HomeSettlement adds `RequiredBossConditionTextID` at physical columnQ/index17. Levels1/2 set0 because they have no PassedBoss condition; levels3–39 point at37 stable source-backed name records. This fills every existing Boss-conditioned row, including next level4 after a level3 rules fixture succeeds. Numeric IDs309400–309436 are unused in the inspected current propCommonText source. String aliases remain confined to the CommonText language source.

`TEXT_SETTLEMENT_BOSS` ID309158 is retained byte-for-byte as an unused legacy format entry. No format/language-key replacement is requested. New aliases are `TEXT_SETTLEMENT_BOSS_CONDITION_<BossID>` and each Context stores the whole original sentence `SceneName+BattleName+通关`. The UI Boss branch directly calls `CommonText.Get(next.RequiredBossConditionTextID)`; it does not compose localized fragments. Level3 displays `霍尔山3.碎石坡通关`; the level3 page's next level4 displays `霍尔山4.林间岔路通关`.

No existing BattleEntry101003 name mapping is available: the product has only101001/101002 entries, so querying that table would either require unrelated battle rows or fail after upgrading. No hardcoded boss ID/UI special case or fallback is added.

## Tool mechanism and affected exports

Actual UnityCliExcelService.DoSet calls BuildTable, SelectRows and ResolveField. Data rows exclude the selected header and detected type row. ResolveField only accepts a field/column already represented in that header. Therefore a normal `--header-row2 --row2/3 --colQ` write cannot create this schema. The existing approved schema-only extension is the smallest available workflow; no UnityCLI framework extension is introduced.

Expected semantic export changes: HomeSettlementConfig generated class/data gain the one field; CommonTextConfig receives37 new complete-sentence aliases/rows; LanguageConfig/propLanguage gain corresponding extracted Chinese texts. The ordinary exporter may rewrite other generated files deterministically; M must compare hashes/diff and confirm their semantic contents unchanged. Source propTask.xlsx must remain byte-identical to the pre-D03 hash in source-hashes.json; chapter3 remains3→4 only. Generated TaskChapterConfig must continue its already approved boundary values.

`ui-code-policy12.json` has no issues. No Unity call, formal source workbook write, generated asset write, or product implementation beyond the isolated UI patch has been performed by A. R still owns product acceptance, including2→3 fixture names, successful3-level next4 projection, ordinary1→2 UI, and the new candidate.
