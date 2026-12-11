# Candidate05 implementation review

M，2026-12-06。候选6343文件，manifest SHA256 `5ced89d3c900bb9e239fc9de5d1f88c4d02e416a11d0f550363bb0d5af8bb176`。本记录为实现者复核，R最终独立判定另存acceptance报告。

相对04精确变化仅4文件，无新增或删除：UIBattleEntry.prefab、MiniwowRandomBattleUiSetup.cs、HomeSystem.Tax.cs、HomeSystem.cs。清单逐项差异在candidate05/delta-from04.json。源表、导出、随机/固定规则、收益/税事务、英雄属性、资源释放、税点及其他正式资产均与04完全一致。

入口资产通过现有edit-mode worker的layout-plan/layout和PrefabUtility制作。原模型Transform[0]=58.95补回现有1.5画布映射，位置(540,-967.575)；绘制顺序恢复Boss在n20之前。Name沿原字体/深棕/左上/autoBoth，保留原pivot中心540；目标ContentSizeFitter实际HandleSelfFittingAlongAxis只改变尺寸。收益说明借原n10字族/对比色，保留批准的本地说明；合并费用/余额保留原产品尺寸并修正字族。原始方法、字体同源hash及目标重载见a/preview-layout/REVIEW.md；没有拍偏移或重建整页。成功结果明确ok/operation，修复generic请求工具误判；第一次45秒外部等待超时后原请求被正常消费，未重新排制作意图。raw原生成功结果归档在NextCapabilityBatch/integration中。

B复核HomeTaxOpenRequested只有声明、OnTaxOpen转发和订阅，没有生产或可执行测试发送方。删除这3处无用API，真实TaxClick→ReqHomeResidentVisit60020→OpenTax与任务指南到达→OpenTax(residentGuide)保持原调用。未新增替代事件/加载器/生命周期镜像。详情b/UNUSED-TAX-OPEN-EVENT-REVIEW.md。

正式code检查passed，168运行时手写源、0error/9review；architecture217源/11系统、0issue。source逐项hash与最终manifest一致，零漂移，见candidate05/static-integrity.json。九项review按CANDIDATE04-REVIEW逐实际方法分类仍有效；只删除未使用入口，不影响既有必要判空和预处理边界。Editor作者不在runtime全风格分析范围，M已逐新增方法核字段/注释、原生成器惯例、源输入及目标API；不把命名扫描替代全规则人工review。

Unity明确编译成功见NextCapabilityBatch/integration/20261206-183700-017047.json（waited=true、isCompiling=false），183736-117620 Console0，183736-315811 Stopped。此前compile --wait因CLIClient.SendAsync默认5秒管道请求超时而取消的raw保留；读取实际CLI实现后仅对子进程设置已有UNITYCLI_REQUEST_TIMEOUT_SECONDS=180，未修改框架或编译机制。没有拿取消响应当通过。

04独立能力证据可按精确差异复用，05入口视觉与现有真实税路径仍须R复验。04存在入口缺陷时的前六章完成不能拼成05新档条件；R应在05唯一真正新档连续执行并保留合法来源、实际账本和关键领奖退出。静态/编译/Console/人工review各自覆盖限制仍保留，不提前签MW-028/029/031。
