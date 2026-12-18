# Home attackable buildings

Status: self-tested (2026-12-10).

The first configured target is the existing inn at `HomeWorldGeometry/Buildings/inn_building-60017-a9475773f2cb3492caff`. The original geometry, transform and baked blocking remain in place. `config/propBuilding.xlsx` defines stable ID 100001, world 1, camp 1, initial HP 1000 and defense 10; these are tuning defaults for this slice, not imported legacy balance.

`MasterEntity` owns `BuildingEntity`. `HomeWorld` assembles saved health and scene-derived bounds into `WorldBuildingConfigure`; `BuildingActor` is pure Battle data without a navigation agent. Monster AI measures distance against the footprint and approaches reachable outside cells. Projectile sweeps use a fixed-point planar AABB and area effects measure against the footprint.

Authoritative damage emits Health then Death. `BuildingShape` consumes commands against the existing model using material property blocks. Damage darkens the model and destruction darkens it further. There is no new rubble model. Destroyed buildings remain blocked and are excluded from live targets.

World checkpoints include all buildings, including zero HP. Database migration 7 adds `world_buildings`; saving uses the existing world transaction and RPC. Login reconstructs entities and restores dead building presentation.

Validation evidence is under `runs/20261210-buildings`. Runtime acceptance must cover actual melee and ranged attacks, outside-footprint positions, unchanged transforms/blocking, one death command, save through RPC, LocalServer disposal/recreation, Home reload and cleanup. Temporary Editor probes are archived after use.

Not included: repairs, upgrades, production, building placement, rewards, rubble assets, automatic registration of every scene prop, multi-world persistence redesign, Player build validation.

Geometry contract: collision and attack range use the planar XZ footprint. Projectile sweeps do not implement flying over a building roof. Approach candidates cover the complete skill range, remain outside the footprint and must be reachable; squared distances avoid repeated fixed-point square roots.

Reopen defect found during runtime acceptance: migration 7 was added but EnsureStorage still rejected schema versions above 6. Updated its supported-version gate to 7. A successful first login/write alone does not validate a migration; acceptance must close the database and open it again.

Final acceptance: Unity compilation passed, final Play Mode probe PASS ALL, console errors 0. Melee 21001 and archer 25001 actually reduced inn HP while remaining outside its footprint. Health preceded the unique Death command; AI stopped targeting it. Original position/rotation/scale and navigation blocking were unchanged. RPC committed zero HP, direct database reopen succeeded, a recreated LocalServer restored zero HP and the darkened shell after real Login button interaction. Temporary test actors were isolated so disabled test crowds did not obstruct the archer. Earlier raw runs retain the raycast timing and schema-gate failures for traceability; `unity-result.txt` is the final successful run.

`building-effect-results.txt` covers nearest edge/corner, targeted and untargeted swept arrows, misses, HP0 filtering and AOE reaching a footprint whose center is outside range. Existing effect regression and SQL rollback checks passed. Formal code and architecture reports passed; existing nonblocking null/preprocessor review findings are retained. No Player build was performed. Runtime probe source is archived as `BuildingProbe.cs` and removed from Assets using AssetDatabase.

Additional storage verification: `storage-tests/results.txt` runs the actual DataBaseService and local RPC path; schema7 second-open login, schema6 upgrade/reopen, unsigned random state, exact fixed raw time, event receipts, living monsters, authorization and transaction rollback all PASS. The supported schema ceiling is checked against the latest migration.

## Tent and forge expansion (2026-12-10)

Configuration adds the existing tent (100000) and forge base (99999), with 1000 HP, defense 10 and player camp 1. The IDs are below the original inn ID 100001 so they do not take IDs allocated to monsters by the preceding inn version. No new actor/render/storage implementation or geometry change is needed. Evidence is in runs/20261210-building-expansion; runtime checks isolate each building from the others using a fresh test profile.

Both tent and forge runtime probes PASS ALL: three buildings registered, melee and ranged attacks reduce HP outside the footprint, fatal health/death order, target exclusion after death, unchanged geometry/blocking, RPC save, LocalServer restart and restored zero HP/material override. Final console errors 0. Camera captures may be occluded by neighboring trees; the material override is verified directly by the probe. No production C# changes or Player build were needed for this configuration extension.

## Home 战损修复

当建筑生命值归零时，HomeDisplayWorld 根据 Death 命令显示独立的修复按钮，包含从存档还原的建筑。按钮复用 UIFacilityRepair 外观，点击后经 HomeWorld 和 BattleThread 输入队列交给 HomeVirtualWorld.RepairBuilding。逻辑仅接受己方已毁建筑，同一栋建筑同时只能施工一次。点击后复用首次解锁的施工动画，按钮上的绿色扇形表示剩余时间。工期读取 propFacility 的 RepairDuration，没有独立修复模型的建筑使用 ID 最小的修复设施配置，当前为 3 秒。战斗逻辑按固定帧计时，到期恢复最大生命，移除死亡标记并更新进攻目标。战损施工中退出，重登后需重新点击修复。Health 命令恢复外观并移除按钮，事件版本触发原有 SaveWorld 检查点。修复免费，不需要靠近，不改变首次解锁任务、奖励或 NPC 进度。

回归时在独立存档验证水井死亡、点击修复、重复请求、重新被毁、与火堆同时修复、进攻目标恢复及重登血量。测试记录见 runs/20261214-rebuild/result.txt。
