# 战役界面与原生素材

路径相对 `examples/unitys/miniwow`。本文件为制作侧证据，实点、运行中画面、录制与结案以独立验收记录为准。

## 原件和复现

- `tools/manor-campaign/ui/decode.py` 复用 `tools/first-battle/fidelity/exact/decode_ui.py`、fairy_catalog、opening.audit_original_ui 和 prepare_map_explorer_assets。读取本机 `client/Library/GameCLI/Continuous/cache106` 中的 ManorWarLevel、Manor、Dungeon 和 newterr_bg_47 原包，结合 `extracted-resources/assets/data/ui/atlas` 的共用包。ManorWarLevel 包 SHA-256 为 `3b39b7aad01170b4f95f03042278924cde26fe6f0cb586a3980f5e68539b05fd`。战斗和结算都在 ManorWarLevel 中。
- `source.json` 保存文件来源、包对象、组件、坐标、控制器、缩放、内嵌标题、过渡关键帧、图集裁片、边框和目标路径。14 个包，74 个组件，262 个 URL，未解析 0。开发复核 4 个 bundle、11 个图片来源哈希均一致，189 条图片路径全部存在。7 个战役奖品与 4 个加成属性来自 500 个关卡的引用。单独配置的 83027 不在关卡奖励中。57 个 HeroGrowth.Portrait 路径均存在。未在研究和提取目录找到以 ManorWar、Campaign 或领地战役命名的实拍，动态证据为反编译客户端、组件控制器及时间轴。
- `labels.py` 复用 prepare_regions 读写 CommonText，21 条动态文案从 18542001 开始。执行读检后由集成人通过 `--apply` 和官方导表接入。入口和章节配置由主工程维护。
- `client/Assets/Editor/MiniwowArenaSetup.Campaign.cs` 沿用 MiniwowArenaSetup 的 Import、Draw、Build、RealmPanel 和 WidgetMetadataPrefabGenerator。Unity 独占者在已停止的编辑器下向 `client/Library/GameCLI/ManorCampaign/ui.request` 先写 `dry-run`，核对同目录 `ui-dry-run.json` 后写 `apply`，回读 `ui-apply.json`。首个 dry-run 曾按道具总表索引 83027 导致空引用，改用关卡奖励引用集后两次结果均为 ok。原生预制在 `Assets/Data/Widgets/Manor`，首版 UIManorCampaign、UIManorCampaignRecord、UIManorCampaignStage 的 Metadata 绑定分别 5/5、5/5、6/6，原始报告见上述目录 `UIManorCampaign*-True.json` 与 `*-False.json`。生成成功不能代表实机可达。

## 参考方法与适配

源码位于 `research/code-study/managed/decompiled/HotUpdate/Zombie`。开发参考沿用 development 的 UISevenDayLogin.Bind / Invalidate，用播放器控件关联状态和意图。在目标 Oathx 包核对 UIWidget.Ref、Unref、SyncFancyView、FancyViewCell.UpdateContent、SyncScrollRect、SyncGroup 的模板与解绑。参考源码漂移检查为 stale，未刷新公共基线。战役采用 UIManorCampaign 共用层，按 CampaignPage 互斥激活八个页面，退出队伍确认和属性总览单独盖在当前页之上。输入交给 ReqManorCampaign 携带页面、版本及真实 ID，由业务方决定是否接受。挂点和素材由编辑器序列化。

