## 章节场景编辑（当前工作流）

Assets/Scenes/Levels/Chapter001.unity 为暮色森林十关共用的场景。Rpg3x → MapGen 选择章节 1，点“02 晚钟河谷 · 晚钟镇”定位。可在 Buildings、Trees、Decorations 下移动、旋转、复制或删除登记过的模型。保留根节点和 Ground、Walls 的变换。墙线、道路与河流在 config/levels/Chapter001.json 中定义。运行时沿用 HomeDisplayWorld 的 SceneManager.additive 加载方式，借用 Home 相机和角色，返村卸载章节。

打开 MapGen 的“显示点位”后，青色为出生点或营地入口，红色为刷怪点。SpawnPoints/Start 为首关出生点，01 为第一营地入口，02 至 10 为后续入口。MonsterPoints 按关卡编号分组。保留点位层级和名称，只移动位置。Ctrl+S 保存场景，再点“保存场景、烘焙寻路并导出整章”。导出读取场景中模型的实际中心和缩放，沿用 0.5 单位栅格与原有半径规则，校验路线后更新地面、城墙和 Route.bytes。不要用原始 JSON 再覆盖场景。以下旧版本说明作为历史记录。

# 关卡远征与章节地图

## 操作

- 先执行 [章节地图制作](../../../../../../skills/oathx/rpg3x-level-map/SKILL.md)，使用 [规划图](Chapter001-spawns.svg) 对照 [第一章源数据](../../../config/levels/Chapter001.json)。
- 在 Unity 的 Rpg3x → MapGen 选择章节，点击重新生成，再预览整章或单关。可切换点位显示，查看入口附近的模型和站位。原 LevelRoom 菜单转到同一工具。
- “校验并导出整章”重新读取磁盘源文件，通过寻路、模型、角色和任务检查后写入 Assets/Data/Levels/Chapter001/Route.bytes。版本 4 同时生成 Landscape.png 和 Ramparts.asset。地表从矢量轮廓混合，独立城墙按线段拉伸。配置 thumbnail 时要同时发布原始设计图 Overview.png，保留所有对应 meta。第一章已移除旧分关地图和房间模板。地貌和刷怪点固定，植被与守卫选型使用章节种子。

## 玩法

- 点击 Home 底栏「探索」，在地图下方选择随行英雄，再点地图上的地名直接出发。第 1 关使用章节出生点，其余使用各关 entry。跨关继续前进时保留队伍当前位置。
- 标有当前任务或已具备远征资格时，可从小镇任意位置出发。正式远征仍校验驿站解锁、旅店补给、队伍和主线。未具备资格、队伍人数不足、超前选关时进入试炼。试炼可单人连续挑战至章节末关，手动返村，不保存远征进度，不发主线奖励。
- 关卡内按住空白地面拖动浮动摇杆，轻点地面寻路。英雄、怪物入战显示血条，脱战隐藏。正式远征清场后存档成功，试炼清场后直接进入下一片区域的挑战。原地显示「已通」和下一关名称，自动部署怪物，可点击「前往」接近下一组或自行移动。末关结束后仍可采集，点击「返村」退出。探索地图仅标记已保存的正式进度。沿用同一个 LevelWorld、场景、队伍和寻路网格。中途返村只上报已经打通的当前任务，领取其配置奖励。后续剧情与补货任务不会因探索提前发奖，接到任务时仍需再打目标关。单关战斗中途离开不保存怪物残血。
- SQL 第 45 版为 master_chapters 添加 route_seed。cur_level 是下一关编号，超过末关代表通关。每次清场通过 TaskOperation.LevelClear 校验任务、驿站、队伍、地图种子、敌人数和顺序。种子变化时沿用已领取的剧情进度。旧存档中的章节数据保持原值。局部战果沿用本地客户端上报，未实现服务端战斗重演。

## 第一章 · 暮色森林

128 × 128 Unity 单位，格长 0.5，256 × 256 格。四片区域通过道路衔接，灰水桥是唯一过河通道。每次只部署当前关敌人。运行时按附近的 32 单位分区显示环境物件。边界外的地面延展只供相机显示。

| 关卡 | 区域 | 地点 | 普通怪 | 特殊怪 |
|---|---|---|---|---|
| 1 | 晚钟河谷 | 麦田南门 | 5 | — |
| 2 | 晚钟河谷 | 晚钟镇 | 5 | — |
| 3 | 鸦栖林地 | 老松锯木场 | 5 | — |
| 4 | 鸦栖林地 | 鸦栖哨塔 | 5 | — |
| 5 | 灰水东岸 | 灰水桥 | 5 | 精英 |
| 6 | 灰水东岸 | 东渡货栈 | 5 | — |
| 7 | 灰水东岸 | 霍恩金矿 | 5 | — |
| 8 | 灰水东岸 | 赤炉工坊 | 5 | — |
| 9 | 黑棘高地 | 断旗营地 | 5 | — |
| 10 | 黑棘高地 | 黑棘堡 | 6 | 首领 |

