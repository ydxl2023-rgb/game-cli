# 随机副本任务观察口径：原方法与产品差异

2026-12-06。仅只读研究和文档纠正，未改正式产品代码/配置/任务存档。

原作实际方法：

- `research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs:399` RequestTaskInit读取`ack.chapter.id/loop/list`；406–410清字典并逐个把服务器TaskMeta放进ChapterTasks，411读取finishedTaskIds。
- 同文件372–381 OnChapterInfoUpdateNotice在章切换时读取服务器chapter.list，直接替换ChapterTasks，再发RefreshChapterId。
- 同文件183–195 OnTaskUpdateNotice/OnTaskListUpdateNotice只调用UpdateTask；197起UpdateTask读取task.status/type，258–259直接以id替换ChapterTasks；status1时弹完成提示，status2加入FinishedChapterTasks。
- `zfoocs/TaskMeta.cs`仅有id/value/status/type/records，Registration只是协议读写。
- `Zombie/UITaskCom.cs:55`与`Zombie/UIChapterTaskView.cs:94`显示服务器`TaskMeta.value / CfgTask.FinishValue`；完成状态读TaskMeta.status，均不算计数。
- `Zombie.Table.task/EmptyCondition.cs`与`Zombie.Table/CfgTask.cs`只是配置反序列化。全HotUpdate搜索AssembleRandomBossTimes只有枚举FinishConditionType.cs:89=91，没有本地累计/激活差值计算。

因此当前客户端证据无法确定原type91在章节初始值是否保留历史总胜、清零或由服务端其他口径给值。60330/60437源配置都为“完成任意一次副本”、EmptyCondition、FinishValue1，只能证明相同条件和阈值，不能单凭其重复或枚举名字推断服务器算法。其他每日/成长任务也共用type91（80002阈值1、90076阈值40等），不把其中任一种任务口径推广至全部。

目标既有方法：TaskEntity.Apply只接受匹配条件/参数的真实绝对值、取min(FinishValue)且单调；TaskCollectionEntity.OpenChapter按原数组创建本章全部实例；TaskSystem.OnProgress遍历已派发实例，保存其真实结果。tools/task-system/README.md明确本地首版绝对观察和“是否累计由实际玩法事件决定”，不是原服务器实现。

M已依据用户明确要求“保留同Play新任务历史进度投影”决定沿现机制：本批ReportProgress把randomEvents.victories的真实合计作为独立condition91观察，只有有效终局总胜提交才增加；不把随机集结当胜利、不混固定passedStages/首奖或TaxTime。60437若在第五章派发时已由真实首胜累计满足，立即完成属于沿已有已批准产品投影的必要差异，不人为强制第二场或耗第二号角；不增加激活基线、任务ID特判或平行任务状态。这不是新的原服算法证据。

该修正也纠正A最初供给预检中的“第四/第五章各至少一场”假设：自然runner只对实际Active任务执行必要战斗，保留真实历史完成；第7名138若剩3号角，可选真实二人路，22%税每场下界净45，三次获胜至少135足够113装备。任何真实失败/取消仍耗费且不能挑seed或补资源，账本仍以实际报告为准。
