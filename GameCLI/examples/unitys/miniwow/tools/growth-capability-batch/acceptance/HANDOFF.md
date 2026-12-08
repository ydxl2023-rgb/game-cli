# M → R：本批冻结与独立验收交接

2026-12-07。当前仅准备，未运行共享Unity或用户档；功能、UI/动态、规范均仍 incomplete。以下第1～3步由仍持Unity独占的M执行；M发出明确 `R-exclusive-frozen` 后，R才执行第4步及后续实际验收。

## 1. M完成制作与检查后冻结

先完成本批正式Excel导出、VM/Metadata、A/B原生制作（包含ApplyPurchaseBindings）、场景与资源保存，当前code/architecture、Unity编译和Console检查。恢复原用户档并确保Stopped、不在切换Play、没有活动backup。冻结后暂停M/A/B对候选及共享Unity的写入。

产品目录下使用最新版pwsh.exe，以下候选目录必须是新目录；旧候选保留：

```powershell
Set-Location 'D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow'
$growthManifest = 'client/Library/GameCLI/GrowthCapability/candidate01/manifest.json'
python tools/growth-capability-batch/acceptance/freeze_candidate.py $growthManifest --include tools/growth-capability-batch/a/level-ui-source.json --release-inputs tools/growth-capability-batch/b/release.json
$growthManifestSha = (Get-FileHash -LiteralPath $growthManifest -Algorithm SHA256).Hash.ToLowerInvariant()
```

该薄封装调用现有equipment-purchase/freeze.py，保留全Assets/LocalPackages/Packages/ProjectSettings和源Excel哈希机制，仅补本批正确scope和显式制作输入；base-product-input-manifest.json保留原工具输出。不是另一套业务/配置机制。额外制作输入可重复传`--include <产品相对文件>`；不把后续仍需更新的验收/交付报告纳入冻结。

## 2. 编译独立observer

必须在本候选Unity编译完成之后执行，编译过程不操作Unity或存档。实际核过两个prior的40个程序集引用完全相同，所有引用、源文件及.NET10 Roslyn路径当前存在。脚本保留source-at-compile、引用程序集SHA、候选前后逐文件核对与编译原输出。

```powershell
$growthObserverDir = 'client/Library/GameCLI/GrowthCapability/acceptance/observer-candidate01-r01'
python tools/growth-capability-batch/acceptance/compile_observer.py --base-prior client/Library/GameCLI/EquipmentPurchase/acceptance/base-observer-candidate04-r01/compile.json --purchase-prior client/Library/GameCLI/EquipmentPurchase/acceptance/observer-candidate04-r04/compile.json --output $growthObserverDir --manifest $growthManifest
$growthObserver = Join-Path (Get-Location).Path ($growthObserverDir + '/GrowthIndependentReview.dll')
```

要求exit0、candidateBefore/After无changed且manifest SHA相同。`observer`、`purchase-observer`、`growth-observer`三个runner参数都传该同一个combined DLL。不得使用旧候选编译的DLL代替。

## 3. 现场保护最新namespace并交出租约

不要把历史161600、equipment04、recruit保护目录直接当未来恢复源。现场捕获工具沿现有安全Return/Runtime0/Login/Stop流程；已Stopped时不为备份启动Play，仍枚举完整实际namespace并创建双备份。

```powershell
$growthProtectionDir = 'client/Library/GameCLI/GrowthCapability/20261207-r-candidate01-current-user-protected'
python tools/next-capability-batch/acceptance/protect_current_user.py --capture --output $growthProtectionDir
$growthProtection = $growthProtectionDir + '/protection.json'
```

目录必须未存在；换新目录名保留旧证据。M发给R：明确 `R-exclusive-frozen`，manifest路径/SHA、combined DLL及compile.json、最新protection.json/full-native-namespace-stopped.json/双备份SHA、最终检查原输出、制作/资源清单及已知差异。用户若在交接后继续玩，旧保护失效，必须先捕获其最新状态。

## 4. R的合法链入口

已核合法输入：

```text
client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json
SHA256 b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425
```

对应原origin.json和同run真实收据存在：固定101001..4通关、60756已领、83003×1；铜0、76005零、号角1且已有普通Available。它是旧候选的真实来源输入，不等于本候选六章重跑。

只有R接管后运行：

```powershell
$growthNatural = 'client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json'
python tools/growth-capability-batch/acceptance/run_growth.py --manifest $growthManifest --manifest-sha $growthManifestSha --protection $growthProtection --observer $growthObserver --purchase-observer $growthObserver --growth-observer $growthObserver --input $growthNatural --input-sha b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425 --input-origin 'Unmodified actual60756-claimed source; see sibling checkpoint-origin.json and same sourceRun' --hero 139 --recipe 110104 --execute --unity-lease R-exclusive-frozen
```

两次独立run分别139/110104与125/110101；第二次仅改`--hero 125 --recipe 110101`，继续使用同一原始合法输入和同一本次用户保护。8+6=14不够同档两把16，不能补材料或把两次run称为同档循环。每次runner开始核真实Stopped及完整namespace一致，结束沿现有安全路径恢复同一本次保护并逐值核全namespace。

绿色续跑用第一个当前候选run产出的 `growth-legitimate-first-weapon-complete-natural-preferences.json`，输入SHA实际重算，`run_green.py`使用相同参数结构；脚本强核其candidate-before及origin SHA，不接受其他候选拼接。它正常处理既有普通事件、真实100钻补号角、自然机会和实际201002战斗/税/事件手领，随后覆盖完整探索耗能返回及真实用餐后重复执行。不会删事件、选seed或强制胜利。

## 已准备与仍须实际补验

- run_growth覆盖手动升级/门禁合法输入、铁匠2、原材料与任务手领、两个职业首把、实际柜台时点及完整重启。139run还执行明确detached边界；所有fixture都不冒充自然来源。
- GrowthBoundaryObserver独立固定UTC+8及原100钻/1号角/日10/上限20/3600秒，覆盖旧档从now开始不补历史、成本不足/重放/容量/日界等；没有修改系统时间或live聚合。
- audit_loop按批准的真实事件类型映射核1个产出/事件及stamina、energy；允许的号角恢复必须另核实际持久deadline与UTC ticks，不能笼统忽略库存变化。
- 这些runner不会自动签收整批。医院1→2/52实际服务、拒绝/取消/旧回调、资源释放、1920/2400及安全区真实点击/2160和2340几何、原素材/动态审片与职责规范仍须R在同租约下独立补验。
- 真实录制沿MiniwowBattleVisualCapture；保留raw-manifest后用既有encode_recording.py编码，analyze-video先scan聚合图/索引再inspect疑点。最终恢复要求Stopped/unpaused、完整namespace逐值及哈希一致、无活动backup。
