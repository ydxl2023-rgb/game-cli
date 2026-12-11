# 独立运行编排

2026-12-03。以[29项required](PLAN.md)为签收范围；当前执行结论见[独立报告](REPORT.md)与[SUMMARY](SUMMARY.json)。下文最初的编排设计保留，实际运行与修正以末尾状态为准。

## 原始证据与保护

主流程复用上一轮独立`ChapterReview`的正式CLI记录、真实射线命中、Play完整重启、原生/typed用户存档保护机制；主流程策略由本目录`run_natural.py`独立编排，不调用开发`run_development.py`，不复用开发passed结果。

必须显式传当前`client/Library/GameCLI/ChapterTwo/active-protection.json`，脚本拒绝旧ChapterOne active record。继承代码虽导入首章protect.py，但其verify使用传入archive/mirror/SHA，并核对当前GameCLI/Miniwow命名空间和两ID，不自动选择首章历史归档。

`ChapterTwoObserver.cs`仅只读观察原生Text、Image、动画轨道、Widget实例、相机和图形；编译到验收输出目录，Assembly.LoadFrom后使用，不进入产品Assets。编译与运行证据分别保存；编译后产品程序集变化需重新编译观察器。

## 执行分组

|组|输入/策略|覆盖与出口|
|---|---|---|
|独立新档自然主流程|`run_natural.py`不传from-fixture，从正常Login调用正式PrepareReplay初始化独立新档；其后自然完成首章和第二章|B01；C01/C04；D01/D02及D03恢复部分；E01/E02/E05；F01/F02/F04/F05；G01/G02；H01/H03部分。每项保留自己的证据，不能一轮passed扩大为全部29项通过|
|真实首章旧档续玩|同一runner传`--from-fixture`，只接受保留的自然首章完成preferences并保存来源SHA|B02兼容，经济与收据保持；不冒充独立新档主流程|
|医院边界|使用独立主流程自然60212检查点，分别做空收入、重复进入、0.5秒前后重启、正在收款时实际新增服务收入、错/迟到presentation请求|C02/C03、C04剩余。正常新收入与重复触发分开取证；必要隔离fixture必须记录修改字段，不冒充自然收入|
|招募边界|使用独立自然first-call-unpaid检查点；资源不足/仅83010、重复意图、已拥有139、旧格式缺新增字段、原31139库存非零|E03/E04/E06。结果库存读真实值；0/15只适用于真实碎片0的新英雄|
|集结边界|独立自然old-road-before-gather检查点；错101001、无效/缺员/重复阵容、ready前取消、资源加载失败及旧回调、实际换位与次数|F01/F02/F03剩余；修复R01必须真实换位、模型/英雄位置对应且只扣一次行动次数，不仅静态证明分支可达|
|四档高度与安全区|从自然60218/60219/60220检查点分别打开原页面；1080×1920/2160/2340/2400各正常/模拟安全区|H02；原生几何、按钮射线归属与完整PNG逐项核对，不只检查CanvasScaler配置|
|生命周期与重建|从各自然检查点关闭/重开、返回登录、加载中退出再打开；冻结前后原始制作报告及必要原生重建复验|H03/H04。若重建确实改变冻结文件需返回开发形成新候选，不能偷偷更新候选哈希|

完整主流程会产生可复用的自然检查点：第二章初始、医院已收未领、60217完成未领、哨子idle pending、哨子自动领完、首抽未付费、首抽已提交未确认、旧山道集结前/已集结未领、第三章边界。每个preferences文件均配origin和候选SHA。

## 星级与碎片

来源见[first-call-star-source.json](first-call-star-source.json)：139.InitStar=1、StarGroup=2、ChipID=31139；2001.CostValue=15。原UIHeroCallResultView使用实际片数作value，因此自然新档0片显示0/15；独立隔离旧档片数5时应显示5/15。该检查不要求实现升星或新增碎片获取。

## 当前状态

candidate01运行已完成并明确交还Unity。legacy-02、boundaries-01、supplemental各组、viewports-02与逐轮原始CLI保留；H02为8组64张真实页面，外置观察器最终使用compiled-10，没有进入Assets。H02每组只导入一次真实第二章起点，再自然推进全页，避免同Play替换偏好但常驻实体不重载的夹具错误。

移交时28passed/B01incomplete快照保留为SUMMARY-at-unity-handoff.json；新参考视频随后独立核对出H01视觉缺陷，当前最终结论为27passed、H01failed、B01incomplete，详见VIDEO-ADDENDUM.md。final-integrity.json记录移交时Stop、用户原档恢复、无活动备份、Console0和5565冻结文件无漂移。之后由实现者处理新候选，验收者不修改交付消缺。