## 地貌与城墙验收

LevelLandscape 在编辑器中合并道路线段的距离场并柔化交界。LevelWallMesh 沿 14 段设计线拉伸生成一套带墙脚和压顶的独立几何，场景中的塔楼单独保留。第一章原先 46 个短墙实例共 5,520 个三角面，现为一个 MeshRenderer、一个子网格和 700 个三角面。统计仅含墙身，未测帧率。整章合并后墙身按一个包围盒裁剪。地表贴图增加了显存占用，关卡加载时无需再遍历地格烘焙颜色。记录见 runs/20261225-level-landscape。

## 参考

小骑士 UIDungeonDetailView 与 UIDungeonSelectHeroView 提供敌情和编队功能参考。Home 复用 UIHome.CreateNpcVisit、商铺羊皮纸、邮件按钮和头像资源。导航使用 MapData.CreateGrid 和 PathfinderService，表现通过 LevelDisplayWorld 处理。

## 连续章节自测

从 rpg3x 目录运行 `python -X utf8 ../../../skills/oathx/rpg3x-level-map/scripts/check_route.py 1`。逐个比对点位和等级标记，检查 10 个入口与 53 个目标的连通性，临时排除桥面后验证终点不可达。

编辑器隔离存档回归覆盖旧档迁移、选队、出发、撤退、同场景换关、次关返村、重读 SQL、第三关续关、通关和重复发奖检查。测试脚本强制清空敌人生命，仅验证流程。实机画面和记录位于 runs/20261225-region-map。

## 历史版本记录（旧村外遭遇战，已由 LevelWorld 替代）


参考 prebattle-reference/early-task-plan.md 的 60111。当前版本把首战落在 Home 村外，没有单独的霍尔山地图与选关页。任务 59012 → 62004 → 59013 → 59015 → 59016 → 62005。任务按钮通过原 TaskSystem.OnAction、HomeWorld.GuideTask 导航到狮鹫。点击出征后使用现有设施按钮预制选择队员。白字为留守，深色文字为出战。已使用炸鱼的任务回执作为补给条件，不再扣库存。

狮鹫驿站采用 UnlockFacility。村长靠近后点圆形按钮或任务栏解锁，消耗 5 金币并自动领取 10 金币奖励。驯兽师到岗后吹响狮鹫哨，招募快枪托比，随后在驿站打开出征编队。旧存档如已交费但尚未领取，直接领任务奖励，不重复扣费。

### 配置与职责

- propTask 的 Expedition 使用 facilityId、supplyTaskId、partySize、groupId。当前选择五名已部署的健康英雄，主角另计。配置表中一波三名敌人。出战名单使用英雄实例 ID。
- HomeVirtualWorld 在可达的村外出生点生成临时敌人，与普通村庄敌友关系分开。固定帧更新后检查主角死亡和剩余敌人数。出征角色回到原位附近，恢复出发时的生命和法力。村内时间继续，未同行英雄留守。临时战斗不进入入侵存档，中途退出需重新出征。
- HomeDisplayWorld 复用设施按钮呈现编队和撤退。HomeWorld 只在胜利后通过 TaskInteractRequested 报告。DataBaseService.InteractTask 沿用原任务事务，校验顺序、补给、设施、出发位置、唯一队员及敌人数，发放 10 金币。当前本地模式信任客户端战果，不含服务端战斗重演。

### 验收

tools/facility-repair/ExpeditionProbe.cs 使用上阶段 combat-seed.sqlite3 副本。临时导入 Assets/Editor，Edit Mode 写 Library/ExpeditionProbe.request 为 setup，App 进入 Play 后写 verify。测试拒绝零击杀和重复成员，验证替换队员、抵达、撤退、注入主角生命为零、真实击杀、奖励幂等和重登。结果与截图在 runs/20261214-expedition。测试结束后通过 AssetDatabase 删除临时探针。未执行 Player 构建。

## 晚钟镇与帧耗时

沿用 development 的 GamePlugin.Update 和 Shutdown 生命周期，调试版使用独立 Canvas，每半秒统计真实帧间隔，F8 切换。MAX 表示该采样窗口的最长单帧。沿用 RedPoint 的非交互文字方式。章节 v4 已烘焙接触阴影，静态物件关闭实时投影。晚钟镇保留两栋旅店与一间商铺。重新导出后全部 53 个刷怪点可达，章节种子和关卡定义保持不变。runs/20261225-town-fps 的截图及采样来自隔离场景中加载的第二关地图，不包含战斗、输入与 Home 后台负载。
