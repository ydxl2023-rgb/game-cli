# MW-076 交付及验收索引

**MW-076 基础范围已结案（done）。** 用户在第五轮后确认拆分。依据[独立合并结论](independent/round05.md)签收已验基础用例，原整系统未通过结论和五轮上限不变。未验项与外部玩法见[延期清单](DEFERRED.md)，全主线联验转 MW-057。

 HEAD 1464eb3c 工作区集成，保留 MW-077 等既有修改。未提交、推送或发布。未修改 114 章的开放范围，未进入集中配表。独立验收只对有证据的路径签认。用户追加的第 4、5 轮均已执行，第 5 轮后停止。

## 追加专项结论

- 第 4 轮 7 组运行，5 组通过。第 5 轮修复后仅复验 HUD 同帧连按及旧治疗档对话，两组运行通过。完整验收事实分见 independent/round04.md 和 independent/round05.md。用户档保护与恢复各轮分开核验。
- 主城按钮带入原任务 ID 及显示状态，同帧刷新不再将连续点击传给后继。真实随机发现 201001 已验证命中，取消手指后更换为真实行走并确认对话。五个主线保存点均有自然业务操作和重启结果。8023 医院修复、8024 旧治疗实际恢复、8025 旅店修复、8026 村庄升级、8027 招募。
- 读档先检验完整收据，再发布集合。使用编译后的真实程序集，在独立进程验证 60435、60753、60756 实际经济收据已到账但任务状态未确认时的幂等补偿。临时在独立进程启用源表第 6 至 7 章连边，验证五个任务实例承接，未修改产品开放链或用户档。具体范围见 checks/README.md 和 evidence/checks04.log。
- 16 类外部条件、64 个任务位置明确延至所属玩法。已把强制联验要求写入 13 张玩法工单并按正式流程同步，验收要求见 DEFERRED.md 和 matrix/deferred-targets.csv。46 个未匹配键中，45 个关联外部玩法，剩余 1 个是原选区流程无调用的难度确认。三者不可累加。两张附图仍缺原件。未给未知键绑定其他功能。

## 机制和可直接配置的范围

|范围|交付及可配置项|证据或限制|
|---|---|---|
|任务|TaskCollectionEntity 按 TaskChapter.TaskIDs 顺序派发和跟踪，完成待领奖优先，章界按 NextChapterID，已领状态留作防重。正式后继可原位接收此前已发的代表任务。|第一轮 60432，第二轮 60435 及 60756，未开启第七章做模拟。|
|条件|沿用 TaskEntity、VillageTaskObservations 和各系统提交后的绝对值。当前上阵人数和穿戴人数可回落，历史累计防旧值，31 个 ForgeAnyEquipment 保留激活基线与旧档进度。ListParam 只按现有单项 Id、Num=0 及实际售出装备记录处理。按区域品质胜场支持品质 0 汇总。|matrix/conditions.csv 的 baseline 是实施前状态。随机副本胜场及税收沿用 MW-072 已采用的累计口径。没有从原客户端推定服务端未提供的多元素列表算法。|
|手领|整批先在村庄副本校验，背包、自动使用、英雄归属与待展示、经济收据一起提交，领取中防重入。主城场景、章节弹窗、英雄激活顺序分离。|SAVE.md。已核普通双物品、金币、英雄 138。三种 GiveTotemEffect 缺 MW-044 消费者，拒绝整包。|
|主城及章节|独立入口、任务进度、待领/前往、刷新、返回和复开。章节预制按 Task 原组件制作。任务行内横纵拖动分发，后续章用五个物理行按滚动位置复用。普通物品和英雄预览只读。|ui/layout.json、reward/README.md。第二轮四种高度与安全区、偏移和实例复用。圣印预览未交付。|
|对话|按组与原节点顺序取说话人、文本、方向、立绘和附图，逐字、补全、跳过、完成回调。五个任务完成入口以毫秒延迟调度，打断保留待播，确认后保存组号。开场救火、救援、哨子、建筑交互各自判定业务结果。|DIALOGUE.md、dialogue/manifest.json。原表 53 组 61 行全为方向 0，没有选项树。不将全部原行视为已铺内容。|
|引导|保留 TaskGuideRunner、ITaskAction、TaskFingerAction、TaskGuideTarget。GuideFinger 等待真实目标，按绑定更新路径和遮罩。Wait、Navigation、ShowMain、Conversation、OpenUI、SelectExploreArea、Tips 交对应消费者，取消后迟到回调不改新动作。区域定位仅改已解锁当前区，锁区保持原值，不写手动选择次数。|GUIDE.md、PAGE-TARGETS.md、matrix/targets.csv。首领 List/2 实点及释放，101003 点击前已选中，不能证明切换。制造 76002 实点来源后 1000017 打开地图。|

## 表、方法和业务消费者

