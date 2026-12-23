# 主线逐位复核

本次读取原始表、原版客户端、正式 Excel、已导出配置、产品代码和既有记录。运行位置为产品目录，命令为 `python -B -X utf8 tools/full-game-gap-audit/chapters.py`，依赖 openpyxl。输出 [754 位](chapters.csv)、[未来 425 位](future-425.csv)、[缺口战斗](chapter-battles.csv)、[未来引导节点](chapter-guides.csv)。章节表按原数组排序。first_all、first_future 标首次位置，后附总次数，condition_positions 为未来影响任务 ID。source_lines 是相对 client/Assets/Scripts/Systems 的条件引用线索，包含其他模式，实际主线以 consumer 和下述链路为准。evidence 历史路径相对 tools，未来为工单范围。缺口表的 room_path 对未建固定关按产品现行目录推定，对随机关读取 FightRule。资源存在不等同绑定或播放通过。

## 可以走多远

114 章共 754 位，43 类条件、5 种形状。Task、TaskChapter、TaskGuide 中已存在后续定义，开放链止于第 40 章 63825，40～114 的 NextChapterID 皆为零。按 40 章正常出口，目前可直接连续新增 **0 位**。TaskCollectionEntity.OpenChapter 一次建立整章实例，AdvanceCompletedChapter 要全领再查 NextChapterID。数组首阻与实际领取顺序应分开。下文说首四位是按表序做静态核算，不表示能先开放半章。前 329 位中，1～14 章自然 47、辅助再领 49（最初 4 项无独立物品回执），15～26 章 88 含历史承接 5，27～40 章 145 含辅助 78、接续 67。没有自然新档 329 连通证据。首 14 章已使用 continuous-01-14 的后续记录。62202 原跳转 1026001 对正式 1031001 是批准差异，见 mainline-chapters-15-26/REPAIRS.md。63501 的地区 4 与描述仍冲突。

保留 MW-052 原数组 418 位和 MW-057 末章 7 位。13 类条件的主因互斥统计如下，其他前提可重叠。

|首要状态|数|具体影响|
|---|---:|---|
|固定战配置与资源|146|胜利目标，需按地区先过中间各关|
|探索材料前置|145|目标等级有表，升级消耗的本区材料沿首通逐份追溯。地区 6 既有两份只够 3 级，尚需 5 份，地区 7～20 各 10 份。未声称没有其他来源|
|前置固定战|37|村庄 23 个目标有首领门槛，切图 14 个目标有前区终关和第 4～60 日门槛|
|随机战消费者|1|64221 对应地区 20，14 条候选均未启用|
|可沿用机制|62|塔 15（最高 565 层）、建筑 30（旅店医院最高 200 级）、采集 16、抢夺 1。依赖真实战力、时间、地图、经济与领地交易|
|打造基线待联验|31|均为三件，分属各自章内实例|
|末章独立计数待联验|3|助威、招募、竞技场三次各自独立|

329 位受战斗与资源直接或间接制约，另 96 位已有业务路径可接线，其中 34 位有专项核验，不能据此声称 96 位可单独自然通关。对 425 位未发现必须先新增条件类型的证据。脚本按逐位比对的字段未发现未来配置错配，未证明全部后续怪物表现和业务边界都无需代码。425 项奖励均为 70001×10000，非自动使用，NPCTalkID 和 GuideConversationID 均为 0，没有新的 tbfeatureunlock ChapterTask 引用。原 TaskProxy.UpdateTask 接收业务同步，TaskReceiveRequest 按弹窗或场景发奖，英雄单列。产品 TaskEntity.Apply 过滤任务、条件和参数，Claim 以 Grant 为到账前提，TaskCollectionEntity.ReconcileRewards 修复已到账未确认。后续经济必须逐项核收据。

## 最短增量

- 41-1 63826，BattleEntryEntity.Check 要前关。106008 后缺 106009～106012。106012 原场景 map_30，首领 50126，三路均胜。BattleSystem.OnFinished、HomeVillageEntity.SettleFight、ReportPassed 要实际结算。补到此处后 41-2 64263 的 HomeSettlement 17 需 106010 和 90000 金，41-3 63827 的 ExploreLevel 53→54 消耗 83101 一份，106012 提供。ExploreEntity.UpgradeLevel 还核当前区、开放、旧行和库存。
- 41-4 63828 需要激活后制造。前四位在以上补齐和 MW-051 联验后静态有路径，下一处 41-5 63829 需 106013～106016，首次缺 FightPlay 80028。106016 也供应 41-6。完整开放 41 需同时补随机 206005、206003（探索 4、5 级新非零权重），实际按区域与品质抽取，候选不可打不等于升级被拒。
- 补至 106024 的固定战与对应素材可继续 42 章，补至 106030 后可进 43 章，43-5 63839 需第 4 日解锁地区 7。之后按区域 7～20 分段铺常规战、随机战和供给。先核真实等待、塔钥匙、战力与地图开放。BuildingEntity.IsRequirementMet 以 MapId 对 unlockedAreas，建设并非只看等级。使用多条件筛选 future-425.csv 的 prerequisite、missing_battles_or_sources、random_unavailable 即可反查。
- 682 个固定关 BattleEntry 和 FightRule 均缺，另 198 个随机关这两行均有，ExploreRandomEvent.ConsumerAvailable 仍为 false。ExploreEntity.RandomEvent.cs:16 拒绝消费，抽取本身未据此排除。198 条均有未测高的战斗身份。两组共 880 条涉及 22 种房间键，按路径 20 种缺件，121 种模型路径为需求去重数。按 tbbattle → tbmonstergroup → tbmonster 展开，5456 个身份缺 FightModel，21 个 AttackPlayId 缺 FightPlay。所引非零 Skill 在 FightSkill 有行，仍要核动画、投射物、效果、结算、模型和绑定。上述资源数量不可相加。

