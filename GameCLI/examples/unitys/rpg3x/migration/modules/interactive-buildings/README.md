# Additional Home interactive buildings

The requested well, gryphon_1286 and pavilion join the existing attackable building flow. No dedicated building menus or new gameplay interaction are introduced.

| ID | Buildings child | Members |
|---|---|---|
| 99998 | wellrim | wellrim_822, wellrim_884, wellroof_1018, bucket_841, bucket_1070 |
| 99997 | gryphon_1286 | Original single model |
| 99996 | pavilion_building-60019-6ee9c9e9301a0aa97d23 | Original single model |

The well is one logical building owning five original renderers. Nearby barrel, chest, grass and gryphon_995 remain decoration. Object names, world transforms, meshes, materials and colliders are unchanged. Six logical building roots now live under HomeWorldGeometry/Buildings.

Append three rows to config/propBuilding.xlsx, preserving the original rows. Match current buildings: MaxHp 1000, Defense 10, CampId 1, WorldId 1. Export through the existing e2cs and compare all six source/runtime records. No schema or runtime C# changes.

HomeDisplayWorld.PrepareBuildings combines child renderer bounds and installs BuildingShape. HomeWorld uses existing BuildingActor initialization. MasterEntity.GetOrCreateBuilding initializes new IDs at full health and retains saved HP for old IDs. DataBaseService persists authoritative HP through existing world_buildings checkpoint transactions.

Evidence: runs/20261210-interactive-buildings. Scene authoring validates unchanged world matrices, renderer bounds, collider bounds and six configuration paths. Navigation remains unchanged because no obstacle moved. Runtime acceptance targets melee, ranged impacts, death ordering, shell preservation and SQL/RPC save/relogin per new building. One-shot authoring and test scripts are archived outside Assets after verification.

## Result — self-tested

All three runtime cases PASS ALL: six configured building actors, friendly stationary actor without a crowd agent, initial HP1000, real melee and ranged AI damage outside the footprint, arrow impacts, health-before-death ordering, AI stops attacking destroyed buildings, unchanged navigation and transforms, RPC checkpoint save, LocalServer restart and restored zero HP/material override. Each case uses an isolated test profile; production player saves are untouched. The well destruction image confirms consistent whole-building darkening. Console zero errors. Code/architecture passed; independent source review found no blocking issue. Source workbook/rendered preview inspected and six rows match runtime export. No Player build. Temporary scripts removed via AssetDatabase.
