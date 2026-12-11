# Candidate18 配置静态子签精确复用

结论：candidate17 独立配置子签可精确复用到 candidate18。本次独立重算所有冻结文件及既签依赖，并核两处OnDestroy修改的配置影响；没有重新全表逐列验收，也不以实现者审计替代独立核对。

审阅者 `/root/code_review16`，2026-12-11（本地日期）。未操作Unity/导表、注册表、用户档或数据库；未改产品、候选或17报告，仅新增本报告、代码报告和Library审计。

## 冻结身份与精确复用

- manifest18：8101项，SHA256 `b1cbb8236398c56fdabf604607790a4a9cf63dd114bedf70e8b0ef4335535e4d`；所有live长度/SHA零漂移。34政策当前/冻结/17逻辑源相同。
- manifest17仍为 `81eadb4f9cdeb941d7118f3d086b502c856778980fa45251efabca17cb22425e`；17正式配置报告SHA `c4d1ce20f61a8210646c118ae7a33c4d79afd941d015d8103a093ab11eaef619`。13实际全表工作经14/15/16/17精确复用的原件链继续保留。
- 485条已消费依赖、9外部依赖及实际历史原字节副本、212资源内容/meta/GUID逐项相同。
- 233项Excel/正式导出/生成Config、6702项Native/材质/Metadata等、114项VM源相对17逐路径零差；各组有重叠，不能相加当总量。

## 本次五项逻辑差的配置影响

|路径|独立判断|
|---|---|
|ExploreEventDetailView.cs|只改OnDestroy：已毁camera/surface不再解引用，存活RT仍独立Release/Destroy。原方法替换逆回后全文精确等于17；正式场景/hero资源映射、显示、动画、计时和结果没有改动。|
|ExploreBigMapView.cs|只改OnDestroy的Unity对象存在性判断；原camera/surface/worldRoot的拥有和RT清理保留。正常区域、提示、拖动/投影及配置查询逐字不变。|
|UIExploreEventCom.cs|已存在的只读反编译来源显式冻结，SHA `a4a63775a204c82ce8e9940402ec4c7e72191627441de60d4b6f6a96ca4f3e5e` 与既有code-index相同；不是新增运行时资产或规则。|
|MECHANISMS.md|记录真实D18、原Clear的取消/拥有物释放、FGUI→原生Camera/RT必要差异及新候选影响复验边界。|
|freeze_candidate.py|只增加上述一份研究源输入；独立逆去该行后SHA精确回17。本人未执行冻结。|

没有配置表、正式bytes、生成Config、文案、场景/prefab、Sprite、材质、Shader、Metadata、VM字段或绑定变化。清理没有业务写入、保存格式、价格/掉落/资格、HP/恢复单位/收据/截止或新消费者。新来源不被解释成原服务端算法恢复。

## 保持的旧配置范围

4stage/20area/19原关卡门槛、193独立等级/80事件、五品质权重/原duration、223发现中221 Unsupported边界、20怪物/攻击播放、十级圣所10～19容量/10秒免费满实际HP/70001×81、号角价格/上限/恢复、旧906/1857文案保真及当前907/1858、原yield21行与批准三材料各1、212资源来源/GUID均保持原SHA。六本源Excel/19表、2505记录、19295字段的逐列工作发生于13，本轮不声称重做。

静态身份不能证明自然关卡/区域获取、高等级服务、修后全局Stop或所有原作业务运行。两处OnDestroy与其余方法分离核对，可保留未变配置和正常业务证据；销毁顺序的实际影响仍由R复验，不作整系统证据的笼统废止。

## 证据及未签范围

新目录 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate18-r01/` 保存8101逐项、485/9/212复用、233/6702/114路径组、93手写源差分、273/327检查源身份及精确方法逆替换。原机制与资源释放职责详见同候选代码报告。

实际CLR、修后普通关闭/重开/Global Stop/Executing StopPlay、UI像素和动态、真实恢复与合法完整核心链、用户保护及最终精确恢复不由配置子签署。旧D18错误和恢复工具失败原件保留，不相互混淆。本报告不完成MW-066/MW-041，也不改变MW-032历史。
