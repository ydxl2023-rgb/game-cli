# 框架移交与证据边界

本批止于 Game。两端源码及隔离包核验见 [文件指纹](packages-final.csv)。以下现象沿用现有框架复现。不得从业务侧根据观察到的增量强行扣减。

## Widget 资源生命周期

1. 在本目录 A2 下运行 python -B repro.py，输入及计数见 [离线记录](A2/repro.log)。两次预热保留一份。两个组件绑定同图后为三份，双方解绑后仍为三份，预期一份。旧回调在复用后被忽略，旧图仍多一份。VMHeroCard、VMBattleDeploymentHero 经 MetadataSyncFactory.SyncSprite 取得 LoadAsync 的消费者引用。列表复用、UIWidget.ReleaseBinding 进入 UnSync 时清图，缺少与取得对应的归还，迟到分支也直接返回。其他同类路径绑定均有风险。预热幂等本身已通过两端各九项复验。
2. [操作序列](A2/ui100.tsv) 在 113 章打开英雄，关闭后开始计数。反复开关，再以英雄进入布阵，按事件重复。对照 [逐键](A2/final100/keys.csv) 和 [清点](A2/final100/census.csv)，两页各多出 100 份 Prefab 引用，关闭后实例消失且 pending 为零。UISystem.LoadAsyncWidget 两个重载取得 GameObject，非缓存 FinalizeCloseWidget 解绑并销毁实例，未找到 Prefab 归还。另查 loadingMap 取消后旧回调的归还责任。完整增量不能仅凭调用栈静态分摊。框架复验应分别覆盖正常关闭、加载中取消、共享消费者、列表复用与失败重试。
3. SyncImage 与 SyncRawImage 中 Unload(obj) 使用对象名，加载使用完整地址。同名异址风险尚待框架层分别验证。与前两项分开追踪。详见 [行号和机制](A2/README.md)。

## 其他事项

- 沿用 [既有清单](../../audit22/STATUS-16.md) 的同步派发重入问题。本批保留同步派发，A5 固定的是任务候选遍历范围。没有重写监听器或复验框架全局修复。
- 原分包失败由项目标签引起。保留构建拦截及依赖卸载规则。空闲窗口包实例降至零，不能用该值抵消资源键持有增长。
- [长测](BASELINE-A.md) 记录启动配置读取及一次提交长帧。分别按配置装载、持久化与 OS 等待继续调查，现有证据不够判定为框架缺陷。未更改事务、配置格式或存档。没有启动第二阶段开发。
