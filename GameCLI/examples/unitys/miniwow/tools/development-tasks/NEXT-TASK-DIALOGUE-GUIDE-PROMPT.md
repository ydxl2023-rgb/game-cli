> 已执行归档。五轮结束，原整单签收要求已按用户授权拆分，见 [最新计划](TASK-DIALOGUE-GUIDE-FOUNDATION-PLAN.md)。本提示词不授权重跑。

# MW-076 执行提示词

```text
执行 MW-076，补齐 Miniwow 主线任务、对话与引导基础机制。直接开发、集成、独立验收并交付目前可执行的完整范围。只做这个系统，章节集中配表另排。

工程 D:/sv_client/game-cli/GameCLI，产品 examples/unitys/miniwow，Unity 仅用产品下 client。使用 pwsh.exe。先核最新 HEAD、工作区、数据库 MW-076 及各依赖、原有轮次和交付证据。保护已有修改，沿用最新存档实现。MW-077 已按功能交付结案，复用装备观察、激活基线和地图跳转修复，不重新验整套装备。MW-074 保留后继计划。

先读根和产品 AGENTS.md、产品 skills/miniwow-project/SKILL.md、tools/development-tasks 下的 DEVELOPMENT-WORKFLOW.md、TASK-DIALOGUE-GUIDE-FOUNDATION-PLAN.md 和 chapter-task-capabilities.csv。读根 skills/oathx/development-rules/SKILL.md、references/development/README.md 及相关规范和模块技能。实施前运行源码漂移检查，核对实际参考方法、调用方、清理路径及目标框架重载，先修正过期结论再刷新基线。

开发者和独立验收者都要实际读项目提供的参考代码、配置表、界面组件及动态资料。原代码从 research/code-study/managed/decompiled/HotUpdate 下的 Zombie/TaskProxy、UIMainView、UIChapterTaskView、ConversationManager、UIConversationView、UIGuideFingerView 及根目录 GuideManager.cs 入手。追到实际任务更新、领奖、导航、对话完成及存档调用。区分 GuideManager 使用的 TbGuideTask 和其他引导系统，不能混用后继和条件语义。核 research/config-study/tables 中 tbchaptertask、tbtask、tbtaskunlock、tbguidetask、tbguidetrigger、tbconversation、tbfeatureunlock、tbitem、tblanguage 及真实引用表。最终功能、界面布局、素材、动效和操作时序按提供的参考核对，保留批准的本地差异和真实来源。缺服务端依据时不猜规则，仅对查证后仍影响产品结果的决策集中提问。

从114章754个任务位置逐项核对43类条件和5种参数结构，按章节数组保序。沿 JumpType 和 GuideConversationID 的非零入口及正数 NextID/FNextID 追踪。当前静态基线为285个不同入口、1107个可达节点、8类动作、5个 NeedSave 节点。另查功能开放和上下文触发入口。为每类列出原方法和字段、任务样例、当前实现、真实数据来源或操作目标、缺口、责任工单和验收证据。静态可达数不代表已运行通过。完成盘点后直接补齐以下能力。

1. 复用 TaskSystem、TaskCollectionEntity、TaskEntity、VillageTaskObservations 等，完善派发、跟踪、真实观察、当前值与累计值、激活基线、参数匹配和拒绝、重复及旧事件、待领奖与章界。核两处 ListParam 的实际语义，保留31个打造任务激活后成功件数口径。按配置顺序推进，核待领奖优先、跨章、末章和恢复，禁止按任务数字排序、任务ID特判或虚构后续循环。

2. 贯通手动领取、整批奖励、AutoUse、实际资源和持久收据。失败保持可重试，重复点击、重入、重启或中途退出不多发、不漏发。按真实调用区分任务页弹窗、主城场景奖励及英雄激活反馈。导航成功、播放对话或手指消失不能代替玩法成功。

3. 补齐主城任务栏和章节任务页。核章节已领数、任务排序、描述、进度、奖励、后续章节列表、跳转、领取、关闭及返回。列表复用时清除旧按钮绑定。验证“前往”回主界面后进入正确场景目标或页面，锁定、未就绪、目标失效都有正确反馈和清理。

4. 对话按真实组和行序接入说话人、方向、立绘、附图、文本、触发延迟、推进与结束回调，覆盖实际分支、取消、重入和中断恢复。核 FinishTalk 的实际提交方，救火救援仍由真实业务完成。

5. 复用 TaskGuideRunner、ITaskAction、TaskGuideTarget、TaskFingerAction，核 GuideFinger、Wait、Navigation、ShowMain、Conversation、OpenUI、SelectExploreArea、Tips 的参数、成功失败后继、等待重试、替换取消、迟到回调及 NeedSave 恢复。每类都追到真实场景目标、按钮或页面，检查射线、手指定位、遮罩、输入恢复与停用清理。核共享地图入口1000017，防止仅发布事件却无人接收。

6. 复用唯一权威业务状态和现有存档、事件、表达式、列表及 UI 框架。兼容旧档的已领、待领、进行中、基线和检查点。数字ID配置先改正式Excel并官方导出，固定文案走公共语言表，资源与预制走原生工具和Metadata。禁止手改生成代码、bytes、Unity YAML 或用截图替代交互。

本次把通用机制、必要界面和已有玩法的真实接入全部做完。依赖清单用于最终签收，不能因 --ready 未列出076就只交盘点。遇到尚未开发的玩法，逐项写明条件、目标和缺少的真实事件或页面，归属对应基础工单，继续完成其余范围。不要顺带开发其他完整系统。只配置验证机制所需的代表数据，不铺114章。模拟边界单列，不以假收据、模拟事件或空页面签收。仍缺必需消费者时保留未验项和明确恢复条件，不标整单 done，不进入集中配表。

尽早跑通合法存档→任务栏或任务页→前往→真实操作→进度和待领变化→手动领取→实际到账和后继→完整重启。正式验收前集中验证完整工具链，包括实际射线、业务字段和Int64、页面就绪、原 start_capture/finish_capture 的 Game View MP4 画面与正常封片、异常退出、Stop和最新用户全档恢复。工具稳定后再交接，不无限预检，不换录屏方案。短时节点按业务时点和原片PTS核对，慢取证移出窗口，动画允许合理帧差，账本与收据必须准确。

实施与独立验收分离，Unity 单人独占操作。功能、界面动态、代码与架构分别复核，执行 GameCLI verify code、verify architecture、Unity 编译及 Console 检查。按项目流程分批只读审片。1080×1920和2400及安全区实际点击，2160和2340检查几何。只验实际涉及的资源，不扩大全量像素或Shader对照。

每个候选一次整批交接，跑完全部可执行项，统一列出产品缺陷、工具失败、业务未验和缺证，再集中修复。普通问题不暂停无关用例，批内禁止边跑边修、逐点验修或零碎补证。仅复验失败、未验和受影响项，复用其余有效证据。076共用唯一轮次记录，最多3轮，首轮或第二轮完整通过立即结束。外部玩法尚未就绪时不反复空跑，不换编号或会话重置额度。到上限安全停止并如实报告。

每次测试保护当时最新用户类型化存档和完整原生命名空间双镜像。异常和取消也须正常封片、停用、持久化并精确恢复，核 Stopped、未暂停、无活动备份和录制进程。

交付到 tools/task-dialogue-guide-foundation/，包括正式实现和配置资源的路径、机制与消费者矩阵、可配能力清单、旧档迁移说明、唯一轮次台账、独立结论、原始CLI及MP4和全档恢复证据索引。分别报告已实现、已实测、未实现、受外部依赖阻断及后续纯内容工作。按证据更新076，旧004～008按各自定义核对。只有全部必要真实消费者、独立验收和恢复通过才标done。完成当前范围后停止，不自动提交、推送或发布。
```
