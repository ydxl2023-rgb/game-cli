# 候选03：装备UI批量修复

三项缺陷来自候选02的独立连续录片与实际射线/几何，不以历史截图或经济六项通过豁免：D062-UI02完整交易文案越框、D062-UI03交易态误示制造内容且买家钱包隐藏、D062-UI04图纸/货架列表及卡片点击区域下偏。三项集中发现后一次集成，未逐个中断验收。

B隔离v2包保留原作实际方法、框架重载和必要本地差异；M按最小hunk合入并对规范化行尾内容核对。正式源输入、现制作绑定器与布局规则同步，未新增配置表、资源或经济机制。两个专用Editor工具通过现setup.request机制预览SHA后局部保存现有三个prefab，不重建页面，不手写生成C#/Unity YAML。

- 确认页追加三个VM字段，原11字段顺序和目标保留；交易显示实际买家、本人金币及价格，隐藏制造输入，打造态恢复原材料/数量控件。完整动作/价格保留在原按钮内。
- 图纸/货架修正Catalog子矩形重复全页偏移，Viewport随父伸缩，沿用原Grid/SyncScrollRect。原卡片SelectClick贴合实际行，保留原图、名称、价格和稳定记录ID。
- 原生制作发现主页面Widget实际由UISystem.CreateWidget在运行时添加，工具原GetComponent前置检查错误；失败原始结果保留，仅改为固定名称+Metadata验证，未新增运行时组件。独立R-static已核。
- Inspector选择操作仅Selection/Ping/Repaint及只读预览，提前返回，不保存其他dirty资产。正式Metadata14/14、无缺引用；Inspector后Console0。代码/架构最终03报告passed并保留静态覆盖限制。

冻结清单：`s5-party-candidate-03/manifest.json`，6095文件，SHA256 `6b0851df76e4396651c63eb0fd68bc14b1207b6a72519447fd50984d8de31f85`。相对候选02新增4、变更8、删除0，见`party02-to-party03.json`。工具/生成输入另在集成包中留SHA；用户并行七份规范文档单独保全，不计产品漂移。

M定向自检`acceptance/20261204-205914-party-trade`：原自然修理/10010已领奖字节，真实合法打造、交易确认、取消重开、modal下层拦截、成交刷新和回城通过；业务/退出Console0，S0原档恢复，6095文件无漂移。仅集成自检，不代独立UI验收。

原生及补丁原始记录在`client/Library/GameCLI/MultiPartyBattle/integration-equipment-batch-03/`；移交在`s5-handoff-03.json`。R-static已核最终全部SHA、原Metadata引用和差异复用边界；R-live完成全部受影响实跑，R-video独立10/10复片通过，三缺陷关闭且无新增。最终SUMMARY-PARTY-03签33/33、补充7/7及U1–U6通过；211611/handoff确认原档/Console0/冻结一致并正式归还Unity。

本批未改变Entity、经济提交、装备属性、战斗、存档迁移、公式、配置和资源。已独立通过的自然I01与动态证据按精确差异复用；复验集中覆盖三项缺陷及相关失败/取消/刷新/重开、端点安全区和尺寸往返，不重跑无关全链。原档S0与异常变化备份均保留，不提交、推送或发布。
