# 建筑升级条件名称窄补丁

只在 B 新目录准备。当前候选02由R独占，本包没有修改实际 client、config、冻结输入、用户档或Unity。M须等R归还租约后合并；本说明不是验收通过证明。

## 原机制与实际映射

原 PlayerProxy.GetConditionDesc：PassedBoss读取TbBattle.SceneName+BattleName+“通关”；GuildLevel读取“村庄达到”+TbGuildLevel.VllageName；ChapterTask读取“完成章节任务”+TbTask.TaskName。原UIBuildingPanel.Refresh以“升级条件: ”接红色desc。

核对当前BattleEntry的101001～101004：**TitleTextID**逐项精确等于原SceneName，NameTextID逐项精确等于原BattleName。AreaTitleTextID为“新生平原”，并非原条件需要的“霍尔山”，因此不能用于此提示。101004正确结果为：

`升级条件: <color=#FD2B2B>霍尔山4.林间岔路通关</color>`

GuildLevel2现HomeSettlement.NameTextID309102为“临时营地II”，精确等于原VllageName；现既有TEXT_BUILDING_REQUIREMENT309150已是正确原句及富文本。ChapterTask60220/60756/60860/60861现TaskConfig.Name逐项等于原TaskName“2-5/6-4/7-3/7-4”，既有TEXT_BUILDING_TASK_REQUIREMENT309161正确。医院原页面已经按这些名称解析，本包不改医院。

## 文件与合并

- `condition-description.patch`：仅UIBlacksmith.Invalidate的新增条件提示改为按PassedBoss/GuildLevel/ChapterTask明确分派，读取上述真实名称；Editor/MiniwowBuildingGrowthSetup只改一行新铁匠升级条件文字的默认颜色为原FFF5E4，供不在富文本中的前缀使用。原红色仅应用desc。无新VM字段、配置字段、实体状态或资源。
- `candidate/`为基于当前实际两文件的可审查副本；`manifest.json`保护实际基线SHA和候选SHA。若M有其他并行变更，只按窄diff合并，不能覆盖整个候选。
- `TEXT-CONTRACT.json`要求通过现Excel流程只修改既有`propCommonText.xlsx/CommonText`行，保留Alias TEXT_BUILDING_BOSS_REQUIREMENT与NumID92130154，Context改为`升级条件: <color=#FD2B2B>{0}{1}通关</color>`。两个占位分别是TitleTextID及NameTextID解析出的名称；必须和UI窄补丁一起集成。禁止手改生成语言表/C#/bytes。既有GuildLevel/ChapterTask语言行不用改。
- `SOURCE-EVIDENCE.json`保留原方法、各原表与正式导出表哈希、逐项比较及三类期望文本；`prepare.py`可复现，只在本目录输出。

M归还租约后：基线保护合并→正式Excel改既有行→导出→统一编译→PreviewUi取当前forgeHash→现ApplyForgeCost(hash)重应用铁匠页（该入口虽名cost，沿BindForgePanel也写本次requirement默认色）→UIBlacksmith Metadata dry-run/apply仍24字段。不要跑全ApplyUi，不改医院/场景/其他资源。实际条件栏宽度、富文本、角色/返回及Go由R在真实拒绝前置页复验；不能用本静态来源比较代替UI视频结论。

## 已做检查及边界

git apply --check通过；CodeVerify oathx-code/12零error，3条原有OX015均为Editor作者中的限定查找。没有Unity运行。本补丁只修展示，条件判定、passedStages集合、消耗与升级事务、事件时序和已提交状态均不改。

工具局限修正：首次B用openpyxl read_only=True依赖OOXML中未更新的dimension，读到714行并误报新语言Alias缺失；M已指出该维度不是实际cells上限。B改为普通模式只读加载、未save，实扫确认既有Alias/NumID及内容存在。相同源文件SHA无漂移；此问题不是产品源表缺项，不列产品缺陷。
