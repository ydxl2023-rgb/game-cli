# 圣印塔界面与资源

## 复现

在 Miniwow 目录运行 `python tools/tower-system/ui/decode.py`，读取原包与项目原先解出的公共资源。脚本需要 UnityPy、现有原包缓存 `client/Library/GameCLI/Continuous/cache106` 和 `extracted-resources`。输出 `source.json` 收录 PlayMode、Dungeon、两张地图的原始 bundle 文件名、SHA-256、对象 pathID，组件树、控制器、覆盖值、Gear、动画和图集位置。临时图集位于 `client/Library/GameCLI/TowerSource`。复用已有 FairyGUI 解析器，给 `movie_clips` 加可选路径以读取原 Dungeon 动画，旧调用仍读其原包。

由唯一 Unity 操作者在停止状态、完成表和战斗资源导入及脚本编译后，依次向 `client/Library/GameCLI/TowerSystem/ui.request` 写入单行 `dry-run` 和 `apply`，每次核对同目录 `ui-<模式>.json` 的成功状态与新时间后再进行下一步。生成入口为 `Assets/Editor/MiniwowArenaSetup.Tower.cs`，复用试炼页已有的原生裁图、九宫格和组件转换器。仅定位试炼第二项接入塔入口，保留已有竞技场页。Unity 编辑器通过 WidgetMetadataPrefabGenerator 绑定原生预制，报告为 `UIArena-{True,False}.json`、`UITower-{True,False}.json`。日常只读核验可运行 `python tools/tower-system/ui/check.py`，读取 Unity 实际输出并更新 `coverage.json` 与 `images.csv`。图片数量包含共用旧图。校验范围包括图集引用、物品和敌方资源覆盖、预制本地对象引用、引导目标及绑定数量。该检查无法证明真实射线、动态或业务流程已通过。

## 原方法与转换

参考路径为 `research/code-study/managed/decompiled/HotUpdate/Zombie`，映射落在 `Assets/Scripts/Systems/Tower/UI/UITower.cs` 和 `VM/VMTower.cs`。使用 UIWidget 的 Bind、Send、VM 点击与 SyncScrollRect，复用已有 UIArenaHero 和 HeroCard。核对过开发参考 UIShopProductCell 的 Unref 生命周期、目标 UIWidget、UISystem 和 MetadataSyncFactory 的实际签名。开发参考漂移检查存在变动，未刷新基线。

| 原版入口或消费 | 本地界面 |
|---|---|
| UIPlayModeView.OnClickDungeon | 锁定保留试炼第二项。开放后显示原 PlayBanner、钥匙、入口，发起 ReqTowerOpen 并关闭试炼 |
| UIDungeonMainView、UIDungeonMainCom | 四个可复用楼层，按已通关、当前、下一层投影。敌我 15 个原骨骼位，32 处 Anim_Fire 使用 16 帧及原始间隔。显示已过层、守军战力、首通、预览与下一奖励 |
| UIDungeonDetailView.OnShow | 原版 levelBtn 和下一奖励图区域重合，保留同一点击区。原表 Reward 为空，详情显示守军和 RewardPreview，不合成额外固定奖励 |
| UIDungeonKeyView、UIDungeonSweepView.OnShow / OnNumChanged / OnClickSureBtn | 读背包余额、已购和恢复时点。扫荡显示已过层，数量最小显示 1，保留舍入，加减和滑条重新算价。确认时余额不足弹提示，取消不发扫荡请求 |
| UIDungeonSelectHeroView、DungeonProxy | 已解锁且战斗资源就绪的英雄，职业过滤、撤换、按战力快捷上阵、按 Column 排序。出战随挑战请求一起提交，不把选人草稿写入存档 |
| UIDungeonBattleView、DungeonBattleController | 复用战斗播放组件。原 jumpBtn 延迟开放，跳过走 Finish。原 SetDungeonBattleTimeScale 为空、Get 返回 false，未添加塔内切速或退出按钮 |
| UIDungeonResultView、UIBattleDataStatisticView | 结果按实际收据显示，保留战报供伤害、承伤、治疗切换，支持继续、调整、返回。登塔时移动英雄并切换楼层、遮罩与云层 |
| UICommonItem、RewardPage | 物品品质框、阶位、数量，按入库结果合并显示扫荡奖励。居中区域供滚动，点下方空白关闭 |

## 实际引导挂点

主城共用 `Main/MainPage/Tabs/2`。试炼复用 `PlayMode/PlayModePage/list/1/enterBtn`。下表各路径前缀为 `Dungeon/`，对应真实 Button 上的 TaskGuideTarget。

| 引导 | 试炼之后 |
|---|---|
| 1035001～1035005 | DungeonMainPage/challengeBtn → DungeonSelectHeroPage/quickBtn → DungeonSelectHeroPage/startBtn |
| 1035006～1035009 | DungeonMainPage/challengeBtn → DungeonSelectHeroPage/startBtn |
| 1054001～1054004 | DungeonMainPage/sweepBtn → DungeonSweepPage/sureBtn |

## 差异和核验边界

原包动效、反编译时序和角色骨骼提供动态依据。本次检索未找到单独可对应塔操作的原版实机影片，不能声称逐帧一致。原 BlurBlackBG 用黑色半透明遮罩，模型归一尺寸、升层和过场使用 Unity 时间插值，需结合实拍复核。原活动基金入口无活动响应时隐藏，排行仅提示，未接线上排行、活动红点或通用物品详情弹窗。UI 只展示和提交，奖励、时钟和任务以系统入库记录为准。真实流程、分辨率与恢复结论查同批独立验收台账。

## 守军模型追溯

`python tools/tower-system/ui/models.py` 对照本批战斗导入清单、本地 v106 bundle 和原表 tbhero。按 UIDungeonMainView.RefreshSelfSpines 和 RefreshEnemySpines 的 FightModel[0] 与 Model[0]，从 57 组原预制根对象向下核 Spine.SkeletonAnimation 对 SkeletonData 的引用。57 组 `_v` 与战斗根共用同一骨骼数据，见 `models.json` 的原 prefab、pathID、SHA-256 和 Unity 路径。英雄 157 两个根下的原骨骼子物体缩放不同，其余 56 组一致。原 LoadSpine 使用视口与 0.6 系数，本地投影按骨骼边界归一，不能凭资源相同认定屏幕尺寸一致。

## 本批原生生成回读

331 张图的 Unity 路径、GUID 和 SHA-256 见 `images.csv`。最终生成的 10 页塔预制有 43/43 个绑定，含塔入口的试炼预制有 66/66 个绑定，二者无未解析的本地对象引用。已按序列化 ID 数组逐项比对 1,717 个物品、各 57 个头像、立绘、模型及 16 帧火焰的 GUID 和顺序，共有 47 条物品图标路径。六个新增引导键均唯一。实际预制 SHA-256、序列化数量和路径见 `coverage.json`，若重建预制需同步重新执行回读。
