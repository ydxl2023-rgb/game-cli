# MW-001 至 MW-005 开发复核

2026-12-30。基于 1cc5c2d1b 及本次工作树，原单范围按 PostgreSQL 开工 87 单快照中 definition、progress_notes、completion_evidence 核对。001～003 为 planned，004、005 为 in_progress。没有找到这五单各自编号的独立专项轮次。下列为开发自测，不新增正式轮次。保留 076 专项 3 轮及获批追加 2 轮，合计 5/5，见 [轮次原文](../../task-dialogue-guide-foundation/ROUNDS.md)。保留 025、009、015、054、052 和 SQLite 专项原结论，未借本批重开这些专项。

## 原条款、实现、证据和补验

路径以产品根为准。运行证据目录为 client/Library/GameCLI/Joint83030。原作方法位于 research/code-study/managed/decompiled/HotUpdate/Zombie，配置位于 research/config-study/tables。当前源码按 client/Assets/Scripts/Systems 定位。

|工单与验收条件|依据和当前责任方|既有证据与缺口|本次实测和结论|
|---|---|---|---|
|001 App 进入 Home 及返回登录|本地入口沿用 development RuntimeSystem.DoLoadAsync、DoUnloadAsync。MasterSystem.OnLoginSucceed 保留登录直到 OnHomeReady，OnReturnToLogin 经 Unload 再 OpenLogin|tools/login/independent-review.md 已核登录射线和取消。仅有历史重启不足以确认本次退出|174722-041b3 的 Session2 为 Town，Session3、4 为 Login Ready 单实例，Session6 返回 Town。Return 走 MiniwowSessionProbe.Return 业务事件。EnterClick 命中及派发见 click-1b76b5adba204480908a3b94462fff3c.json，帧 8109，最近视频 PTS 18.175031 s。175117-14254 重启后从登录进入，帧 114，PTS 3.504910 s。通过|
|001 释放无残留|HomeSystem.UninstallHome 取消引导、收回接收方、停止协程、关闭页面及销毁运行时。HomeRuntime.OnUnloadEnter 释放场景，ReleaseActors 清本生命周期所有的角色|tools/home/ACCEPTANCE.md 为旧场景，tools/task-system/unload-evidence.json 只证明任务退订|174722-041b3 的 Town2→Town3、4 角色 62→0，形象 3→0，访客和上下文 1→0，回 App。Opening3、4 影片、遮罩、场景、运行时、贴图全 0。Session3、4 input=false，重进 Session6=true。通过|
|001 职责对照|主体沿用 GamePlugin 表装配、Master 事件调度、Home 场景所有权、Actor 释放、Task 状态和 MiniwowStore 持久化|现有业务已具备，不重建生命周期|本目录新增离线实测、配置双导、字段来源和矩阵。开场演出调整归主端。无本目录发起的客户端或资源依赖改动|
|002 初始字段来源|[initial.csv](initial.csv) 逐项列出 61 个村庄根字段及其叶值、界面 profile、任务与开场，集合默认值归产品模型。初始建筑级别表为空、无所属英雄、英雄金币 0、营地等级 1、初始地区 1、任务 18 个 Active、开场无键读 0 Movie 且水 0|025 的 fresh18、economy 见 tools/chapter-one-closeout/acceptance/SUMMARY.json，历史只对账部分资产|[check.log](check.log) 的 initial 行取自空库正式 HomeVillageEntity 构造后导出，任务数组和首项实测。开场无键实测，Movie 和初始水量由 MiniwowStore.Opening、Opening/HomeOpening 构造核对。通过|
|002 退伍金与初始金币|tbtask 60101 描述“使用退伍金修复医院”，奖励为修后 70001×20。60001～60004 的奖励数组均空。原游戏服务端首笔发放未取得|tools/opening/FIVE-TASKS.md 记录本地 19000。不能从对白推导服务端数额|[references.log](references.log) 的 Home.xlsx SHA256 匹配 Home.json.sourceSha256。HomeEntity 只传 profile.gold 至 HomeVillageEntity，VillageSetting[1].GoldID=70001。另有 ShopEntity.Advance 按 ShopSetting[60019] 发刷新物 70049×1。新档仅这两项，gem 4262 是界面预设，70008 实账缺省 0。没有额外退伍金。通过|
|002 权威来源及可执行初始化|本地单角色 SQLite 是持久化权威。实体按配置开档，profile 其余字段不转换成背包奖励|原作 TaskProxy 请求服务端，无原服务端初始快照|[FoundationChecks.cs](FoundationChecks.cs) 的 new 用例在独立空库执行，实际读正式配置和构造逻辑。通过|
|003 首章 18 项顺序|tbchaptertask[1].TaskId 与 TaskChapterConfig[1].TaskIDs 和 TaskCollectionEntity.OpenChapter 对照|054、076 后继覆盖需按现表重算|[references.log](references.log) 第 1～18 位逐条含原文、奖励、双入口和 NPC 对话，60112～60114 在 60107 之前。空档实体逐项同序。通过|
|003 引用与分支终止|tbtask、tbguidetask、tbconversation、tbbuilding、tbitem 及 TaskRewardDisplay。两条后继按原 NextID、FNextID 递归，检查环与动作参数|tools/task-config/README.md 明列非首章既有 5 个断引|[references.py](references.py) 验证 22 个不同节点，44 条边中 37 条终止，余 7 条均有后继，无环。4 种奖励对应 7 张图标及品质框 SHA256。完整表原 10003、10008、10014、10020、1028007 五处仍断，不在首章，支线归 081。未宣称全表无断引。通过首章|
|003 导表可重复且不改参考|development GamePlugin.ReadConfigFiles、TryGetExcelFields 按 public static readonly 的 IConfigData.GetName/GetData 绑定。产品采用现有 e2cs，数字 ID|导表脚本已有工作区修改，未安装或覆盖输出|[export.log](export.log) 26 份产品 xlsx 两次临时导表，457 项数据和源码字节一致。仅未安装的临时 dlls/Config.dll 不同。6 份 Task 配置与正式数据 SHA 一致，20 份 development 配置源表无变化。tools/task-config/verify.py 全表字段往返通过，保留已批准 62202 差异及原五处断引。113 后继仍为 0。通过|
|004 匹配条件|TaskEntity.Apply 校验身份、类型及参数。TaskCollectionEntity 按活动条件索引派发|tools/task-system/rules-evidence.json 对应 40 项规则，含错误英雄、正确英雄、幂等|新程序集读取合法待领档，错误任务和错误类型均未更新，另 18 个新档未完成任务全部拒领。通过|
|004 发奖一致、防重和异常|TaskProxy.TaskReceiveRequest 按服务器响应展示，状态 2 记已领。本地 TaskEntity.Claim 锁重入并 finally 恢复，HomeVillageEntity.Grant 经 Candidate、Commit、MiniwowStore.SaveVillage 同步写入，再发布|076 独立第 5 轮 HUD 60432 同帧两击间隔 13 ms，76001×30、76002×15 各一次。原证据欠真实事务故障|[check.log](check.log) 的 61428 原余额 116357，无收据。缺接收方、拒绝、重入、抛错均不领取。正式 Grant 写后触发 SQL ABORT 和 COMMIT 延迟外键 787，两次逐值比对全村、任务均回滚。重试 +2000，重复领取拒绝，重启后 118357，唯一收据。通过|
|004 待领优先及数组顺序|UIMainView.RefreshTaskCom 按 TaskId 先查 status 1 再查 0。TaskCollectionEntity.GetTrackedTask、GetChapterTasks 复用顺序|历史单元 60004 后发先领。新版本需同时验证真实档|新档 60001 首位，历史档 61428 同时位于跟踪和任务页首位。通过|
|005 重启保持进度、已领状态|TaskCollectionEntity.RestoreSnapshot 校验后重建，持久化业务数据，不保存输入、运行时和显示对象|tools/opening/interruption-evidence.json、076 第 3 轮 8026 对话唯一、025 save-integrity|174722-041b3 phase-2、6 及完整编辑器重启 175117-14254 phase-0、1 同为 60001 Active、CarryWater、10。旧档三键导入后全部任务结构逐值相等。通过|
|005 领奖后重启不再发放|任务状态、资产和收据在一次 SQL 事务提交，初始快照与显示层分开|076 第 5 轮同帧两击后重启，SQLite 专项 tools/sqlite-save/RESULTS.md|61428 另启独立 Mono 进程，Claim 返回 AlreadyClaimed，70001 保持 118357。镜像恢复再启动仍相同。通过|
|005 旧档迁移与损坏恢复|MiniwowStore 在临时库导入三键并校验后发布，拒绝损坏，不自动回退旧键|旧 SQLite 专项含 v1→v2 与强杀。正常重启不能证明损坏路径|本批损坏旧 JSON 触发 JsonReaderException 且未发布数据库，恢复合法三键后导入 v2。另复制已关闭隔离库截断至 128 字节，开库拒绝，使用原完好隔离库恢复，校验 SHA 后再进程重启。通过。恢复由隔离维护脚本显式执行|

