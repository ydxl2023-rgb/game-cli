# 命名清理机制与等价边界

基线 `a23204ff99799285f8f2d7fff0190585dea3831e`。本轮只做用户明确的机械命名、声明归档和遗留空目录清理；没有继续业务职责重构或改变玩法规则。

先读根/产品AGENTS、miniwow-project、共享development-rules、development源码学习README/SYSTEMS/FRAMEWORK、Oathx索引、widget/widget-extension与工程正式UnityCLI技能。source-drift保留参考入口stale结果，未刷新共享索引；只审与本轮相关的变化/方法，不把文件索引声称全源码审计。

|实际源码/重载|本轮保持的机制|必要变更|
|---|---|---|
|UIWidget<T>.GetVMType/Ref/Bind/Unref、WidgetGenerator.GeneratePartialClass/GenerateProperties|VM字段顺序、生成索引、24字段绑定、Widget拥有VM|UIHospital/VMHospital精确标识符更名；生成器正常编译，不手改生成物|
|WidgetMetadataPrefabGenerator.GenerateAt、Metadata.className/classGuid|实际VM类型反射、原classGuid与绑定目标|widget-metadata dry-run 24/24、issues0；native modify只改className，MoveAsset原生改prefab根名，字段序不变|
|UISystem.OpenWidget<T>(Action<T>,Transform)、CloseWidget(Type[],Action,bool)|原加载就绪、缓存策略、关闭/重开/释放|所有调用点仅改UIHospital类型与正式资产路径；事件触发时机不动|
|XEventModule.Subscribe<T>/Unsubscribe<T>、XPluginUtility.FireEvent/PostEvent|按Type.Name派发、同步/排队顺序|14个领域事件原声明原载荷原类型名归五文件；5个UI请求精确ReqHospital前缀并集中主UI文件|
|Explore/Home实际partial主类|所有方法、字段、声明与原调用方|9文件按主类名.职责.cs改名；所有27份partial含VM核对命名，不触及VM生成约定|
|MiniwowTownSetup.MigrateHomeRuntime及唯一home-runtime分支|已完成历史迁移原文归档，Install/Inspect与Town场景资源不改|无有效现用调用方，退役死分支/方法后核零当前路径/GUID引用，AssetDatabase删除空Scripts/Systems/Town|

BuildingService已经在基线纠正，无本轮重复更名；Config.HomeHospitalSetting及生成配置/存档字段保持。HomeHospitalArrived等世界事件没有机械批量重命名。SOURCE-EQUIVALENCE覆盖266份原手写Scripts正文（排除改归档容器本身），在精确批准标识符/路径替换和Repair请求搬移后全部忽略排版等价；14事件声明集合完全等价，12移动资产GUID保持。医院prefab仅原生根名/Metadata.className变化，其余绑定和序列化保持。

当前作者/driver按精确标识符更新，包含全路径、文件名、离线编译来源与反射CLI字符串。冻结base/candidate、历史源码/报告、ignored历史副本保持原文；初次递归替换过宽已按写前hash/Git基线恢复，397项记录在HISTORY-RESTORATION，0未解决。TOOL-EDITS只列当前36份作者/driver，另layout-rules只改当前医院资产路径；build_rules在读历史native-audit副本的入口映射当前路径，历史audit不动，不重新生成或改布局数值。Town历史完整作者源保存在MiniwowTownSetup.before.cs。

运行观察器只在tools编译到被忽略Library，未注册额外产品系统或写玩家值。初始观察器试图Load非配置模块被正常拒绝；随后NamingCleanupEventLog直接借已安装Master的公开Subscribe<T>只读记录，逐订阅ID清理。所有事件计数来自真实UI/场景流程，不以人工Fire已完成通知替代实际消费者。
