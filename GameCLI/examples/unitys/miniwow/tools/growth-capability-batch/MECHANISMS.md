# 探索成长、建筑升级与绿武：本批机制

当前记录为开发与集成事实，不是独立验收结论。仅 MW-032 / MW-033；无 Git 提交、推送或发布。

## 基线与保护

开工 HEAD 为 b5c532a9，复用新手六人招募纠正、柜台购买与副本税金交付。用户原有 DEVELOPMENT-WORKFLOW、FOUNDATION-COMPLETION-PLAN 两文件改动及两个未跟踪规划文件保留。数据库开工两项 planned，定义 check 无 missing/changed/dangling；032 已纠正手动升级定义，validate/sync/check 保留状态与证据。实际开工后只将本两项改为 in_progress。

独立工程路径明确为 examples/unitys/miniwow/client；本任务没有从 Studio 项目发起 Unity 写入。原身份文件原样保留。首次 Play 前使用既有 protect_current_user.py 现场保护完整 namespace，7 项、双备份校验通过；本次保护目录是 client/Library/GameCLI/GrowthCapability/20261207-161600-current-user-protected，不得用历史保护源替换它。测试与最终恢复由当前运行的保护收据确定。

## 原作输入、动作与提交到目标机制

原代码根为 research/code-study/managed/decompiled/HotUpdate/Zombie，原表根为 research/config-study/tables。

| 原方法与状态/提交 | 目标沿用及必要差异 |
|---|---|
| UIExploreUpgradeLevelView 读取当前 UpgradeNeed；LevelProxy.RequestAdventureRandomEventLevelUp 发送 areaId，返回 current/next 配置 ID 与 dropList；UIExploreUpgradeLevelTipsView 显示品质变化与实际奖励 | ExploreEntity.ReadLevel / UpgradeLevel 消费正式 ExploreLevel；HomeVillageExploreGrowth 复用唯一 Snapshot/Commit，当前成本、下一行 Reward 与原配置 ID 同事务。不是英雄经验或探索经验。UI/VM/Metadata 及 UISystem 加载/取消仍为框架所有。详 A/MECHANISMS。 |
| tbadventurerandomeventlevel 1/2/3，区域1原等级1/2/3，当前行各需83003×1；权重100/0、20/80、蓝100 | 完整读取三行和真实 next，产品 AllowUpgrade 仅开放1→2；等级2显示原下级3但明确本阶段未开放，不伪称原最高等级2。第一次进入2获得原70008×50。 |
| LevelProxy 采集通知与 ExploreSystem 原移动/执行/离开；原采集执行毫秒来自 tbglobal | 复用现有 ExploreDispatchRules、HomeExploreDispatchRuntime、Actor 与地图表现。Executing 完成同一村庄候选中扣能、计数、产出、发现。保留原首次采药的独立已批准适配。世界出口、返程和预约召回的真实到达门槛不被计时替代。 |
| LevelProxy.OnAdventureRandomEventCreateNotice 只接服务端事件列表，UIExploreMapView.CreateRandomBossCom 按 defId、quality、status 选择图标/点击领取或入口 | 沿已有 randomEvents 字典和 eventId/defId 区分。等级升级不重抽已有普通事件；事件只在实际完成机会产生并持久，未处理实例阻止再次发现。品质权重不代表绿色保底。 |
| 原 UIExploreMapView.resources 仅83008；OnRenderResList 显示库存/上限，OnClickResList 打开 BuyStrengthPage；LevelProxy 请求原购买 ACK | 复用原 MapMotion_ResList、资源值和原点击区；补原号角页及单一村庄购买事务，真实100钻→1号角、每日10、上限20、每3600秒恢复1。购买有持久 request receipt；原奖励页只表现已提交结果。 |
| BuildingProxy.UpgradeBuilding、原 UIBuildingPanel、UIShopUpgradeView；tbbuildinglevel 两座真实1→2 | 集合 BuildingEntity 读取条件和源行，PassedBoss 直接读取唯一 state.passedStages。HomeVillageEntity.UpgradeBuilding 校验页面原等级、条件、费用、零耗时，再同次 Commit；不另建通关集合或计时框架。医院本级服务仍消费 PricePercent / CutSeconds / Goods。 |
| 原铁匠2级 NormalFormula 保留110001..5并追加110101..5；UICommonEquipment.Refresh 按 Tier×10显示；真实交易资格消费职业/本人钱包 | 源 BlacksmithRecipe.Level 表示首次开放建筑级，Tier 表示装备阶，Quality/Slot/Trade 各按原参数。无英雄10级门槛，不创造随机词缀。60861/60862按实际 forged/sold 的 Tier/Quality/Slot 三元组发布绝对观察。 |
| 原 tbbattle[201002]：原 map_11、正常组10014、精英组20014、五波规则/原范围；MonsterShow91096用于入口 | 继续 FightRuleSnapshot 首次集结冻结、既有 v3 解算与战报、场次收据、真实回村、交税和事件手领奖链。30092..30098按原属性/Gold/动作及相同原皮肤建立身份映射；91096鱼人只用于入口。没有从 RewardPreview 猜 Drop。 |
| 原装备预约、召回/适用税、Point_60002、飞币0.5秒成交、2秒动作及2+4反馈 | 保留 equipment-purchase 最新已验收链，新增绿装只补真实图标/品质框/属性显示，不改上述时钟、账本或取消所有权。 |
| 原任务60757、60860、60861、60862、60758的真实配置/条件/奖励 | 全Task源已包含定义。现 TaskSetting 声明五项代表任务及60756手领奖前置，复用 TaskCollection.Dispatch 和原奖励收据；不打开第7章、不加入Guild4任务或修改原章数组。原60758没有品质参数，实际绿色副本以 def2 / stage201002、战报及收据另验，不加任务ID特判。 |

