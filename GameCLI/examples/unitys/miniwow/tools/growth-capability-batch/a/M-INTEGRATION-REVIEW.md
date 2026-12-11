# M 共享集成增量：开发方源码复核

2026-12-07。由开发者A对M共享改动做只读review，**不属于独立验收**；A也实现了Explore部分，因此R的功能、UI/动态与规范验收仍须独立执行。没有操作Unity、运行候选、写client/config或碰存档。

## 发现与处理

|编号|级别|触发、依据与影响|处理要求/当前状态|
|---|---|---|---|
|M-A-01|P1|原UIExploreMapView.OnShow:274以Feature.EventLevel控制ExploreLevelBtn可见；原tbfeatureunlock[1028]唯一条件ChapterTask60756。首版新增地图按钮与A UpgradeLevel都缺此门槛，因此101004已获83003但60756未手领时可提前打开/升级。仅代表任务派发的CapabilityRequiredTaskID不能替代业务开放。|已退M。随后只读看到ExploreLevel.RequiredTaskID三行均60756、map新增ExploreLevelVisible、OnLevelOpen和UpgradeLevel均在原村庄receipts核实门槛。源代码缺口已修；正式Metadata/实际前后门槛点击仍由M/R核验，不据源码倒签运行通过。|
|M-A-02|P2规范|新增UIBattleEntry.InvalidateExploreLevel(int,bool)初为自定义void，if(!vm)直接return；不属于Unity/事件/继承固定void。与development-rules“自定义操作提前返回采用有意义bool结果”不符。|已退M，随后只读确认InvalidateExploreLevel与这次实际修改的BattleRandomMapCellView.Show均已改bool，补返回与returns，未改变VM字段或时序；不要求批量改无关历史页面。|
|M-A-03|P2资源清理|P1修复新增ExploreLevelVisible父层后，MiniwowGrowthBattleSetup初只向既有ExploreMapEntrance clip追加当前binding。首版该作者已写过MapVisible/ExploreLevelClick的CanvasGroup.alpha track；新版本删除原节点、改为MapVisible/ExploreLevelVisible后，旧track未移除。|已退M。M已补原生GetCurveBindings过滤明确旧path并SetEditorCurve(null)，保留原map其他动画；Native尚待统一重apply与Metadata生成。只读实际旧asset在26318/59285行仍有旧path，符合未apply状态，不能在本记录提前称资产已清理或运行通过。|

非阻断简化建议：BattleEntrySystem.RefreshExplorers已经捕获saved快照，随后CaptureMapHeroes又复制整档。该方法每0.1秒调用，复用同一saved即可减少无意义复制，并让等级/角色投影明确来自同一输入。不是要求增加缓存字段。

## 未发现新增缺陷的核对点

- `TaskCollectionEntity.DispatchCapabilities`用正式TaskSetting中列表，沿已有Dispatch去重；要求真正IsClaimed前置。TaskSystem只在恢复/新手领奖后发放定义并Save，不给材料、不增制造/交易次数。旧任务状态恢复经过已有Restore验证，奖励仍经Claim→村庄原唯一收据，不另建side-task账本。
- GetTrackedTask仅在当前章节无待领奖/活动任务时显示这批代表活动项；已完成side reward沿现有规则优先。TaskSetting只列60757/60860/60861/60862/60758，未改变章数组或打开第7章。未来正式章节接入不得重新Dispatch同ID；这是后继配置输入，不是本批章节签收。
- `HomeVillageExploreGrowth`三个wrapper只在真实规则接受时Commit；不暴露state可变集合，不在UI层扣费，不建立第二钱包/保存层。Horn clock先NeedsHornUpdate再Snapshot；购买/等级重复拒绝均不把候选提交。
- 原地图resources确实仅83008；UIExploreMapView.OnRenderResList取tbglobal上限，OnClickResList开BuyStrengthPage。目标沿MapMotion_ResList/MapResource*控件和真实库存，未添加第二资源列表或赠送号角。
- 原ExploreLevelBtn在右上(577,159)、117×114；anim原alpha0，0.5416667秒起用Ease5、0.2916667秒淡入。M复用已接受BuildClip并合并到原MapEntrance，不另写Runtime tween时钟。
- 原MapCell普通n30与绿色n31都位于(66,64)，sourceSize22×187、实际size22×166；目标在相同动画RectTransform上换原expl_icon_42_1/42_2，图标为原expl_icon_45/45_1。新增source.Quality只选表现，不创建/重抽事件。
- 201002的原MonsterShow=91096、Transform=[65.82,1.3]；201001为90001、[58.95,1.3]。目标使用真实鱼人Skeleton，沿原普通preview的正确1.3像素换算并仅加(65.82−58.95)×1.5的Y偏移；两实际SkeletonDataAsset.scale均0.01。父层、描边、PMA材料和标题前后层关系继续沿最新已验收预览机制。资源真实播放/视口仍由R审片。
- 201002继续原map_11；30092..30098与30085..30091分别是相同原皮肤，M用现有Alias把monsterModels、nativeMesh位置/缩放/旋转/层/精英标记、文字/脚/BUFF挂点三组映射一起补齐。91096只用于入口，不冒充战斗怪组或额外第六波。
- BattleRandomEntranceView只更新原预览及真实费用/事件手领奖说明。正式201002文案为40钻/1000金币，与原tbadventurerandomevent[2].Reward完全一致；未把RewardPreview当未知怪物材料Drop。
- 新字段均为private序列化表现引用或VM Binding；任务和经济规则仍在Entity，System不缓存VM、不直接引用另一个具体System。Map/preview使用既有父Widget的意图与清理链，没有新增资源加载或取消代次框架。

## 依据范围

读取了M的MECHANISMS.md、所列增量源码/调用方，以及原UIExploreMapView、UIBossEntranceView、Feature/tbfeatureunlock、原MapCell/ExploreMapPage组件、tbadventurerandomevent[1/2]和当前正式TaskSetting/任务/事件/物品/战斗输入。骨架scale只读原生asset文本，没有写YAML。代码、配置与艺术状态的对应关系可静态解释；没有据此宣称Unity射线、动画时点、自然获材、战斗胜负或原档恢复已通过。
