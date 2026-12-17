# MW-056 连续路线

仅由独占 Unity 的操作者在 miniwow 目录使用。所有实跑由原有 `continuous-01-14/preflight_chain.execute` 保护运行时最新用户档、加载外部观察器和恢复完整命名空间。原始存档和录像留在本机 `client/Library/GameCLI`。只有 `--execute` 允许启动实测。不得在仍有活动备份时续跑。

## 离线清单

`python -X utf8 -B tools/mainline-chapters-27-40/route/plan.py` 重算并比对 [67 个目标](execution.csv) 和 [105 层](floors.csv)。`--write` 仅用于冻结前重新生成这两个 CSV。清单以 R5Main 为原点，正式运行由实际跟踪和待领状态决定顺序，直接领取已满足项。章节开放后另由 `ready` 按导出顺序校验本次终点前的固定场次。

- `BattleEntryEntity.Check` 按正式 Mode=0 行序取上一行，`UIBattleEntry.InvalidateStages` 再按 ExploreArea.BossIDs 过滤已安装的固定场次。103030 后顺次为 104001～104030、105001～105030、106001～106008。68 场均为目标或必要前置。阶段内首个未过关可直达，已通过的关卡不再打。胜利首通按原表分别产 83006×7、83007×7、83101×2，任务只消耗 5、7、2。后续实跑以实际首通到账和区域等级 ID 为准。
- 老档三店 9 级，旅店医院 31 级，村庄 10 级。按实际目标升至 15、51、16 级，建筑费 819000、村庄费 277000，初始 1484196 可余 388196，未预支奖励。15 人在阵、16 人有正血量，6 名工人。R5 继承既有补给及升星，125、127、129 均 24 星。没有为本批预设阵容、成品、养成结果或血量。
- R5 的 4 次历史采集包含 63011，62907 初始进度 0。按 `HomeVillageEntity.RecordManorTask` 仅当次激活后的 Delivery 计数。预检末点有 4 个可用点，尚需 11 次，免费刷新冷却中。按每次刷新最多 6 个点，若不预支未来自然刷新，最多需两次。原 `ManorPrice` 的首次、第二次票价为 1、2。只有指定 `--reserve-after 1` 时，才在预检之后按差额派生隔离副本，原 83028×0 增至 3。执行时核实际库存和时间，无点才刷新，有免费资格优先使用。输出在 `MW056/assisted/<父哈希>/delta.json`，整档逐字段断言仅村庄 items 改动。未耗用的储备不能记为实际费用。
- `FightResolver.CreateGuard` 取 TowerHero 绝对属性及 HeroSkillMap，未再叠星级。105 层 525 名守卫逐行核原表、模型、属性、技能和奖励池，原 Functions 与 Condition 均为空。71、101、145、161、175 层守卫战力合计分别为 81114、121425、317391、261658、398547。101 和 161 较前层降幅超过三成。历史塔队为 127、125、129、132、133。战力值不证明能通关。
- 正常塔段沿用 `activities.Activities._tower` 的实际挑战、跳过、收款验证机制。复用已提交队伍及 `UITower.ContinueClick`，每层取 ReadEconomy 核独立胜利、道具、自动转圣印、钥匙及下一层。71、101、145、161、175 等待完整表现，其余使用游戏内 Skip。每五层写完整断点，145、175 分段退出。失败保留当前层、完整现场，不自动重试。仅已显示的画面可供动态验收。

## 命令和恢复

从产品根目录执行。观察器须在产品重编后按新名称生成，`Plunder` 前缀启用已验证的领地控件定位。每次实跑选未使用的 case。下方预检命令记录实际流程，已有预检不可重复覆盖。

```powershell
python -X utf8 -B tools/manor-resource-system/build.py PlunderMW056A
$driver = 'tools/mainline-chapters-27-40/route/route056.py'
python -X utf8 -B $driver --case MW056-Preflight --execute PlunderMW056ANew --until 63305 --pending-restart
python -X utf8 -B tools/manor-resource-system/build.py PlunderMW056B
$pre = 'client/Library/GameCLI/Continuous/MW056-Preflight/20261217-103648-50be0d43/checkpoints/00009.json'
python -X utf8 -B $driver --resume $pre --reserve-after 1 --until 63825 --case MW056-R1Main --execute PlunderMW056BNew
```

`--resume` 按父链顺序逐次追加该会话的最后完整点，派生过补给则保留原 `--reserve-after` 位置。每次回读 source、restoration、transactions 和所有检查点哈希。仅同一已核实链可接续。旧档唯一无战果的 101002 历史教程集结见[既有核查](../../manor-campaign/independent/BASE.md)，不再派发。新出现的集结未结、已付随机战、塔战、领地派工及待确认交易会阻止普通续跑。按[恢复工具](../../continuous-01-14/recovery.py)的适用条件处理原事务。固定战斗确证失败时先审阅战报、阵亡、部署和装备，未解决原因不得再次集结。