## 人工明确批准的缺失原服规则

本次会话明确批准三项，不能扩大推断为其他规则授权：

1. 真实探索事件完成且无未处理副本时产生一次发现机会，再依当前探索等级的原品质权重选择普通/绿色；结果持久化，不重抽、不保底绿色、不增加搜索。
2. 持续采药完成77001×1、钓鱼77011×1、采矿76001×1；首次采药已有适配不变。原 tbadventureyield 的111/166/218属离线收益预览，不当每次掉落；不增加76005或未知副本 Drop。
3. 号角购买日界采用北京时间00:00（配置UTC偏移+8）；旧档首次接入从当前时刻起算恢复，不补历史号角。价格、次数、容量、3600秒及恢复数量均来自原表。

原先已批准的本地战斗、金币均分/税金和旧报告兼容规则继续沿用，完整界限仍以 dungeon-tax-batch / equipment-purchase 原交付为准。

## 合法来源与参数边界

R现场只读当前用户实际档为第五章，未通101004、无83003/76005；不声称用户已自然获得升级道具。原合法六章自然检查点字节、来源和SHA由 R 的 PREPARATION 文档定位；该输入实际101004首通收据与83003×1可对应，但铜为0、号角1且有普通未处理事件。

代表任务60860奖励76005×8，首把实际制造后手领60861奖励×6；14不足同档两把所需16。两职业首把各使用独立、相同来源的合法检查点正常升级、领奖和制造验证，不冒称同档连造两把或全部兽爪持续来源。铜缺口可从现已支持6011真实购买（每铜10金币）或本批实际采矿获得。号角不足沿原100钻补给，不删除既有普通事件、不重置挑随机种子、不改初始化库存。

## 框架与工具实际核对

源码漂移检查仍为 stale，559 索引文件、196 变化，未刷新全局哈希。涉及方法和当前目标重载逐项核对；本次相关差异与清理细节由 A/B 机制记录及独立 R 源审记录维护，不能把本批阅读称为全库审计。

参考 CommonText.Get 支持格式参数，目标 Miniwow 实际只有单参 Get；新 UI 已修为现有 string.Format(CommonText.Get(id), values)。UISystem.OpenWidget 的显式回调、loadingMap 的关闭后旧加载抑制、类型数组 CloseWidget 和已加载 Widget 查询沿目标重载，不增加页面代次/VM缓存。新列表使用已有 SyncGroup/SyncScrollRect，正式 CLI 生成 Metadata，没有手写生成代码或 YAML。

Excel 值通过 UnityCLI 逐条 dry-run/apply，原始收据在 Library/GameCLI/GrowthCapability/configuration。已实测安装版CLI缺新工作表/表头写入能力；仅三行 e2cs schema/首主键槽由工作簿工具建立，业务值仍逐条 CLI 写。CLI insert 对空新表会覆盖类型行、set 不支持整行 JSON，失败保留并修复本批新表类型行/唯一重试重复行。标量 bool 的正式 e2cs 读取沿 TryParseNumber，CLI 写文本 true 不等于布尔真，故正式源统一1/0并由本批保真校验覆盖；不手改生成结果。