## 复现与边界

使用 pwsh.exe 7.6.9，在产品根执行以下命令。证据为开发者采集和分项自测，正式判定由独立验收负责。

~~~powershell
python -B -X utf8 tools/joint83030/foundation/references.py
python -B -X utf8 tools/joint83030/foundation/export.py
pwsh.exe -NoProfile -File tools/sqlite-save/compile.ps1 -Variant foundation83finalUi
pwsh.exe -NoProfile -File tools/joint83030/foundation/check.ps1 -Variant foundation83finalUi
python -B -X utf8 tools/joint83030/foundation/initial.py
~~~

离线测试通过项目 Mono x64 运行，MINIWOW_OFFLINE 且 MINIWOW_SAVE_DIR 每次新建。输入为 [check.log](check.log) 中带 SHA 的 assisted 历史检查点，曾有早期资源辅助，只验证既存合法待领奖记录与事务，不用作自然经济结论。未写任务进度、收据、基线或业务完成状态。配置按只读字段反射绑定，ExploreEntity 注册只在离线工具跳过依赖 Unity 帧的编辑器日志。当前 Oathx SqlDatabase.Transaction(Action) 委托给泛型重载，BEGIN IMMEDIATE 后提交失败会检查原生 AutoCommit 再回滚。两种失败均使用隔离库测试触发器，不修改客户端。源码漂移 560 文件 stale，未刷新参考基线。环境只有 .NET 10，导表使用 DOTNET_ROLL_FORWARD=Major。重复导表只临时截获 verify.py 写出的校验摘要，避免覆盖历史文件。

