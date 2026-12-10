# candidate02 代码规范独立签署 R3

2026-12-09。签署：**passed，限代码规范、职责、配置及迁移的已审静态契约**。实施者与审阅者分离；R3未修改产品、Excel、资源，未操作Unity、Play或存档。本签字不代功能或原过程/UI动态。

## 候选与差异检查

manifest `client/Library/GameCLI/HospitalSystem/candidate02/manifest.json`，SHA256 `ec3b0798d6e91e381a51b5ea86ed28732165fbd74c04537eb894bcc678f13cbb`。独立逐6819文件和6项绝对policyDependencies核实际字节/哈希，差异0；`candidate02-manifest-check.json`。

独立比较两份manifest（不只采用开发者delta），严格只改变 `MiniwowHospitalWorldSetup.cs` 与 `UIHospital.cs`；配置、资源、包和6项规范依赖均未改变，`candidate02-delta-verification.json`。candidate01的完整配置200/1050、原数据/六档/零秒/原图与历史语言保留结论因此可按完全相同依赖复用；原报告、原失败和阅读边界仍见 `REVIEW-R3.md`，不覆盖其候选01历史结论。

**价格预览边界纠正**：Python `original_price` 每一步强制float32的计算只作预览，不能作当前Unity/Mono实付的精确报价期望。R在candidate02实际用原表输入+原Mathf表达式核200级/1050报价，产品与Native原式0差异；其中首药等级46/103/105/131/132/134/136的Native值分别118/202/206/244/246/250/252，Python预览分别117/203/205/245/247/249/253，来自中间浮点精度/半值边界，不是产品公式偏移。R原件为其R195022运行的 `actual-all200-level1050-quotes.json`，R3未执行该运行。产品原式保持 `Mathf.RoundToInt(base * (1f + percent / 100f))`；原字段/源导出/恢复/时间静态结论不受影响，不修改冻结工具或产品来迎合Python预览。

## 当前规范和架构检查

独立重跑正式CLI，全项目code passed/237 sources/0 error（9项既有review）、Hospital passed/16 sources/0 error（2项共享入口review）、architecture passed/288 sources/0 error；相同当前 `oathx-code/13` policy SHA `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b`。

默认Editor不在style范围，因此再用相同现有CSharp检查器核两份医院原生作者：0 error，1 review。唯一OX015是停止Editor作者在医院专属父节点查现有制作对象，人工接受为必要原生制作；运行时UI没有该补找。四份独立报告的全部源SHA又逐项与当前源实核一致，0 mismatch。原件 `candidate02-code.json`、`candidate02-hospital-code.json`、`candidate02-architecture.json`、`candidate02-editor-author-style.json`。

## 关闭路径与两项缺陷复审

- **H-R3-01 closed**：世界作者多行evidence初始化与后续if已分组空行，当前Editor检查不再有OX018。仅排版变化，原制作行为/依赖不变。
- **H-R2-12 closed（源码契约）**：重新沿实际 `UISystem.CloseWidget(Type[]) → CloseWidget(Type) → FinalizeCloseWidget(!cache) → UIHospital.Unref` 审阅。Unref先检查本次VM身份，ClearProduction停本页progress、逐快照取消每个飞料句柄并ReleaseMaterialFlight；每次显式取得其VM并Unref/Destroy。随后在base.Unref之前倒序RemoveAt Products/Materials/Patients；当前VList.RemoveAt携带实际element发Remove，SyncScrollRect.Remove按ReferenceEquals(widget.GetVM(),element)逐cell Unref/Destroy，故Y排序不会误删。再解绑presentation按钮、base.Unref解除主VM/Metadata。Deactive复用同一个ClearProduction，不再把Deactive当作非缓存关闭必达路径。

这里新增一个窄的页内清理方法是复用两条真实生命周期入口的必要行为；没有创建第二取消代次、资源加载器、列表框架或业务账本。清理仅操作展示句柄和VM列表，不扣料、发药、改变自动开关/工作、治疗访问、钱包/库存/收入/任务或deadline。重复ClearProduction在句柄与集合清空后不重复解绑；Unref只处理当前模型。没有修改共享包。

上述是实际源码调用链复审；真实关闭飞料、非空三列表、冷图和再打开的运行结果仍须R/R2独立实跑签署，不以源码结论冒称已观察。

## 证据边界

读取开发者 `client/Library/GameCLI/HospitalSystem/candidate02-compile.json`、`candidate02-console.json`、`candidate02-assembly-coverage.json`：编译完成/isCompiling=false、错误Console0；runtime288/editor126无源晚于各自程序集。R3没有发起这些Unity检查，不将它们列为自身实跑；当前编译和运行真实性由集成/R证据承接。

代码规范类别无开放阻塞项。完整MW-065是否done仍由同候选的R功能矩阵、R2原过程/UI动态和用户原档精确恢复共同决定；本报告不代签、不引用early02作为最终运行通过。所有静态工具覆盖限制、旧绝对风格源不可用说明及candidate01报告纠正均保留。
