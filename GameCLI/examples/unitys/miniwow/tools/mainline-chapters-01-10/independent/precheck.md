# MW-034 与 MW-054 独立静态预检

2026-12-14，HEAD 1464eb3c96b43ec5e1dba4bd82552664d87393e8 加未冻结工作区。仅静态预检，不占正式轮次，不签收、不操作 Unity、不读取或写入用户存档。实时只读 tasks-db.mjs --get MW-034 返回 planned，定义 5e75229b754dd6a461db7308dad1c7344d7cfc6b2662f448de436e59dc918ea1，四项为 61082、60859、61088、60869。历史 MW-077 状态不能代替本次入口、自然交易和重启证据。

## 有影响的发现

1. 原 Zombie/PlayerProxy.cs 235–266 的 OnFeatureUnlockNotice 对 ShowPopup 的响应 ID 合并打开 Main/FeatureUnlockPage。UIFeatureUnlockView.OnShow 逐个放功能图标与名称，点击 BlurBG 关闭。原 tbfeatureunlock 中已使用的 60217→1030、60329→1005、60432→1014、60756→1028、60972→1006 和 1008 均要求展示，UnlockGuideID 均为 0。预检时产品 Systems 未检出对应消费、Assets 未找到该页面。开放资格与可见反馈应分别核验，若无已批准差异，UI 对齐尚缺此项。未取得原服务端通知批次和精确时点。61194 对应的邮件、首充、游戏圈不据此扩大范围。
2. 初检时三店交谈没有按 Zombie/UIBuildingEntranceBubble.OnTalk 先转向、收箭头。已向开发反馈，静态复看修订后的 UIHomeBuildingEntries.VisitShop → ShopEntrance.BeginTalk → HomeScene.FaceResident 已按居民入口世界点转身，并在 Send 前隐藏箭头。手动背向靠近与导航到达两条实际点击路径仍待运行。
3. 原 GuideManager.Navigation 在已处触发区时显示箭头即 CompleteStep，产品 RecruitSystem.OnNavigationFinished 等到真实点击并加载 UIRecruit 才 CompleteNavigation。61082 与 61084 共用 1023003→1023004，后者目标为装备页 upgradeBtn。交谈时该页未打开，需核对原弱引导重试、取消、后续是否残留及人工操作是否被挡。该差异不能凭绑定静态判为流程卡死。

## 静态交叉核对

- 以 research/config-study/tables/tbchaptertask 数组为准，逐一比对 propTask.xlsx 与 TaskChapterConfig.bytes 的十组顺序及后继，章 7 从 60972 起，章 10 以 61194 收尾，NextChapterID=0。逐条比对原 tbtask 与 Excel 的原条件类型、目标值、JumpType 和 NPCTalkID，另核导出 TaskConfig 的上述字段、GuideConversationID、奖励 ID、数量及顺序，63 条匹配。tbtaskunlock 没有这 63 个 ID。按用户后续意见保留 60003、60004、60112、60113、60114、60218 自动领，其他领取需实测。未据此签全部参数、业务或到账。
- 原 Zombie/StoryManager.GetCurrentUnfinishedMainTaskID 先排除待领，再按章内首个进行中任务，BuildingInteractiveModule.TriggerSetEntranceBubble 核建筑与交谈。ConversationManager.GetConversationList 按原组行序，UIConversationView.ShowLine / EndConversation 最终回调 TaskProxy.RequestTaskFinishTalk。本地 RecruitEntity.FindStep 另核建成、前置和未提交，HomeResidentGuide 对未建成店走修复，已建成交谈走 RecruitSystem.OnOpen / OnContinue。TaskProxy.OrderTasks、UIMainView.OnClickTaskBtn、UIChapterTaskView 的领取与前往分支用于比对。未把原协议视作离线执行证据。
- propRecruit.xlsx 和导出两组分别为 60016 / 60980 / 3039 / 3039001 与 60003 / 60859 / 3040 / 3040001，均要求 1 级且 AutoClaim=0。原 tbconversation 两行方向 0，珠宝匠原路径确为 Conversation_diningcar。两张立绘 SHA256 前缀 d8c9c750c4b0、3c65ef053410，匹配 shops/dialogue.json。沿 WidgetSpritePath.Resolve 检查 21 条导出立绘文件都存在。原 TalkButton 78×77，hub_button_15_1 原图及正式图哈希同为 c404c43c5884 开头，三处 prefab talk GUID 均匹配 d9ffd989bdda4fa42a55c466215bdcab。3030001、3033001 的 29/30 为用户批准的本地生成附图，与 illustrations/assets.json 哈希一致，UIRecruit.prefab 各含一次对应 GUID，仍待实际成像。
- BlacksmithEntity.CountEquippedHeroes 按已拥有英雄去重，检查真实穿戴实例的配方阶、品质下限和指定槽。原 ForgeProxy.SellEquipment 发实例及英雄，本地需实测预约、柜台到账、属性消费、三槽不互覆和失败回滚。未验证持续掉落与金币闭环。
- TaskSystem.InstallTasks 在 Restore 后 AdvanceCompletedChapter，TaskCollectionEntity.OpenChapter 仅在原章含 60756、全领且直接后继匹配时复用配置列出的既存代表实体。DispatchCapabilities 另需当前章仍是无后继末章，正式 6→7 不重复派发。RestoreSnapshot / TaskEntity.Restore 保留 progress、status、forgeBaseline 和 forgeCarry，ActivateForge 只补缺失的活动基线。ReconcileRewards 只确认已完成且经济有凭据的任务。第七章按章数组跟踪，Completed 先于 Active，旧待领代表可能先展示。未实跑第六章旧档、部分代表待领或已领、两键中断、重启及双镜像恢复，不得补造历史收据。

## 核查边界

漂移检查返回 stale，未刷新共享基线。复看 development GamePlugin.ReadConfigFiles 配置字段装配、目标 XEntityManager.QueryEntity、UISystem.OpenWidget 与 CloseWidget(Type[] / Type) 的回调及 loadingMap 取消。client/Library/GameCLI/MW054/export5.log 是导表记录，含 configuration-only 和跳过资源检查。compile4、console4、code4、architecture4 早于转向修复。复看同目录第 5 版，compile5 已等待结束，console5 仅 error 查询为 0，code5 与 architecture5 passed，逐文件 SHA256 比对当时的 390 / 476 个 sources 无差异。以上均为开发日志复核，不覆盖后续改动、所有警告、运行动态、Shader、视频、自然存档或正式验收。
