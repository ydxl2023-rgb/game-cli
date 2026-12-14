# 对话依据与范围

2026-12-14。HEAD 1464eb3c，保留 RecruitSystem 已有 CaptureActivity 改动。development index_sources.py 返回 stale，存在框架核心、Loading 和示例漂移，本项没有刷新索引。实际检查 development UILoading.UpdateProgress/SetTip，目标 UIWidget.Send/Unref/Deactive、UISystem.OpenWidget<T>/NotifyOpenWidget/CloseWidget(Type[],…)/CloseWidget(Type,…)/loadingMap、SyncSprite.Sync/UnSync。继续由现有 UIRecruit/VMRecruit、RecruitSystem、RecruitEntity 承接。框架关闭移除待加载身份，旧肖像加载会失效，业务只保留原 action 所有权。

## 原方法、表与实际入口

- ConversationManager.LoadConversations/GetConversationList 取 TbConversation.DataList 的 GroupID 匹配行并保序，CharacterName/Content 经语言解析，CharacterImg/Direction/ExImage 逐行配置。61 行 53 组，方向全部 0。3012 四行，3003、3028、3036、3038、3041 两行，其余单行。原表无选项树；下一行、补全文本、跳过整组和调用方回调由 UIConversationView.OnInitialize/OnShow/ShowLine/EndConversation 控制，OnHide 停止输入计时。UIExtensions.TypeWriter 以全局 ConversationSpeed 0.05 秒累计时间，首字符在第一个间隔后显示，完成时补全文本。全表没有方括号标记。
- TaskProxy 的 ChapterTasks.status 1 更新按 GuideConversationDelayTime 毫秒延迟调用 GuideManager.StartGuide；GuideManager.StartConversation 只 CompleteStep。详见 dialogue/manifest.json 中 groups，依次为任务 ID、引导 ID 和延时。5 组 6 行。具体触发与检查点恢复由 TaskSystem / TaskGuideRunner 管理。
- GuideManager.FinishTask 另发 RequestTaskFinishTalk。StoryManager 的哨子交互还依赖操作气泡和资源，3029 后由其业务回调提交并打开 HornAnimationPage。TaskFinishTalkRequest 传 taskId，不能将所有对话结束等同该请求。现有 ExecuteRecruit / CompleteRecruitHorn、开场灭火救援及村庄事务继续负责各自真实结果。
- 原 FGUI Guide/ConversationPage (aqqh0ijt/mpqi6) 见 tools/recruit/original-layouts.json 及 extracted-resources/fairygui/Guide/ConversationPage.json。720×1560，左立绘 (-10,909) 350×300，右立绘 (723,908) 水平镜像。exImage (380,979) 332×251。按宽乘 1.5 且距底保持，由 UIRecruit 保留已有原生布局和交互。原包仅找到 hub_bg_28，组 3031。缺 3030 的 hub_bg_29、3033 的 hub_bg_30，不以其他图片替换。原表 CharacterImg 使用 FullBody 路径。五组按既有 tools/recruit/collect.py 对应同名 CharacterIcon/NPC，来源和哈希见 manifest，不能视为与未恢复 FullBody 原贴图逐像素一致。

## 集成与证据

- RecruitEntity.GetDialogueGroup 按导出表枚举筛组，删除按 ID 排序；TaskDialogueAvailabilityRequested 在 RecruitSystem.OnActive 同步订阅，OnDetive 释放。已有选择、导航、待到达或对应页面占用期间保持排队，真实打开时重新检查，替换取消比较 action 实例。对话 UI 第一次打开 0.3 秒内忽略 Next/Skip，后续行不重复封锁。UIRecruit 与 UIHomeOpening 共用 ConversationReveal 的累计时间，关闭时沿原 StopTyping/Deactive/Unref 路径停止。
- BuildingInteractiveModule.TriggerSetEntranceBubble:583–603 根据当前未完成主线的 BuildingType/NPCTalkID 与气泡实际点击创建任务对话，其回调才提交 TaskFinishTalk。GuideStoryController:272/500 在灭火后提交；585 在实际移动和一秒救援倒计时后提交。引导对话消费方没有直接操作任务完成。
- dialogue/prepare.py 生成独立暂存 Excel 和 manifest。tools/recruit/verify.py 对照 5 个任务、6 行原组序、方向、立绘路径、名称与内容。evidence/export3.log 记录 19 行 RecruitDialogue 导出校验。evidence/dry.json 是 Play 专用 CLI 拒绝，setup-error.json 是结果路径错误，后续通过 MiniwowConversationSetup.OnUpdate 的绝对 resultPath 请求，dialogue-True.json 预演、dialogue-False.json 正式保存成功。已查原生预制内 3031001 绑定及两张实际导入图片 SHA256；此处没有记录运行时或独立通过。

## 最终配置补记

原 UIConversationView.ShowLine 传入 CharacterImg，UIUtils.SetGLoader 直接拼 Assets/Data/UI/。第二轮后用同一原清单和 tools/prebattle-fidelity/recover-assets.py 获取缺少的五个 fullbody 包，其余三张复用工程原件。最终 RecruitDialogue 除已冻结的战败结算 3046 外均使用 Widgets/Recruit/FullBody 对应 PNG。dialogue/manifest.json 记录八个原始文件、一个 Guide 附图的 SHA256 与落点，dialogue2 原生制作通过，覆盖上文早期 CharacterIcon 复用记录。主城其他系统的同名图标未替换。原 Guide 图集只找到了 hub_bg_28，仍未找到 29、30，未以其他图片补位。