本机仅.NET10，既有.NET8工具按历史相同 DOTNET_ROLL_FORWARD=Major 运行；CodeVerify与Architecture共用构建目录，须串行执行。UnityCLI默认5秒会把domain reload误作超时，沿既有 UNITYCLI_REQUEST_TIMEOUT_SECONDS=60/180。工具失败与产品失败分别保留。

当前 code/architecture 首检通过，但后续 B 集成后仍须在最终候选复跑。Unity compile返回已请求/结束不自动证明无编译错误，须另外采同版本Console；首次实际错误和修复记录保留于 Library。最终签收、原始视频/业务/恢复证据由独立 R 报告决定。

## 原生集成与原 UI 增量复核

实际客户端已完成原铁匠升级结果页/配方单元、两份精确原粒子、二级 WeaponStore2 的17个原变换、十配方购买反馈和绿色地图/预览模型映射。正式六个铁匠 Metadata 为24/6/16/17/4/1项，地图新增门禁显隐后为28项。原生制作失败与逐次修复保留于 Library/GameCLI/GrowthCapability/native-*、author-*；不是以成功 compile 响应覆盖失败记录。

作者曾错误假设铁匠已有根 Widget、医院共享表现组件在根，实际沿 UISystem 的原 GetComponent/AddComponent 契约挂载同一个 UIBlacksmith，并从 UIHomeHospital.presentation 序列化引用取得医院 owner。BuildingTitle 采用唯一绑定名，嵌套条目 Title 不改；升级单元根恢复231×235.5，作者重入只移除自己旧模板，避免重复名称。

原探索页物品品质已核 tbitem 和 UICommonItem controller：83003/83008/70008均原品质3，正式 HomeBuildingItem.QualityFramePath 指向既有 common_bg_24。号角费用使用70008实际 SmallIcon，复用48×48原padding图，不拿big_zuanshi充当SmallIcon；未消费的另两项 SmallIcon 不伪填。原库存足/不足颜色、恢复分钟颜色和实际物品名按原页面恢复。ExploreNumberText只处理本批显示所需原 FormatNum 整数消费者，未改经济数值或宣称支持未调用重载。候选03的拒绝仍为inline，独立MEDIA-02未予通过；候选04因此恢复下述原Tips条过程，不能将历史说明当作已批准差异。

铁匠升级 GoldLabel 从原组件二进制核出142×48、背景/金币/文字分区和足/不足gear颜色FFF5E4/FD2B2B。窄原生修复只保存铁匠页，复用原small_gold的48×48/trim和hub_bg_2的原scale9，不重做医院；运行时颜色沿既有UpgradeCost绑定，不新增余额状态。

六条探索文案变化触发了既有语言保持校验，M逐条记录before/after与来源至m/language-changes.json，再正式导出通过；未放宽验证器。完整导出及本批原表成本/品质/权重/五波/怪物/门禁/三物品框校验通过。当前整项目code198文件与architecture249文件/11系统通过，九条人工review说明见m/CODE-REVIEW.md；最终冻结与独立验收结果另记，不据这些开发检查提前done。

## 候选04必要UI修复

原`UIUtils.Tips`创建`Common/TipsBarCom`、Top+499，`UITipsBar.SetContent`实际播放内部`TipsBar.in`，完成后关闭；不是外层另一条1.75秒动画。直接读取原common_fui得到内部约2秒：前0.125秒入场，1.70833337～2.00000006秒淡出和上移，ease5。素材为原`common_title_25_1`九宫格，不另绘图片。正式动画CLI输入保留四条原运动/alpha曲线；离线Hermite数学核对只证明转换数值，不替代真实动画验收。

