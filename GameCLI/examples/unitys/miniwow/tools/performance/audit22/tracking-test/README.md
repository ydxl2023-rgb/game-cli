# Oathx Core 埋点开关验证

Miniwow 和 development 的 com.oathx.core 均为 0.0.0。沿用 XApp 加载 XAppConfigure 后调用 InitAppTracking、再进入 DoCheckAppVersion 的顺序。两个包只同步 XAppConfigure、XApp 和 Sdk/XAppTracking 的开关逻辑。development 原有额外注册也经过管理器检查，业务代码和配置资产未改。

缺省 disableTracking 为 false。Miniwow 的配置资产和 CleanProjectSetup 新建配置时取 true，已有配置不被创建脚本改写。重新启动后生效。关闭时清除上次注册，跳过内置渠道创建、埋点登录和统计请求。管理器的可选回调收到一次失败通知，直接调用内置适配器返回 false。游戏登录、版本检查、热更新和广告播放流程保持原样。

从 Miniwow 目录执行 `pwsh.exe -File tools/performance/audit22/tracking-test/run.ps1`。用 Miniwow 的 Unity Editor 编译参数分别编译两个包的 Runtime 源码，在隔离 Mono 进程用无网络的测试渠道检查默认开启、关闭启动及迟到注册、关闭时回调、直接调用适配器和重新启用。两端各 5 项通过。另用更新后的 Core 编译 Miniwow 的 CleanProjectSetup 通过。

测试通过未初始化的托管对象执行启动分支，不启动 Unity Player，不采集真实设备信息。尚未复测真实启动帧耗时，原插桩样本 505.68 ms 不能直接算作节省值。
