# MW-049 秘境原生界面与动态资料

2026-12-17，路径相对 Miniwow。本文记录开发侧复核，整体验收及其轮次单独记录。

## 证据和处理

- 原客户端位于 `research/code-study/managed/decompiled/HotUpdate/Zombie`。对照 `UIManorDungeonMainView` 的 InitGrids、CreatePlayer、CheckValidMovableGrid、OnMovingTriggerEvent 和 OpenExit，以及 `UIManorDungeonMapGrid` 的格子刷新逻辑。按玩家所在格和节点状态显示可走格、已探索格、工人和动画。移动用 0.25 秒线性插值，换层遮罩用 1.75 秒二次缓入缓出，在中点切换地图。参考 `UIManorDungeonDeployView.RefreshHeroes/OnDragHeroEnd` 处理选人、编队和拖动，参考 `UIBattleDataStatisticView` 展示战报统计。
- `ui/decode.py` 读取 `client/Library/GameCLI/Continuous/cache106` 中的 manordungeon、manor、dungeon 原始 bundle 及两张 newterr_bg_2 背景，还读取 `extracted-resources/assets/data/ui/atlas` 的共用资源。复用工程内 decode_ui、fairy_catalog 和动态图集解析器。实际文件名、SHA-256、对象编号、组件树、URL 映射、裁片边框、动画帧矩形与偏移见 `ui/source.json`。本地 cache 可由脚本重建。核对 16 个源文件散列，全部一致。清单含 14 个包、111 个组件、448 个 URL 映射、376 个目标图片，另按 tbhero.HeadIcon 引用 57 张工程内已有的原头像。
- 原片段间隔 66 毫秒。BoxIdle、BoxOut、SpringIdle、SpringOut、TrapIdle、TrapOut 分别有 1、12、6、13、1、13 帧。实际 `Assets/Data/Widgets/ManorDungeon/Frames` 有 46 张帧图。另使用原角色骨骼、资源提示、转场和三路战斗遮罩。未找到秘境实录，动态依据为原客户端和原包时间数据。
- `research/config-study/tables` 中的 tbglobal、tbmanorworkers、tbmanorfunction、tbmysticrealmresource、tbitem 提供消耗提示和图标引用，tblanguage 提供帮助、故事及记录用语。`ui/labels.py` 通过工程配置工具维护 CommonText。旧帮助中的 12 难度、每步 1 点及 GameplayTips.n8 的重复移动免费说法，按本批批准规则改为 100 难度、每次移动消耗 3 点。

## 原生实现与检查边界

沿用 development 的 UISevenDayLogin.Bind、Invalidate 分工和本工程 UIWidget、SyncScrollRect、VList 模式。UI 订阅按钮并渲染快照，ReqManorExplore 携带页面、控件、索引和版本交给 ManorSystem。预制体生成复用 MiniwowArenaSetup 的 Draw、Import、Build 和 WidgetMetadataPrefabGenerator，生成器位于 `client/Assets/Editor/MiniwowArenaSetup.Mystic*.cs`。未修改共享源码漂移基线。

清单 pages 为原包页名映射，实际产物位于 `client/Assets/Data/Widgets/ManorDungeon`，包括 Start、SelectStage、Main、Dialogs 四个界面和 Stage、Preview、Worker、Item、Dismiss 五个列表模板，均带 UIManorDungeon 前缀。Dialogs 共用一个部件呈现 22 个面板，包含 Manor 的决策、触发及招募，GroupBattle 的战斗结束，Dungeon 的战斗统计，另复用通用帮助与确认框。原包未找到独立的 SelectMode 和 SweepOverview 页面。主入口及难度按钮使用原引导键，继续探索按钮与开始按钮同键互斥。

## 补充路径

- `ManorProxy.WorkerRecruitRequest` 与 `UIManorWorkerFireView.RefreshView/OnRenderWorker` 在人口不足时先确认，随后按战力、品质、实例号升序列出已拥有的工人。FireList 使用 ManorWorkerFirePage、ManorWorkerFireCom 和 ManorWorkerBondCardCom。详情复用招募信息页的只读展示。已派遣者先显示 ManorRecallPage 及剩余秒数。根据 `ManorProxy.RequestReleaseWorker/ReleaseWorker` 在最终遣散前展示储备经验返还数额。单机版由业务层在最终确认时校验秘境与领地两个版本号并一并处理召回、遣散、返还，取消后仍保留原派遣。原作的锁定字段在已有 ManorWorkerState 中不存在。
- `UIManorDungeonSweepView.HandleNotification` 在工人页关闭后调 UIUtils.ShowRewards。SweepResult 使用 Common/RewardPage，展示 run.items。关闭页只请求原退出或结束操作，避免重复派发。
- `UIManorDungeonDeployView.SortHero` 以 Column 降序排英雄，空位排最后。核对全部 57 名英雄，FightModelConfig 的 Column 和 tbhero 一致。原一键布阵调用服务器 RequestMysticRealmOneKeyDeploy，本地按战力顺序轮流填三队。根据 `UIManorDungeonBattleEndView`，MVP 按每队战力最高者展示，同战力取首位。立绘用 BodyIcon，队伍单人头像和战报统计用 HeadIcon。

## 开发检查

ManorResource/check-1797475693292-Manor.json 开发静态检查通过。生成和静态检查不计入自然流程、辅助流程或独立整体验收。未在此处宣称真实点击、引导切换、骨骼大小、遮挡、战斗时序与原始画面逐帧一致。面板切换采用单层显示，返回时重新投影原面板。

## 最终候选

R2 按原件控制器处理布阵半透明选中状态、卡面锚点及头像缩放，守卫显示实际费用，结算恢复三队次序。R3 取消已拥有工人的锁定遮罩，修复动态说明的中心位置，恢复移动经验提示及首访触发时序，费用不足与编队不合法按来源区分反馈。技能与战报仍走现有战斗底座。原生编辑器生成记录在 client/Library/GameCLI/MysticRealm 的 ui-dry-run.json 与 ui-apply.json。各轮视觉结果见 independent/MEDIA-R1.md、MEDIA-R2.md、MEDIA-R3.md。