`--branch layouts` 只测尺寸、安全区、章节、地图与塔入口。`--branch gather` 只对真实已激活、尚未达标的当章采集任务派工，完成后保持待领并重启。`--branch tower` 可独立验证可用的塔入口至 `--tower-limit`，默认 175。`--branch all` 以上述顺序串行。分支名须以 `MW056-Side` 开头，隔离分支无任务领取，不可作为主线输入。发生未知事务、失录或工具异常时由原执行器尝试只读取证并执行 finally 清理。先检查 restoration、final-editor、final-console、录制封片、影像与实际收据，再判断后续范围。

R1Main 的隔离输入 SHA256 为 `89ab1a08c82ba7c65de72dba8f8a9b60adaf22c96fc55eaef3bf8f1edddcfd40`。由预检末点派生，仅增加三张 83028。预检使用的观察器 SHA256 为 `adbd7d38e41b9a57e64a97aed86915f4d1a0232ea11f340767835f8a76073f70`，R1Main 为 `0e0144d70bedca81d2b831c8a4a6dc1162484729a119e845f3ef4443bac28653`。两份 source.json 的 driver 指向共享入口 preflight_chain.py，具体路线脚本分别以本机 MW056/preflight-source.py 与 [R1 候选](../candidates/R1.json) 为准。

## 已有证据

[旧 R5Main](../../manor-plunder-cheer/PROGRESS.md) 经第 33 章前五项和完整重启，00283 哈希 `caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9`。本批核 R5、R4、R3 三个会话共 527 份父链记录，再查 R3 原始升星副本与差异文件。更早追溯据[历史复查](../independent/restore/ancestry.txt)。无 R6 支线。

63499 为历史累计。Plunder-R3Main/20261217-070546-b7651ef5 的 00182→00183，真实 203005 胜后 13 项英雄税额合计 384，收款标识 `88318b9a0e654eac9e1704fc99212e75` 在 tax 与 idle 两份收据各出现一次。公款 819719→1493238，增量为 384+673135，tax.collections 11→12。见[第 8 片 6.832～79.3 秒](../../manor-plunder-cheer/independent/media-main-c-R3.md)。[MW-074 隔离用例](../../idle-production/independent/functional/r1.md) 区分仅挂机、仅税和联合领取。不能以既有分账证据替代 63499 本次派发和手领。

预检 `MW056-Preflight/20261217-103648-50be0d43` 用时 119.603 秒。actions.jsonl 有 21 次实际指针派发，其他查询不计。首片 `recordings-000001/clip-000001/window-video/capture.mp4` 的 SHA256 为 `4d948e90701146f508b4b4a6936e010f971e47f6d4aeae40d13be7e603ebdf17`。2579 帧，末 PTS 107.429573，decodeExit 0。下表以实际点击的 UTC 时间匹配 video-timestamps.tsv 最近 PTS，时间点供审片定位，页面呈现与入账须分开判断。

|任务|前往秒|升级秒|领取秒|扣费检查点|领取检查点|金币余额|
|---|---:|---:|---:|---|---|---:|
|63303|11.336467|16.549201|48.292101|00002|00005|1484596|
|63304|54.681401|59.304764|73.591610|00006|00007|1484996|
|63305|81.636314|83.597677|96.752043|00008|00009|1465406|

三店分别扣 19600，奖励 20000、20000、10。63303 待领时 00003→00004 完整重启，对应时间线 28.507～43.457 秒。末点 `d2b607bb4a2a9d1b2d812bb6d6e37a96982f2b125028b5c03a2b96f72ced5340` 有 262 笔任务收据，62907 仍为 0。restoration.json 的 exactNamespace、exactTyped 均为 true，backupActive 为 false，录制 PID 为空。以上为工具与账本复算，不替代独立审片。

## 最终执行差异

上文是初始预算和全量路线。用户在 104020 后改为抽测。R1Sample 仅增加 37 个非目标关的前置标记，不增加奖励。R2 尝试同一 Play 重登时保留了先前的运行实体，该试载未生效。R3 由 cold056.py 在两个目标层前各执行一次受保护的冷加载，分别对应参数 145、175，后段要求前段已恢复且已领到 63817。辅助输入只能改 tower.currentId，加载后必须仍无对应目标层胜利。每段目标直接走现有前往、选队、挑战、结算和手领。没有为非目标塔层生成奖励或胜利。命令记录不提供额外轮次，现有 case 不得覆盖。

离线从产品目录运行 python -B -X utf8 tools/mainline-chapters-27-40/evidence/index.py，再运行同目录 delivery.py 与 battles.py。需要保存在本机的已恢复原始会话。segments.csv 从录制起点至每次跨章、塔层结算或最后检查点划段，跨章领取计入原章。pointers 统计实际派发的受控指针，不含查询、非指针调用和收尾。sessions.csv 另列整段保护及恢复耗时。clips.csv 的 seal 仅表示封片状态，R2 两个会话的画面均已排除。原片下的 video-timestamps.tsv 用于对应事件与真实 PTS。