- 入口为 REFERENCE.md 和 matrix/README.md。原表与已有 Excel 复算见 matrix/build.py、summary.json。114 章 754 位置对应 positions.csv，43 类条件关联 consumers.tsv 的真实观察和工单。空、一、二、三、列表分别为 141、512、28、71、2。奖励 34 种见 rewards.csv，61 行对话见 dialogues.csv。
- 285 直接入口到达 1107 个节点。GuideFinger 817、Wait 245、Navigation 26、ShowMain 10、Conversation 5、OpenUI 2、SelectExploreArea 1、Tips 1。5 个 NeedSave 都是完成对话，原条件均为 true，未见正失败边。guides.csv 按 main 区分主线，entries.csv 包含道具 194 条跳转中的 109 条共享地图、非主线任务与其他上下文。80 条功能开放无正 UnlockGuideID，6 条任务开放均是支线，另 15 条 TbGuideTrigger 不混用。
- 151 个主线手指路径中，42 个有预制字面量，涉及 310 节点。63 个符合动态绑定格式，涉及 425 节点。46 个缺匹配，涉及 82 节点。格式匹配不等于业务可达或点击通过。详见 targets.csv 的路径、类别与节点 ID。静态和动态均须有对应玩法、开放条件及真实对象。
- 正式源表为 config 下 propTask、propCommonText、propRecruit，语言由项目导出维护。tools/town/export-scene-config.ps1 日志见 evidence/export10.log。预制和素材原生装配见 evidence/chapter3、reward3、map1、pages1、dialogue2 的 True 预检和 False 制作记录。未使用文本编辑生成代码、bytes 或 Unity YAML。

## 必须留在基础系统的缺口

- 16 个外部条件逐条查 consumers.tsv。MW-036/037 需要礼包、每日任务真实打开。039/040 需要签到、成长试炼领奖。042/053 需要竞技场实际参战及独立计数。043/047 需要圣印塔挑战与扫荡结算。044/045 需要圣印授予、装配和扣料强化。048/049/050/053 需要领地采集、资源点、秘境、战役、祝福、抢夺和助威回执。上述页面、事件和条件不能靠配置替代。
- 仅第一区有当前固定首领内容，后续区绑定依赖业务。未动态覆盖区域 20、部分主城页签、活动、领地、宠物、玩法入口及完整装备引导链。19 处 ExploreDifficultPage 确认节点未找到原调用方，原大地图选择直接转场，未虚构页面。非主线上下文原表断点和缺入口见 summary.json。
- 后段 NPC 3039、3040、3049～3052 缺完整建筑联验。Guide 的 hub_bg_29/30 在现有原图集中未获对应图片。全表唯一强手指 8021002 在主线外，主线 817 个手指均为弱引导。强制输入策略、重入和迟到回调有隔离方法或编译指令证据，未以生产程序强杀、磁盘异常或伪造业务来制造现场。损坏档、全部业务观察和所有动态场景仍缺完整自然证据。未将未验证分支标为通过。

## 轮次与原始证据

唯一台账 ROUNDS.md 记录五轮范围、时间、缺陷及集中修复。独立验收报告及复算结果为 independent/round01 至 round05 的 md 和 json。候选冻结文件为 evidence/candidate01～05.json。最终自动检查读取 code10.json、architecture10.json、compile16.json、console16.json。规范检查 390 个源码文件、8096 个成员具备注释，架构检查 476 个文件 14 个系统。项目历史 review 提示不等于零提示。

原始文件相对 client/Library/GameCLI/MW076，逐文件 SHA256 见 evidence/raw-index.json。各目录 unity.jsonl 为原始 CLI，编号 JSON 为业务、页面或点击结果，原片在各 *-window-video/capture.mp4，时间、封片和帧时间分别看 *-capture-time.json、*-manifest.json、*-pts.json。用户档及备份不复制进本目录。镜像和恢复查 protection.json、restoration.json、final-editor.json、final-console.json。

|目录|可追溯范围|
|---|---|
|20261214-081326-preflight、20261214-082016-branch-check|工具预检，包含受控异常封片、HUD、真实 DTO、英雄分支和安全区。未当正式签收。|
|20261214-082412-round01|026～045 原章节入口、前往、铁匠交互、待领、手领、76001 +30、76002 +15、收据唯一和重启转 60330。098～110 正常 8026 确认。|
|20261214-084103-round02|010～018 滚动复用，030～052 地图及首领，053～066 来源，077～102 章界，112～115 待播和恢复。resume 残片不采信。|
|20261214-085013-round03|英雄气泡外点击和手领、原立绘及恢复前后分片。|
|20261214-090814-round04|HUD 连按暴露缺陷，替换、真实随机发现、医院 8023、旅店 8025、招募 8027。治疗旧百分比断言未通过。|
|20261214-091619-round05|HUD 双击和正常再次点击、治疗 8024、确认和重启恢复。|

工单变更回读见 evidence/database.json 与 database05.json，保留 MW-007 和 MW-077 原状态。历史工单各自定义和验收额度不由本工单替代。
