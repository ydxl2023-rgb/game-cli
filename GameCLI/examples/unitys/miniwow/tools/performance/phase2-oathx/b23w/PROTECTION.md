# 现场与回退

开工 HEAD 为 e9e442fc9397fc50db72ae8515766b76b4a5ee0a，暂存区为空。含未跟踪共 956 条状态。raw/status.txt、index、head 与 protect.py 记录实际起点。项目 20620、维护源 725、两端框架并集 1063、第一阶段差异 99、构建 280、原始证据 537、cfg23a 清单 73、async23a 清单 38 均逐项通过。原始输入见 raw/check.txt 和各 Bad.json。独立工程 D:/mwb23w/client 按四目录复制，改公司前哈希差异为零。隔离构建日志 D:/mwb23w/A1/log.txt。旧目录未写入。用户 Editor PID 73852 未操作。漂移检查仍为 stale，560 项中 205 项变化，不更新共享索引。

## 存档边界

开工偏好、原始备份、两处镜像与外部记录相符，正式库不存在。首次运行前 w30 的保护中止，未创建测试档。现有 Editor 目录在 14:10:36 新建正式库，现场 Editor 日志有 Play Mode 记录，未据此断言具体操作者。此时 A1 尚在构建。未恢复或改写个人进度。用项目 save_db.py backup 以 mode=ro 对正式库做在线双备份。数据库校验通过，版本 2，正式 profile 1，4 份报告，33 条收据。在线备份是独立快照，哈希与源文件分开记录。

|记录|SHA-256|
|---|---|
|开工及历史偏好|86ad2be692b2753e85ca0f5c831815b2a2f826a1a883c69a4b2de681b2f87866|
|新偏好及双镜像|a1823a469b20750520c4ec389bacf3f918e6ef0d619c1cefffcc6d896cf8764a|
|Editor 数据库源文件|240c21f771bbdb56af14baec42cde5b80c1edb3f6cbfed06b8f88682a1e4f197|
|在线快照及镜像|9024dde0174eae219e9e90a16ec997c035ed78190c83ca13000ff3e0d0fcdbd3|

新双备份分别在 C:/MWB23w/protected 和 D:/mwb23w/protected，独立记录 raw/editor-backup.json、w30before.json、renewed.json。每轮核对历史偏好、新偏好、数据库及副文件和备份，仍要求正式 Player 偏好不存在。任何变化先停止启动，按真实新状态复核。安全脚本仅用于本批次，禁止照搬旧值。选库仅接受 C:/MWB23w 下的全新标签和显式 restart。每轮保存 provenance.json、launch.json、game.log 和 verified.json。不得提交注册表、数据库和检查点。

## 参考与适配

development 的 GamePlugin.Update 先 RPC、实体、基类，Miniwow 无对应 RPC，保留先基类的运行顺序，另以配置状态约束实体和动态装配。两端按当前包方法核对，具体改动见组件报告。XRes.LoadBundleAsync 通过 XBundleCoroutine.Run 启动协程，LoadDependenciesAsync 登记反向依赖，IncRef 记最后读取，Unused 要求已过 autoReleaseTime 且引用非正，XBundleManager.ReleaseBundle 在包完成且反向集合为空时 Unload(false)，再从每个依赖移除自身登记。诊断通过 XRes.GetAllAssetBundles() 读取，不改变时钟或调用强制回收。52 包直接和传递图与第一阶段相同，无循环，共享字体、粒子无出边，登录只有字体依赖，闭包 7157096 B。

第 16 项仍有通用风险。XEventModule.Trigger 枚举 listener.events，Unsubscribe<T>(id) 直接 RemoveAt，无参泛型和 UnsubscribeAll 直接 Clear。回调内退订、同步关页导致销毁或卸载都可能间接改变集合。继续在既有生命周期边界成对清理，未改变派发或重入语义。单次 Player 未报错不能推断任意嵌套调用均安全。

## F26 收尾

隔离运行 ownerfinal 的前后保护检查与库完整性检查均通过。[复核记录](final23/review.md) · [F25 和 F26 增补索引](final23/measurements.csv) · [R24 批次索引](trim23/measurements.csv)。F25 仅为撤回的试验，F26 为当前候选。

## G6 收尾核验

实测结束后 closeout 及 G6 复验后的 confirmed 与保护锚点相符。正式库、既有偏好和双备份摘要均通过。项目 20,620 个文件中仅 17 个本批源码不同，维护端 725 个文件中仅 8 个本批源码不同。三份补丁反向 check 均成功。源码规则从 304 个 review 到 303 个 review，0 error，架构仍为原 11 项。git diff --check 检查了双端改动和进度文档，暂存区仍空。未运行恢复、清库或覆盖偏好操作。

原始运行索引 [measurements.csv](measurements.csv) 共 2,746 条，含 90 份按标签压缩的本机证据。raw/local-hashes.json 是收尾初次清单，补充审片后以 raw/close-hashes.json 为准。原始运行目录继续保留，个人数据库和偏好不在公开摘要中。
