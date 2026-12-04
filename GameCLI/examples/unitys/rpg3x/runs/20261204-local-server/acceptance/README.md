# LocalServer 独立验收

2026-12-04，`dotnet run --project Acceptance.csproj`：26/26 通过，详细结果见 results.txt。

从本目录运行。测试编译真实 Hero/HomeEntity/LocalServer/LocalHeroRepository、RPC worker、SQL 库源码，读取当前项目的真实 Excel JSON 配置，使用 SQL 包内原生 sqlite3.dll。仅替代 Unity Debug、XEntity 生命周期和 InitializeAttribute；配置静态初始化以文件加载实现。未操作 Unity。

覆盖初次建库和完整 Hero 图、默认输入和响应对象隔离、12 个并发请求唯一 requestId、GUID 重入/重开稳定、非法角色配置、旧存档及备份导入、旧文件不改、SQL 建立后不再读取旧文件、损坏导入无残留和原实例重试、未知属性 ID、28 位 decimal、插槽/技能词条/分解资源/opaque 扩展数据往返、实际关系表存储、HomeEntity 引用保持和原子 Apply/过期版本拒绝，以及 100 个请求后立即 Dispose 不悬挂。

每次测试创建独立 GUID 临时目录并清理，不读写真实玩家存档。HomeWorld/Unity 主线程、场景取消和真实游戏 UI 由主任务的 Unity 验证负责；此结果不代表 UI 验收。
