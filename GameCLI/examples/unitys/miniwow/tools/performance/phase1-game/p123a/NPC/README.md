# NPC 微测

只适用于独立 Windows x64 Mono 非开发诊断包。主操作者先验证独立公司标识、全新目录、检查点外部哈希与选库。此目录不含存档。

1. 在批次目录用 python -B NPC/micro.py 以当前 AuditProbe.cs 生成 NPC/AuditProbe.cs。也可导入 NPC.micro.patch 传入当前源码字符串。仅在隔离诊断程序集替换原探针入口，编译定义 AUDIT_ALLOC，加载已有 AuditAlloc.dll。不要同时开额外同步范围插桩。
2. 沿现有 run.py 的登录、检查、关闭遮罩流程，在热身后执行 micro。NPC/micro.tsv 是供主操作者复制到 run.py 同目录使用的示例。各诊断轮使用新标签。不要把该命令插入正式帧预算、页面或长测窗口。
3. 每条 micro 在同一主线程和同一帧冻结输入，按真实花名册顺序轮换，预热至少 128 次，每项测 10000 次。GetService 和 GetServices 交替读取真实医院、旅店。GetServices 的校验和取每组首个价格，另外导出全组字段和顺序。每次测量对早期 Player 用原 CapturePendingTaxes().Any 和 CaptureHospitalVisits().Any，A3 后有 HasPendingTax(int) 即选择该实例方法及 TryGetHospitalVisitTiming。费用包含委托调用和数组索引。control 留作测量开销参考，不做减法。A1 旧表达式与新分支的委托均在测量前建立。
4. 检查 notes.tsv 的 allocTest 状态、登录、遮罩、移动和错误。micro<step>.tsv 两端 new byte[4096] 都必须为 4128 B，control 必须为 0 B。ticks 用同表 hz 换算，GC 次数不代表停顿。未拿到成功记录和有效哨兵不得报告零分配。heroes<step>.tsv 为只读当前值、完整属性和下一星级预览的 JSON SHA-256。services<step>.tsv 为当前两设施实际结果。旧档与候选均不得修改测试输入。
5. python -B NPC/compare_micro.py <前目录> <后目录> 输出逐次结果，保留动态差异。须由主操作者另验硬件、输入 SHA、编译和运行参数。单进程三次属于重复采样，无法替代三个独立配对。动态生命、等待和交付差异要回查当时状态。没有装备、雕像或多笔税单的输入不能证明这些分支。

Roslyn 5.0 对含和不含 AUDIT_ALLOC 的合成源码做了语法核验。实际隔离编译和 Player 验证由主操作者执行。
