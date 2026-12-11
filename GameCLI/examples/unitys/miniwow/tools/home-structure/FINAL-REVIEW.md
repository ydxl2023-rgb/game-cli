# Home职责迁移最终独立审查

结论：**passed，覆盖本轮职责重构及其受影响回归**。唯一实现者为 `home_migration` 子Agent；主会话只做最终审查、退回缺陷及复核，没有修改产品实现或参与运行用例制作。原统计方案的独立评审保留在INDEPENDENT-REVIEW.md，本报告评审实际交付。

基线 `331c4d7323f36adce9079f8161f034f0f283d06b`。最终候选SHA256为 `9353dcaa10f6e7a0e7f835075182f3da5f06f480472014b05705b923e713ebfe`，414条正式当前/删除路径逐项核对全部匹配。原始证据161项哈希独立复算一致。Home现40份手写C#，原58份。

## 职责和代码：passed

- Hero/Building承接既有实体职责，没有建立空的HeroSystem或BuildingSystem；医院制作/治疗规则归Hospital，首次授予、激活/重复转片规则归Recruit。实体实例、村庄聚合、个人钱包和唯一Snapshot/Commit保持原所有权。
- Opening规则、专属Widget/VM及资源归Opening；采用已允许的最小方案，保留Home既有编排。通用任务/随机/税金奖励表现从Opening分离为HomeRewardView，由UIHome绑定世界、持有和清理，未随开场结束停止。
- TaxSystem按配置10012随会话装配，页关闭与系统停用分离；HomeTaxRuntime继续真实世界路线。税金领域规则修改同一村庄候选，随机净收入、税收据、战报完成及领取没有拆成多个存档提交。
- 多建筑入口UI/VM、场景角色绑定按职责改名；两项实际跨功能技术组件归全局Common，算法与GUID保持。Home/Scene及真实旅店、探索、购装和招募世界执行归属保留，没有合并不同层级Common或另造导航/AI框架。
- 主审独立检查160条原生移动记录，83个原GUID均保持、无缺路径；5份移动VM除明确的类型改名外文本契约相等。税金存档DTO原字段原文保持，HomeVillageSave与存储键契约未变。Opening规则除将原生成键交给HomeEntity解析外保持；未新建手写备用键。
- 主审用Git基线逐方法比对医院三段治疗、Recruit激活和VillageTaskObservations方法体，忽略排版并替换必要的成员访问后相等。建筑升级、药品制作、税金候选适配和奖励新宿主按实际调用与事务边界人工复核；没有把所有变化宣称逐字节搬移。
- Excel独立核对只有Tax10012新增行、开场VideoPath迁移，语言表单元格无业务变化；原生dry-run/写入与正式导出有据。相关当前Editor及可执行工具路径同步，历史快照不作为新版本通过证据。
- candidate2-code为passed，216项source raw SHA全部对应当前文件；candidate2-architecture为passed，267项source raw SHA全部对应当前文件。静态检查不覆盖任意反射/动态分发及所有预处理分支；实际配置装配、旧战报JSON/Capture、原生资源绑定与清理证据用于补充。规则中原有可选空输入/不存在对象的提示未借此次迁移批量改造。

## 主审退回的缺陷：修复并复核通过

P1：原候选TaxSystem.OnMainRequested复用用户关页处理，无条件发送TaskGuideCancelled。Home的ShowMain同步交接由此会清掉TaskGuideRunner.nodeId，截断下一节点。主审检查实际runner取消路径后退回实现者修复。

最终CloseTax(cancelGuide)只在明确用户关页时取消；ShowMain、会话退出及OnDetive按程序清理关闭。主审读取真实已安装runner的1006001→1006002→1006003状态、Leader与Upgrade手指目标、真实Leader射线点击和用户关页node0记录，确认该修复。该链是明确声明的原配置引导夹具，不冒称自然任务推进，也未执行升级。

## 功能和原过程证据：passed（本轮影响范围）

主审逐项核对实现者原始CLI、输入来源、射线、前后状态和录像，未把这些描述为主会话独立重放；按用户要求主会话只最终审查，不重复已通过的完整链。

- 税页未打开时，合法旧检查点的4名真实待交税英雄走原路线、等待后提交，余额0→70。实际领取后玩家金币+70、余额归0、领取次数+1；重复收据整档不变。
- 开场新档真实两次取水、分次耗水、灭火、清梁/救人推进到60004；首次125招募、获得表现/确认/叙事进入60101；医院真实修复、买草、制药、本人付费扣药及deadline恢复有完整前后值。初始英雄500000金币来自当前产品配置，不能称测试补值。
- 合法任务奖励前检查点真实领取60753新增英雄138、待展示收据和任务收据同次提交；重复任务整档不变。已有英雄转10片只在脱离快照测试，live不变，明确保留该覆盖限制。
- Inn在2400真实打开/关页验证共享BuildingService、Hero和世界入口；其未变核心业务复用有效既有证据。本轮没有重新宣称完整Inn/Battle/Explore系统验收。
- 完整Stop→Play重建检查点后，deployment、passedStages、fightReceipts、lastFight、assemblies、任务receipts和英雄138相等。正常会话返回后Runtime释放；Tax打开、关闭、重开及引导契约有原始记录。
- Tax当前Config为同步加载，本轮不能声称实跑“异步在途取消”。沿用未改的UISystem加载取消能力，实际用例记录同步打开后关闭及后续无残页。不同尺寸/安全区未变部分按资源等价和有效证据复用，不宣称全像素重验。

## 动态与媒体：passed（代表区间）

主审遵循analyze-video先scan/时间索引，再读取四段的7张时间轴聚合图，并inspect税金奖励2.7–5.3秒。可见真实开场世界操作、英雄获得表现、税页关闭后的金币散落/回收、主城与升级页手指交接，和业务状态相互印证。缩略图不能用于证明全部逐帧动画、精确伤害或原生像素几何。

主审发现英雄激活初版视频duration短报22.84秒而源TSV跨度25.547秒，退回实现者核对。最终采用禁B帧修正版25.60秒/383帧，原帧TSV不变，四片重新scan；原图像内容审查按相同源帧复用。JPEG时间基量化约1/25秒，以TSV为精确时间依据。1920/2400实际业务尺寸与720×1280/1600采集缩放明确区分。

## 原档与最终状态：passed

主审独立读取本轮最新双备份及当前完整注册表命名空间，native7/typed3逐值全部相等，双备份文件哈希一致；canonical SHA256为 `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`，无活动backup。测试检查点与用户原档分开，未以历史备份覆盖。

实现者归还Unity独占后，主审仅ping及读取run status/Console，再次核对原档，未Play或修改业务。最终Stopped、unpaused、无Play切换、Console error=0；原始结果见FINAL-REVIEW-STATE.json。

无剩余阻塞缺陷。交付及原始证据入口为DELIVERY.md、MECHANISMS.md、EVIDENCE-INDEX.json。本轮未提交Git、未推送，不启动下一目录或功能系统。
