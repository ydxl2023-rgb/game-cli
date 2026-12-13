# MW-070 执行记录

2026-12-13，HEAD `5c5f169683c589ac7d577e80be03ddfeaff31ad4`，包含 `e767aea1`。
开始时保留用户修改的六份规划文件和三个未跟踪的计划/提示词文件；不回退、不提交。
实时数据库 MW-070 已由 planned 改为 in_progress，MW-071 未启动。

## 工具最短真实链

使用当前唯一 `client`，显式 `--project`。省略该参数会找不到 endpoint，已纠正调用。
复用 `tools/hospital-system/acceptance/protect_current_user.py` 和
`tools/hero-system/acceptance/preflight.py`，没有修改录制后端。

- 最新保护：`client/Library/GameCLI/HospitalSystem/20261213-025003Z-current-user-protected/protection.json`。
- 真实 Login → Start 射线 → Home 业务读回 → 正常 Return → Stop。
- 原始证据：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-105015-party-hero-preflight`。
- 原 `captureKind=window-video` MP4 SHA256 `85b86936d99a1a339715c8972297b045203a4ad3afe973650320581a3453545e`。
- 驱动封片、完整解码通过；原过程画面已由不同Agent独立复核，见
  [PREFLIGHT-MEDIA](acceptance/PREFLIGHT-MEDIA.md)，不能据此签新增机制通过。
- 三项 typed、完整7项原生命名空间与双镜像精确恢复。规范化 SHA256
  `b4a9f0d0eef521ecfce76fe4219f0d374fab5f14d8ee2a022a58c9dfb67580e7`。
- Stopped/unpaused、无活动 backup，最终 Console 已留原始输出。

## 新批准差异

1. 原3420行 `NeedBuilding={Type:60023,Lv:1}`，原建筑仅60001～60021且客户端没有消费方法。
   用户本次明确批准：将60023映射现有村庄等级门槛，保留原字段，并按原HeroMaxLevel限级；
   其他未知建筑条件仍阻止升级。映射进入HeroGrowthSetting，不伪造60023建筑。
2. 速度原只由服务端有序rounds提供，旧068批准固定slot顺序。本次用户明确批准新排序规则：
   新排序版本5按每回合起点原基础Speed×(10000+Speed_Bonus)整数分子降序；
   同速保留旧阵营/slot，回合中变速下回合生效；额外行动/反击沿原已批准机制。
   使用独立OrderVersion保留原伤害Version2/3/4与旧冻结报，不称原服算法。

## 当前实施与来源

源码漂移检查 `stale`、559文件；未刷新共享基线。实读development的CharacterSystem.OnActive
（匿名订阅/重复Active历史写法按现行规范纠正）、NoticeText.text/OnPopulateMesh/TryGetLink、
目标UISystem.OpenWidget/TryGetWidget/CloseWidget重载及原有UIHero/Recruit成功调用。
说明链接沿用字形几何命中与mask/drag约束，原href查询语言说明，不解释成Buff实例ID。

共享配置由主Agent统一集成。先沿prepare_regions逐格UnityCLI dry/apply，遇到两次源Excel共享冲突；
原始返回与部分成功进度保留在Library的cli-apply日志，未计正式轮次。客户端进程停止后确认无残留，
源ZIP完整性通过。核对规范没有逐格CLI要求后，沿MW-069 build_growth的openpyxl源表投影方式，
以apply_source_plan对同一已审计划整表读回、保留计划外单元格，再原子替换源xlsx；
报告为Library/GameCLI/HeroSystem/completion/source-apply/20261213-114208/readback.json。
不手改生成C#、bytes或Unity YAML。源表写入期间不并行读写同一源表。

现有town/export-scene-config.ps1完整链已通过，新增表经同一e2cs生成并安装。
98条技能语言只恢复原a/href标签；每条去标签后与旧文案严格相等，原方法/表核对及before/after
记录在language-changes.json，没有关闭旧语言校验。源导出验证器增补List<string>消费与显式WorldReady
资格集合，保留原七人、历史字段及探索六并发容量的断言。

开发实际Unity编译先发现XCoroutine.StartCoroutine不存在，实读目标XCoroutine与ExploreSystem成功调用后
改Run(IEnumerator)；随后编译通过、Console零error。原生作者第一轮发现Unity对象假空值与??不相容，
改为Unity布尔判断后显式AddComponent，原失败文本保留resources-apply-01.txt。
这些均是整体候选形成前的集成开发记录，不冒充独立新增机制验收。

原生英雄页222字段、招募页100 bindings、获得页33字段已生成并通过正式Metadata检查。
招募作者曾将目标FindTarget误认为首匹配，实际上同名须唯一；5组重复名伙伴已改稳定后缀，
原生生成后扩展同一MetadataField，失败原文保留recruit-page-apply-01.txt。未扩大框架生成器。

冻结前追加实查157委托桥：旧068没有157实际冻结报告；原Target20选择子技能会改写实际skill/play，
只签字段/数值不足以证明lane消费。补原157一套模型、2005702/3/4/5与7项cast/hit；
原3精灵BuffPlay/原prefab已存在不重导。全部8个原bundle尺寸/MD5/CRC/SHA由增量恢复工具核对，
仅输出Library staging，主Agent再统一配置/原生绑定；157不新增业务资格。
研究复算同时将修正属性准确口径更正为18种，未伪造第19项。
成长与动态招募开发自测不等于整批独立验收。详情分别见EXPERIENCE.md、RECRUIT.md及机制类型矩阵。

## 唯一轮次账本

原MW-069第1～3轮记录及所有哈希原文永久保留。本次追加最多两轮：

|名称|候选|状态|
|---|---|---|
|补齐第1轮 / 英雄总第4轮|9339项，SHA256 `6eac1af6125321e38e0e6e937bc2dc498b9d49bcf5b01eb9451775cf3ec3dab6`|failed，整批结束；14:05:51 北京时间停播并精确恢复|
|补齐第2轮 / 英雄总第5轮|9429项，SHA256 `68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb`|failed／必需未完成；15:14:46北京时间安全恢复结束|

唯一正式台账见rounds.json。第4轮fresh保护为HospitalSystem/20261213-042738Z-current-user-protected，
typed及完整7项双镜像规范化SHA256仍为b4a9f0d0eef521ecfce76fe4219f0d374fab5f14d8ee2a022a58c9dfb67580e7。
输出目录为MultiPartyBattle/acceptance/20261213-122958-party-hero-completion-batch。
MW-070尚未完成；工具预检没有作为新增机制验收。

## 第5轮冻结前的集中修复

首轮统一终稿为acceptance/REVIEW-TOTAL04.md，功能、原过程/UI动态和规范的产品集成结论failed。
保留全部原失败、四个同候选Session、MP4和旧069三轮；不再续跑第4轮。
末次054907保护的完整7值及typed双镜像精确恢复，Stopped/unpaused，无活动backup，9339项无漂移。
自然链真实129累计13胜、780经验仍level1；精确检查点与13条原始来源交独立验收者续链，不伪称升级通过。

集中修复：招募父旧SkeletonGraphic重复渲染、重复缩放、异步portrait显隐白块及RawImage初始化/释放；
源表恢复原“换一批”单行文案，并对已有预制执行幂等更新。
本次8个既有代表补6个真实Model/ModelSkill、5原普攻Play/2弹道、4必要原特效，未增加第9名模型。
原生作者一次装配地图名册、集结、HUD、结算、探索、部署及医院/旅店/铁匠实际挂点；
增加同一作者的保存后全消费者目录读回，核真实组件声明、身份、并行数组、引用和既有Buff图标目录。
8代表静态头像/边框用各自原HeroHead及原quality gear；50个空Body仅引用069已存在的各自原图，旧7路径保留。
旅店/铁匠新选择复用WorldReady，保留既有visit/deadline及实际交易待办，不改变所有权。

编辑模式集成错误均保留fixes目录：最初误取根组件、误认为Gathering有body数组、完整读回查出空HeadFramePath；
已按实际组件/声明和原资源映射修正。源Excel沿既有投影/原生导表，未手改生成C#/bytes或Unity YAML。
原语言校验曾拒绝文案变化，已明确登记稳定语言键1296064946的原文恢复；旧7图路径校验继续有效。
这些是第5轮冻结前的集中开发检查，不另计为独立验收或把逐项开发检查签成通过。

工具集中处理：制作等待实际product VM/native按钮/raycast就绪，移除固定3.2秒假设；
自然链复用同字节13胜原检查点，按累计真实来源判定，不再次凭空要求14个新来源。
独立验收仍使用原start_capture/finish_capture、window-video和实际GameView；不改录制后端。

## 最终停止与用户追加重启诊断

第5轮最终47 passed/7 incomplete/1 failed（55复核中含23复用与只读Q方式，不是55个handler全执行）。
真实129第14胜→840/level2、本人新战斗/返回/重启有效，145本尊业务战斗有效；医院反馈/旅店完整恢复/铁匠未验，
隔离B08/B09原片仅Login，B10中断，B11/B12未到，不能签多动画/Hide/Lightning/声音/委托等可见消费者。
R02旧reconcile断言由真实数据只读复核通过，保留原失败，不改原账本。
执行器缺异步媒体阻断入口且中断未走finally，原B10不伪造closed；同一输出挂接旧恢复方法完成fresh063614精确恢复。
详细结论与分项工具/产品/缺证见acceptance/REVIEW-TOTAL05.md、DEFECTS-TOTAL05.json和最终矩阵MECHANISM-COVERAGE-FINAL.md。

用户随后明确追加“重启看下又没损失”：PID75308正常退出，PID66688同client打开；没有改产品/工具或重置轮次。
仅同一冻结B08报告1x短播，原9.429秒MP4仍Login/Loading，独立附录UI-DYNAMIC-EDITOR-RESTART-DIAGNOSTIC.md留据。
fresh071653最新7值/typed双镜像再次精确恢复，15:19:57北京时间Stopped/unpaused、无backup、Console0，9429项无漂移。
总五轮及原069三轮原文/哈希保留；MW-070应blocked，MW-071未启动，完成报告后停止。