## MW-051 与终章

建议先做 ready 的 MW-051 两配方和异常专项，沿用 MW-077，并组织 MW-073 同类资源。MW-052 仍有 MW-056 前置阻断。未实际派发 63828 时只能签相应机制证据。原 UIForgeView.OnClickForgeBtn 检查复制数量和配方成本，ForgeProxy.ForgeEquipment 发送 buildingId、forgeId、num，成功回包插入装备并播打造页；SellEquipment 用另一请求。原服务端计数体不可见。产品 BlacksmithEntity.Forge:679～720 在候选中检查容量、配方和持有量、扣料、按件生成实例与 forged 加 quantity。例 110001 每件需 76001×12、76002×5、70001×67，地区 1 随机 201001 材料池包含两项，另核实际来源和补给。TaskSystem.SaveIssuedTasks、OnRewardsRegistered → TaskCollectionEntity.ActivateForgeTasks → VillageTaskObservations.ReportEquipment → TaskEntity.GetObservedProgress，已存基线不覆盖，旧活跃实例携 carry，只累计超过基线的已提交件数并封顶。失败、取消前无新增产出，售出走 sold，重复上报同绝对值不加计。实际双击是否二次成交、扣费后中断、回档与旧档迁移仍须重验。equipment-system/DELIVERY.md 有 batch、边界和来源专项，非自然 63828。1041001 后续含交易手指，不以卖出作为打造。

|章位|真实提交与风险|
|---|---|
|114-1 64221|7000071 中 SelectExploreArea(20) 由 ExploreSystem.OnAreaPresentation 聚焦，不能替代解锁。BattleSystem.Search.cs 的 ReportSearchProgress 按地区历史 victories 求和，Param2=0 不限品质。文案写集结，现有同类验证要求真实成功，核是否继续按历史胜利或改为集结受理、是否独立起算，不能从文案推断服务端。|
|114-2 64222|采集 (-1,0) 通配；RecordManorGather 按本次获付资源点一次，工人数不放大。|
|114-3 64223|本人抢夺获付才写 ManorPlunderResourceTimes，不能以进入或助威替代。|
|114-4 64224|HomeVillageEntity.ManorPlunder.cs:673 他人领取、胜方为受助方且本人在对应助威名单。ManorTasks.RecordManorTask 只写活跃 ID，1073001 指向世界入口和 Tips，真实邀约与胜负另验。|
|114-5 64225|RecruitEntity.Dynamic.cs:506 RecordCallTaskProgress 活跃 taskCalls 按操作加一，与历史常规次数分开。核多抽、取消、购买失败和重启。|
|114-6 64226|ArenaSave.cs:230 结算胜负均加 participation，另按激活 ID 加 activeCounts。HomeVillageEntity.ArenaProgressFor 分流，拒绝重复结算需实测。|
|114-7 64227|与前 30 项同机制。全领后 NextChapterID=0 保持已领，启动 RestoreSnapshot 还原，见 40 章 R5 类比。原 UIChapterTaskView:74 仅说明剩余章列表计数。终局展示、循环、重置无充分原服依据，建议保留静止全领，不创建第二轮，待产品确认。|

未来双后继遍历共 704 个 TbGuideTask 节点，528 手指、164 等待、4 导航、5 回主页，打开页面、选择地区、提示各一。chapter-guides.csv 对照 prefab 的 targetKey 与动态键生成方法，仍需实点和生命周期取证。14 个切图的末尾确认键无同名产品目标，原 UIExploreBigMapAreaCom.OnClickArea:139 对已解锁非当前区直接 RequestAdventureSelectArea，LevelProxy:499 成功才更新地区并通知。保留原组件与实际调用差异，勿凭死键制作确认页。TaskSystem.UninstallTasks 停止协程、关闭页并清理引导；重开、取消、超时及迟到回调均未在此次研究运行。未使用正式验收轮次。