目标沿现Widget/VM/Metadata新增`TransientFeedback`，由仅持有Animator的`GrowthFeedbackMotion`播放、完成隐藏、OnDisable停用。五个既有页挂原提示条：探索升级、号角、铁匠升级、医院升级，以及仅Forge动作且材料不足的铁匠确认页。原`UIForgeView.OnClickForgeBtn`逐项核FormulaCost不足即Tips；不会借此改销售或其他历史反馈。阶段限制说明/生产成功文案继续使用既有Feedback。原独立全局组件在目标通过当前Widget持有非交互Top Canvas子对象，复用现页面释放；没有新增全局UI/绑定/资源加载框架、经济状态、定时回调或业务提交。重复提示重播当前纯表现，关页/Return随owner停用，均须R实际核查。精确来源、资源哈希和制作步骤见`feedback-repair/HANDOFF.md`及manifest。

原`UIBuildingPanel.conditionTxt`是278×32、字号22、默认字体，`StartGame`明确默认FangZhengLanTing。旧目标以标题字体及417×48截断长条件，C03数据正确而可见红字缺失。候选04恢复默认字体及名义33字号，使用UGUI原生best-fit在现有预留区域内显示完整名称，避免遮住原Go控制；原生TextGenerator测得本条件一行28像素。此适配记录在`m/condition-layout-source.json`，只有R真实截图/颜色/几何和射线复验后才解除MEDIA-03，不能以测量或正确字符串提前签收。

## 候选05运行时适配修复

C04独立实跑发现探索两页的Tips实际宽0、竖列，铁匠active提示Canvas未保持503。原`UIManager.SetAdaptiveCom`在真实显示阶段按Screen/UIContentScaler设置尺寸，再`SetLayer`；目标`UISystem.CreateWidget`只处理Widget根的父节点/offset，`BindWidget`排序也只处理Widget根Canvas，不为自定义子Canvas提供原适配/排序契约。不能以prefab Stretch和初始属性代替运行时证据，也没有依据声称框架递归重写全部子Canvas。

`GrowthFeedbackMotion.Play`因此在实际激活后恢复本组件Stretch，沿已有SafeAreaLayout的`TransformPoint/InverseTransformPoint`把实际rootCanvas viewport映射到当前parent坐标，再启动原动画、设置实际active Top+499。只新增原生Canvas序列化引用，没有计时业务、全局UI注册或生命周期镜像。原四曲线、VM和经济全部不变；inactive Canvas属性不作为已渲染层级证据。

相同零尺寸父根风险下，`GrowthPopupBackdrop.Capture`把既有snapshot和原shade明确映射到实际viewport；新增shade序列化引用由原生作者绑定。仍由现Widget持有截图、临时RT、父页Canvas/Raycaster借用和清理，未修改共享UISystem/场景。R必须核真实screen bounds、可见遮罩、静态像素和释放，不能只检查RT为720宽、alpha0.8或资产引用存在。来源与补丁见`feedback-repair/runtime-fit-fix/HANDOFF.md`，失败与修复证据保留在DEFECTS及R索引。

## 候选06截图方向适配

05实际几何/生命周期通过后，原生画面确认仅截图背景上下倒置。当前WindowsEditor为Direct3D11、graphicsUVStartsAtTop=true，UV仍默认[0,0,1,1]。原UIManager使用Camera.Render→RT，目标为已渲染backbuffer的ScreenCaptureIntoRenderTexture；目标RawImage.OnPopulateMesh直接按uvRect取样，不能照抄原FGUI路径而忽略目标图形API方向。实际URP Blitter/RenderingUtils提供了同一UV原点约定。

06仅在`GrowthPopupBackdrop.CaptureFrame`提交截图时，按该API标志使用[0,1,1,-1]或标准[0,0,1,1]，不改变plain Blit、RT字节/尺寸/释放、原黑层/曲线/父页可见性，也不改全局RawImage或相机渲染的粒子表面。原/目标方法、实际GPU证据和研究时05源码哈希在`m/backdrop-uv-source.json`；06冻结时独立方向复验仍待，最终签收单独由R及独立媒体报告记录。

## C07号角条原机制复核

原UIBuyStrengthView.Refresh用库存/Limit显示数量；原StaminaBar背景与Fill均473×24。目标UGUI Slider.UpdateVisuals只驱动锚点，不清固定sizeDelta，因此真实4/20曾显示120%宽与双高。现制作器在赋fillRect前将Fill尺寸/位置偏移归零，现有预制通过正式UnityCLI只改同两属性；逐节点/引用检查及meta字节保护。未改业务数量、配置、VM、Tips或生命周期。来源和哈希见m/horn-fill-source.json；独立复验以当前候选记录为准。