| 原方法 | 目标实现与边界 |
| --- | --- |
| UIManorMainView.OnClickWarLevelBtn | 原入口要求本人领地。开放与红点由 UIManor 所在层负责。 |
| UIManorWarLevelMainView.OnShow / OnRenderWarLevel | 依据当前关 MaxWarLevelID 决定展示数量，缺省时当前关加 20，实际限制在表内。优先定位待领取的第一关，否则定位当前关。关卡 1、60、61、101、300、400、499、500 对应显示上限依次为 60、60、105、105、330、420、500、500。状态独立显示待挑战、未解锁、待领奖或已领。Type 只切换标题层，CombatPower、Pop、首个属性及三个实际奖品分别显示。FancyView 复用模板时按业务 ID 发送 Claim 或 Party，首行才通过 TaskGuideTarget.BindKey 关联原 challengeBtn 路径。 |
| UIManorWarLevelPartyView.RefreshView / OnRenderParty / OnClickChallengeBtn | 原三位队伍只显示本地队长，空位点击提示离线限制，不发分享、不补位。退出用原 CommonCheckBox2 二次确认。challengeBtn 独立引导，城市上阵和战役阵容由业务层验证。 |
| UIManorWarLevelAdjustView.SelectTrade / SortHero / OnClickSaveBtn | 原职业筛选、战力排序、五个可点选骨骼、列表选择与取消、全部下阵、按 Column 升序整理、明确保存。复用 UIArenaHero 和 UIFight.FindModel，离开草稿不写城市上阵。 |
| UIManorWarLevelConfirmChallengeView.OnShow / OnSecond / CloseView | 离线保留本人确认和关闭，队友位显示空，不制造同意。超时由系统传入剩余秒数。 |
| UIManorWarBattleView.OnShow / HandleNotification、ManorWarBattleController.OnMonsterDied | 原三路面板单路投影真实队伍，空路显示原缺员状态。ManorCampaignPlayback 使用实际报告、六种 Room 地图、真实角色及 BattleNumberPresenter。首路 mask 按 ManorWarBattleCom.in 在 3 秒内由 -88 移至 735，1.5 秒起淡出 0.5 秒。倍率、跳过、结束分别发送到系统，关闭清理播放和回调。 |
| UIManorWarBattleEndView.OnShow、UIManorWarLevelReportView.OnRenderReport | 按原四层胜败画面、本人头像、个人击杀与目标显示，空记录走原提示。战报列表附带关卡和击杀明细，回放带真实记录 ID，显示玩家当前昵称和本地主角头像，未记录历史昵称与头像。 |
| ManorWarProxy.GetLevelAwardRequest、UIRewardView.OnShow | 仅显示成功提交的关卡奖励，回读同关正式配表，关闭不再提交。独立于主线手领和秘境物品。 |

## 预检修正

初次开发预检 ToolA 从历史隔离链进入 62811。`client/Library/GameCLI/Continuous/Campaign-ToolA/20261217-042608-a0c43a7a/actions.jsonl` 显示第 562 帧击中 Challenge，所属 UIManorCampaignStage 身份 1。终态包含组队页按钮但无手指，1060006 超时。检查 FancyViewCell.UpdateContent 的 Unref、SyncClick.UnSync 的 RemoveAllListeners 和 TaskGuideTarget.BindKey，发现复用同一身份时观察者可能丢失。主工程在同键刷新时恢复监听，不取消已显示的手指。预检并非正式验收。

原 `hero_head_01` 是头像遮罩，默认头像改取工程 UIArena.avatarPaths 首个本地头像。离线资料未恢复历史头像或昵称。战斗、组队和战报的个人身份不拟造队友。

`UIView.Initialize/OnShow` 会播放已注册的 in 过渡。按 `CommonCheckBox2.in` 恢复离队窗体回弹、4/24 秒后按钮弹入和 5/24 秒后正文淡入。按 `RewardPage.in → RewardPanel.in` 及目标 UIHero.AnimateResult/BackOut 恢复横幅扩展、底板淡入和标题回弹。标题透明度采用目标英雄页现行插值。奖励条目按 UIRewardView.ResizeList 用 148 的间隔、0.8 缩放居中。未在 UIRewardView.OnRenderItem 发现主动播放 RewardItem.in，不把组件内存在的过渡当成已实际播放。离开页面或关闭时停止动画。

## 当前检查边界

原版多人通知、互换、付费分享、协助和实际在线排行榜不在本地单人实现中。视觉上保留相应空位。通用确认和奖励组件的入场动画按下述依据制作，实机仍须独立审片。无实录的原动作时序不能据此签逐帧一致。对战后任务、红点、回放无副作用、离开和重新登录的结论以主链收据和原始录像为准。
