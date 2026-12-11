# 严格还原修订依据

本轮用户明确要求以参考视频04:00–05:10的实际画面为验收标准，Game View 采用720×1600，战斗设计画布1080×2400。该要求覆盖旧的1080×1920展示约定。

已运行 development/index_sources.py，返回 stale。漂移分布于无关业务、第三方目录，以及框架Coroutine/Entity/Widget生成器。当前改造沿用目标工程 UIWidget、UISystem 实际装载/关闭契约，未刷新整个参考工程的基线。UIWidget绑定、Metadata生成和AddComponent/Spine/粒子模块重载均读取目标源码或编辑器实际调用确认。

原客户端 BattleScene.Action、BattleCharacterEntity.Attack 按播放表分别安排动作、施法粒子、命中粒子、弹道和属性更新。原 tbheroskill1290101 为瞬影连击，CD3、InitCD0、Play2002901，施放后本回合连击率提升25%。本地 v2 伤害总额及胜负基线保留，加入独立零伤害技能动作后接原普攻。原服连击概率和随机战报缺失，不能把本地动作次序冒称原服战报。

原包完整资源不存在，用户已明确要求继续。恢复ef_yx_1_attack/attack_hit的原粒子、层级、材质参数与贴图，恢复e_chuansongmen_1十四层粒子。针对缺失的凯施法/普攻、枪击和霍尔连斩，以原表时间点和视频连续帧重建粒子预制。重建过程保留原资源来源与逐帧差异记录，不因素材缺失自动豁免画面缺陷。

原生ParticleSystem type-tree导入先实测round-trip。必须补当前Unity的serializedVersion，且初始化Burst模板后再覆写，避免曲线标量被旧版本迁移归零。编辑器保存原生prefab，未拼接Unity YAML。

原 BuildingGameMode.gatherCameraFocusZoomIn=(30.45072,91.77188,65.66465,145)，HomeScene沿用现有设施镜头归属，按Utility.CameraToFocus的同等地面焦点变换还原。离开后复位玩家跟随与原zoom。集结粒子使用独立透明相机，不渲染其他场景。

当前仍在开发验证。旧round5 passed只代表当时功能及较宽的布局验收，不能作为本轮严格视觉通过证据。

本地v2战报与参考原服战报的行动数量不同，本轮增加逐路ActionGap展示间隔以校准首次首领出现顺序，记录为本地时间适配。技能动画时长和原表HitTimes保持原值。普通阵容从10001组的原怪物选择，按视频三路区分。技能补入后仍验证三路剩余65/58/44和弱队0/0/44，未用UI显示数值替代实际结果。

后续验收须实际重新运行经济、旧档和场次回调用例。新增NameTextID/TradeType/SkillSelf来自原表；GUI增加可见的新关标记，依真实passedStages显隐。指引沿用TaskSystem的TaskGuideRequested→GuideFinger序列，必须从实际TaskClick触发观察，不用画一只静态手冒充引导。

原 UIExploreMapView.InitLevelMap 取 tbbattlearea.Name 与 RewardPreview；源表 AreaID1 为新生平原、预览为宁神花/美味小鱼/铜锭。原 BuildingGameMode.PlayEntranceEffect 先 skill_start 后 skill 循环，传送门父节点为 mageNpc。本地 UI 沿用相同动画顺序与原 npc_mage 骨骼，仅在9:20叠层挂点上适配坐标。
explore_map_0 的 MeshFilter 引向同一 rm_12.fbx 中多个子网格，恢复时按原 GameObject 名选择 Object003/004/005，不能将 FBX 容器最后一份 Object009 作为三层共同网格。同名文件导出加 asset_id 后缀避免覆盖。_BaseMap 材质沿用原UV重复，原场景静态烘焙为下景带；未使用参考视频截图作为素材。
GroupBattleCom 的 fight_bg_23 为抽屉侧遮罩，不是全战场暗角。开发自录发现误用后撤回，按参考边缘照明重建独立透明渐变 LaneVignette.png；来源明确为本地重建。
common_title_14 为原结算金色卷轴，common_title_10 的箭头样式不符已替换。英雄结果使用当场对应 Spine 模型，头像目录继续供小队槽使用。素材恢复和渲染目标均在释放前解除 Camera.targetTexture 引用。

原 UIGroupBattleMainView.OnInitialize 的 detailBtn切换 ShowHeroDetail，Show 时自动展开并在4秒后收起；本地沿用同等展示生命周期，当前健康值来自本路已消费的战报状态，不能提前显示未来结算。原GatherTradeButton的expl_bg_64/65分别用于未占用/占用职业格，本地按实际冻结英雄职业选择。
第四轮独立功能全部通过，仍退回署名/推荐图标、Boss爆点飞石、结果肖像/职业底色三项。修订只调对应呈现：BossImpact/Finish白星2.6、白芯1.9、飞石32，命中时间、金弧、伤害及预警/结束间隔不动；结果Spine呈现高度290，职业格依原64/65按人数选图；AreaDescNPC正文署名按原语言配置展示。
