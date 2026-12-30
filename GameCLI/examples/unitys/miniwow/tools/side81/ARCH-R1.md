# MW-081 本批 R1 独立代码、架构与资源验收

**本项通过，未发现本批阻断缺陷。** 仅覆盖三条可派发支线及共用机制，不签整单、另三条生产者、实机性能或视觉一致性。验收者 arch81 未参与实现。只读审阅实际源码、构建清单及现场原始记录，未操作 Unity、数据库或存档。时间为 2026-12-30 北京时间 21:50:00 至文末记录。

## 候选与检查范围

两次运行已有清单比对 freeze.py R1，基线 cdf79081a，81 项均匹配候选 7783f05ff3289249c325c99a5b182c6219c43fad6de91d5deed61c17fb3b512d。临时 SideBundleCheck 及 meta 由主操作者管理。已查两级约定、Miniwow 规范和运行约定、共享开发规则、源码学习及工作流。development 漂移检查 stale，未重写。沿用参考 HomeSystem 生命周期和目标 UIWidget、SqlDatabase 契约，Miniwow 改用具名订阅、本地村庄事务和原有任务表。

以下源码定位相对 client/Assets/Scripts/Systems，原始证据相对 client/Library/GameCLI/Side81。

- code.json 全工程手写 555 文件，22 个候选运行脚本源哈希复核一致。候选内 OX020 仅 Hero/UI/UIHero.cs:944，无技能时不展示气泡。两项 OX017 为 HomeSystem 和 UIHome 的 UNITY_EDITOR 或 DEVELOPMENT_BUILD 既有分支，支线订阅及绑定均在条件外。两个 Editor 文件另查制作路径。console-last.json 为零条错误。
- architecture.json 原始有 10 个 OXA_CONDITIONAL。核 symbols.mjs 的符号展开与 symbols.json，无符号、Editor、Development、Offline、Editor+Offline 五组均 709 文件、22 系统、零问题。静态工具有条件编译、直接基类和生成目录边界，不能判断运行期调用。人工检查新增调用使用实体、事件及 Widget，无跨业务系统实例依赖。

## 事件、索引与事务

- Task/TaskSystem.cs:53–117、155、255–315 订阅与 UnsubscribeAll 成对，停协程、清引导及队列。TaskSystem.Side.cs:25–80 每秒判断日界，注册、村庄变动和领取时重查，变更通过 PostEvent 投递，无派发中改订阅。TaskGuideRunner.Tick 对缺失 1028007 用 ContainsKey 结束，TaskFingerAction.Finish 隐藏目标，TaskGuideTarget:138–164 解绑按钮和遮罩。
- TaskCollectionEntity.Side.cs:43–161 按配置表遍历建立六条定义，只纳入三种已接生产者，已派发按 ID 排除。按序头插，待领优先。GamePlugin 配置成功后安装实体，索引随实体生命期复用。TaskCollectionEntity.cs:383–418、486–535 排除主线广播、重建顺序、沿用原 ordinal。查询无闭包、全表复制或重复排序。成功业务提交才遍历支线顺序，现有上限三条，含已领条目，按活动、条件、Param1 过滤。此路径为离散成交，未接逐帧或高频进度广播。候选写入列表仅命中时创建。未实测 GC 字节、热重载或跨日边界。
- Home/HomeVillageEntity.Side.cs:39–95 依当前收据、地图、开服日等校验，触发奖和新任务同批提交。HomeVillageEntity.Relic.cs:273、Blacksmith/BlacksmithEntity.Operations.cs:252、Shop/ShopEntity.cs:761 在实际候选记录数量或商店类型。HomeVillageEntity.cs:1620–1649，Home/Storage/MiniwowStore.Ledger.cs:30–95 先写资产和任务，再更新已提交镜像并发布。旧状态、序号、进度不符会中止。TaskEntity.Claim 临时 Claiming 阻止重入，Grant 用收据去重，领取写 Completed 到 Claimed，支线不推进章节。目标包 com.oathx.sql/Runtime/SqlDatabase.cs:191–239 包含 COMMIT 失败回滚。复核 mono/fault-7b41913504c94860887bcbd1b50b1393 的 old、old-reopen、gear、gear-reopen 日志分别 27、5、9、3 条 PASS。

## 原生资源、绑定与持有

- Assets/Editor/MiniwowPageGuideTargetsSetup.cs:153–182 原生载入、保存和卸载，Side.cs:13–49、150 起使用导入器、序列化字段和 Metadata 生成。side-212703314-False.json 四项绑定命中四项，无问题。Home/UI/UIHome.cs:248、315、573 配对 Ref/Unref。UIHomeSideTask 清空奖励路径、校验点击身份，同帧防连点。目标包 UIWidget.ReleaseBinding → SyncImage.UnSync → ImageBinding.Release 释放原持有，迟到回调归还。UIHeroCard.Unref 关闭复用目标。UIRelicDraw:827–881 停播检查按请求身份隔离，StopMovie 解除三个回调及画面，只有完成事件提交。
- 对 */owners-*.json 逐份执行 live.inspect，59 份均通过，均只一份 Home 与支线组件。独立缓存重复预热 11628 次，现场引用前后一致。213947、214333、214540 的结束快照通过 closed 检查，无目标业务模板、播放器、请求和效果残留。采样不证明全部瞬态或原生显存。
- 最终 bundle-check-a8051a30fcd64255bed2f5f0f574e6ad 的 inputs.json、result.json 和 bundle-dependencies.csv，Android 构建 125.997 秒。逐包独立递归 direct 核对 indirect、实际文件长度、去重闭包和环，109 包、8593 项、326009771 字节，无环。fonts、particles、common、guide、rewards 均无依赖，闭包分别 6477238、74911、25956366、221904、32978 字节。新增 TaskBar 材质、图片和 shader 全归 Home。Home、Hero、Shop、Relic、Actor 闭包分别 131721107、173518067、69615169、45244000、21300 字节。旧 b5690e3aed0645638bbe2c23b2508a7d 为摇杆排序调整前证据。闭包为文件量，未签 Player 运行内存。

结束 21:53:04，耗时约 184 秒。D 盘余 97.24 GiB，回收 0，当前验收证据保留。