时序按视频 manifest.capture.inputStartUnix 与点击 stamp 换算后对齐 capture/video-timestamps.tsv 最近帧。174722-041b3 片长至 PTS 28.547299，175117-14254 至 12.004554。以上为射线和账本复核，独立媒体审查另见主报告。

## MW-006 完成任务条扫光补验

[原始未完成项](../../prebattle-fidelity/DETAILS-20261201.md)第 40 行只交付完成态背景和绿色文字。复核 UIHome.prefab 的 TaskCompleted 原先没有子节点。本次基于项目原包、已提取素材及同版本缓存还原。执行 `python -B -X utf8 tools/joint83030/foundation/highlight.py`，见[采样、原文件哈希与正式预制体检查](highlight.txt)。

|核对面|原作依据|本批实现和验证边界|
|---|---|---|
|显示条件、顺序|UIMainView.cs:213～215 将 ef_ui_shaoguang_renwu_01 挂在 taskBtn.effect，RefreshTaskCom 依 taskMeta.status 设置 status。Main/TaskButton 1pyb9685/lhvt4v 的背景 n1 和 effect 均为 controller 0 页 1，层次为 n0、n1、effect、descText、valueText，无组件 Transition|MiniwowHomeHighlightSetup.Install 在已有 TaskCompleted 下静态挂唯一 HomeTaskHighlight，随 UIHome.InvalidateOpening 的 Completed 状态启停。340×62 转为 510×93，子节点全拉伸，raycastTarget=false，Maskable=true。图层在进度文字后，随页面销毁，不在运行时查找或新增对象|
|主扫光|原包 ParticleSystem -2550707583253671141，单粒子 1.5 s，透明度 160→255→160，峰值 30840/65535。根比例 156，局部 x=0.073，宽 2。ef_mat_aperture_28 的 _MainTex 为 ef_ui_renwu_1，_Tex2 为 ef_tex_mask_13，掩码角 100°，速度 0.55 周/秒，强度幂 2|HomeTaskHighlight.OnPopulateMesh 以源图横、纵透明度剖面分别求衰减和扫光，1.818 s 扫动一周期，父节点激活时重新计透明度寿命。相位取材质同类的全局时钟。采样脚本逐项检查 32 个横向样点和 32 个纵向样点|
|叠底与边缘|原 3254794591355455947、-12960987033888196 为 20 s 循环静态粒子，初始 alpha 分别为 114 和 137。其 Sprite 是 ef_ui_shaoguang_renwu_01_1 及 _2|DrawPlate 取第一张图边框的 19 行剖面及第二张底色透明度 179，按边缘渐隐。两层长期不移位。使用项目已有 MaskableGraphic 与 VertexHelper 模式，参考 BattleMemberMask.OnPopulateMesh。未加入额外图包、材质或动态加载|
|文字与差异|valueText GearColor 页 1 为 RGBA(79,236,24,255)，描边 (45,33,19,255)|已按原值由 #4BD52D 改为 #4FEC18。括号内空格已按原作补回。原作分立文字、图层 Additive 与 Alpha Blend、粒子 XY 及姿态，与当前合并任务文本及 UGUI 顶点颜色混合存在实现差别。静态层采用剖面近似，非逐像素匹配。实片和文字遮挡、射线、领取后消失核对以主端采集及独立审片为准|

提取工具只读来源，临时反序列化中间件位于 client/Library/GameCLI/Joint83030/highlight。正式源码和预制由独占操作者接入。此处原图采样与绑定检查不替代动态签收。
