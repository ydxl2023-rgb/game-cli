# 最终独立职责与原作风格审查

C07（dce61a68450a2c68904eedc6bcfee838793d6b87982c792a8a5b5937082033a0）规范分项通过。R只改验收工具和报告，未改产品；当前code200份、architecture251份/11系统通过，451个报告source条目重新哈希无差异，9项静态review均人工解释，正式编译及最终实际Play Console0。证据见FINAL-STATIC-EVIDENCE.json。

审查范围是具体机制、实际方法与本轮差异，不是全库逐行审计。共享规范、AUTHOR-STYLE及development相关章节已读；源码漂移stale559/196仍保留，相关结论已修订，没有直接刷新基线。

|方法/职责|独立结论|
|---|---|
|ExploreLevelRules/号角规则与村庄事务|当前UpgradeNeed/库存手动升级；detached Snapshot Applied才Commit；expectedCurrentId/持久收据服务真实重复安全，不存探索经验或第二套经济状态。号角UTC+8/初次now为用户明确差异。|
|ExploreDispatchRules/Runtime/System|真实移动到达→执行deadline→同一事务能量/计数/配置产出→返回；原路线payload身份拒绝过期回调。XCoroutine句柄和HomeSession事件成对安装卸载，不镜像框架active/request代次。|
|BuildingEntity/HomeVillageEntity|集合实例与原passedStages/GuildLevel真值复用，原配置成本/服务由唯一事务提交。expectedLevel拒绝旧请求；非零工期拒绝本批未实现计时。医院本级3%效果真实52/4秒已验。|
|装备/交易/任务|按recipe Tier/Quality/Slot统计已有集合，不另存业务计数；Tier1×10仅显示。预约/柜台提交/召回/钱包/税金原机制保持，两职业合法第一把独立证明，不将14爪说成同档16爪。|
|GrowthPopupBackdrop/奖励入场|原FGUI Stage camera RT/plainBlit/NTexture对应目标现有UGUI Overlay完帧Backbuffer/RT/RawImage，必要差异有来源。页面拥有单一capture/surface/ready/borrowed消费者，finally恢复临时RT/RenderTexture.active，Close/OnDisable/Destroy幂等释放。真实五pending与Return通过。|
|RawImage/URP实际源码与C06|RawImage.OnPopulateMesh按uvRect直接采样；URP按graphicsUVStartsAtTop转换渲染方向。仅在实际截图提交设置现有snapshot UV，无新增状态/渲染框架，原0.8 shade与720宽静态像素机制保留。|
|GrowthFeedbackMotion/正式制作|原TipsBar两秒曲线、既有VM反馈、私有序列化layer/shade/Animator；实际rootCanvas坐标映射后修正503排序。页面所有权代替原全局提示载体是本批必要局部差异，没有全局队列或经济回调；实际五页/关闭已验。|
|C07 Slider与作者方法|Unity Slider.UpdateVisuals只驱动anchors，原固定delta造成120%/双高。只在既有Picture→Slider间清sizeDelta/anchoredPosition，并正式改同一prefab两属性，原图素/Metadata/GUID不变。正常4/20与声明UI-only0/.2/1恢复通过。|
|框架实际生命周期/绑定|UISystem.OpenWidget<T>(Action<T>,Transform)、异步request/loadingMap与CloseWidget真实重载已读；框架拥有取消在途加载及迟到回调，业务不复制状态。Metadata/Ref/Unref/VList/SyncScrollRect仍由原框架处理。|

九项人工review：GamePlugin配置空资产是明确加载失败并阻止装配，catch处于输入边界且记录异常；Actor/Home候选初始化失败清候选；HomeScene初始化真实owner/序列化引用失败配对Release；BattleEntry无事件null是正常拒绝；BattleRandomMapCell空投影真实隐藏解绑；TaskEntity可选receiver只在有奖励时必需，Claiming finally回到Completed、成功才Claimed；UIHome“万”为既有动态数值单位。具体原始行号、源码SHA和逐项契约解释保留于SOURCE-STYLE-REVIEW-HISTORICAL.md/JSON。

旧购买/战报复用由REUSE-EVIDENCE.json的9个完全相同依赖、8个历史原始成功运行和两个精确base diff支持；C02→C05的250core条目/97非语言配置不变见REUSE-CANDIDATE05.json。C06仅UV源、C07仅制作器/Fill两Rect属性，改变的UI均按影响重新独立验收，不用静态通过代替原作过程。
