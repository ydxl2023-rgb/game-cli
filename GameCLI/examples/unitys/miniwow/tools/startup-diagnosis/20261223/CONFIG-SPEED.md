# 启动配置解析加速

**当前状态：已按用户要求撤回。** 用户反馈实际启动感觉更慢，配置阶段的独立测量未证明完整进入大厅有收益。本次并行解析改动已恢复为修改前的原始串行源码，以下内容仅保留为已撤回实验的历史证据，不作为当前交付或启动加速结论。

2026-12-23。用户确认重启后变快，要求继续加速。本次仅修改 Miniwow `Assets/Scripts/GamePlugin.cs` 的私有 ConfigBatch；未改资源、导表、业务数据、存档或 EditorSettings。

## 实现与依据

development 的 GamePlugin.ReadConfigFiles：按资源类型使用 Newtonsoft.Json 反序列化，按 IConfigData.GetName/GetData 对应 Excel 字段。
Miniwow 沿用现有来源选择、主线程资源读取、Task.Run 后台处理、严格 UTF-8、ConfigReader 重复键校验、完整发布与关闭失效机制。
产品差异是把后台逐表串行解析改为最多 4 路。低核设备按 `max(1, min(4, ProcessorCount - 1))` 降低并发。

每张表持有独立 serializer/reader 和结果槽；工作线程不访问 Unity 对象，不并发写入共享 Dictionary。
所有解析结束后按原输入顺序归集，沿用既有主线程完整性检查与发布。
错误仍由 ConfigBatch 捕获并经 GetTables 报告；取消后不归集结果，外层代次检查仍阻止旧任务发布。
参考源码漂移检查为 stale：560 文件、211 项变化。本次未刷新共享基线。

## 测量

在用户已打开的 Unity 2022.3.61f1 Editor 内运行，只读取正式 TextAsset 字节。
没有进入 Play、启动业务、修改 Excel 静态字段、强制 GC 或启用原生 Profiler。
143 张表、102291 行、57394543 B。配置来源与两端源码摘要在 parallel-provenance.json。

第一组候选实验为原串行副本、2 路和 4 路，每侧 3 次，交替次序。
中位 1837.62 / 796.67 / 540.33 ms，143 张表逐表序列化摘要一致。
该实验包含预热及其他进程负载差异，不将约 71% 当作最终收益。

正式代码首次复测出现单轮无收益，因此等待静态检查进程结束后增加双方各一次预热，再交替测量 5 组。
最终运行的是正式 GamePlugin.ConfigBatch，通过反射访问私有批次，基线是修改前源码的 SerialConfigBatch 副本。
全部时间只包围 Parse，资源读取、反射 Add、摘要计算不在计时区间。

|组|原串行 ms|正式并发 ms|
|---|---:|---:|
|1|1425.02|482.21|
|2|1159.40|501.33|
|3|767.99|462.01|
|4|942.64|478.36|
|5|796.16|513.57|
|中位|942.64|482.21|

本机配置解析中位减少约 48.85%。这不是完整启动到大厅的耗时，也不是打包 Player 或 Android 实测。
两次实验绝对值不同，反映缓存、JIT、GC 和外部负载影响；保留全部样本，不混为同一冷启动基线。

主线程普通 Editor.update 间隔观测：串行 46 个样本，P95 114.53 / 最大 162.15 ms；并发 22 个样本，P95 103.18 / 最大 111.78 ms。
这是后台 Editor 的更新间隔，包含其限频，不当成 Game View FPS 或运行时卡顿指标。
未采集精确内存峰值，也不声称其他设备必有相同比例收益。

## 正确性与边界

正式代码与原串行版 143 张表的逐表摘要全部相同，每轮均为 102291 行。
11 项坏数据检查：截断 JSON、错误表名、缺 data、null 行、非数字主键、数字等价重复主键、重复根字段、重复 data、尾随文档、非法 UTF-8、重复表。
每项 Parse 后 GetTables 均报告失败。开始前取消、解析中取消均未归集表。
这些检查直接针对正式解析器，不执行字段发布；既有发布、回滚和业务启动流程未改变，未重跑完整登录与大厅业务流程。

全项目代码检查 passed，0 error；条件编译等 review 仍需按目标平台人工核查。
架构检查 failed，仍为既有的 10 项 OXA_CONDITIONAL 与 MiniwowStore 引用 TaskSystem 一项，未涉及本次新增依赖。
检查报告保留规则版本、policySha256、排除目录与静态分析限制，不把代码检查通过当作架构通过。
检查器运行环境仅有 .NET 10，使用 DOTNET_ROLL_FORWARD=Major 执行既有 net8 检查器，没有安装或修改系统运行库。

## 证据与清理

parallel-experiment.json、parallel-first-verification.json、parallel-final-verification.json 保存全部结果和逐表摘要。
parallel-final-frames.json 保存 Editor.update 观测。
ConfigParsingBenchmark.cs.txt、ConfigParsingVerification.cs.txt 为实际执行源码；GamePlugin.serial.cs.txt 为 Git HEAD 的修改前基线。
benchmark.py 从固定的修改前基线生成一次性 Editor 工具，不把当前并发版误当串行版。
所有临时测试 C# 及对应 .meta 已从 Assets/Editor 移除，执行清理后的 Unity 编译与 Console 检查。
没有创建独立工程、性能构建或修改个人存档；原始证据仍需复查，按项目保留规则保留。

收尾 Unity 编译完成、Console error 0，编辑器停留 Edit Mode。git diff --check 通过。
剩余空间 C: 130.61 GiB、D: 101.43 GiB。本次未删除大型测试产物，计入本次回收 0 GiB；磁盘增量包含外部活动，不归因为本次清理。
当前证据均在 48 小时内或用于待复查问题，保留；先前 native23 未跟踪内容不属于本次生成，未操作。
