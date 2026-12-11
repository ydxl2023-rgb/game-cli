# MuMu 进入游戏失败：原因与修复

2026-12-02，在已运行的 MuMu Android 12 实例复现并修复。

## 原因

旧包可以打开登录页，点击“进入游戏”后返回“进入失败，请点击开始游戏重试”。
Unity 日志记录 `ArgumentNullException: Value cannot be null. Parameter name: method`，
调用链为 `JsonArrayContract.CreateWrapper → LateBoundReflectionDelegateFactory.CreateParameterizedConstructor`。

对比 Unity Newtonsoft.Json AOT 原始 DLL 与实际 Android ManagedStripped DLL：
`Newtonsoft.Json.Utilities.CollectionWrapper<T>` 原本具有两个构造函数：

- `.ctor(System.Collections.IList)`
- `.ctor(System.Collections.Generic.ICollection<T>)`

旧包的两个构造函数都已被 IL2CPP 托管裁剪移除。
JsonArrayContract.CreateWrapper 的实际 IL 使用 MakeGenericType / GetConstructor 查找构造函数，
找到 null 后触发上述异常，阻断登录后进入场景的流程。此前 link.xml 只保留 Assembly-CSharp，
没有保留 JSON 库内部通过反射创建的集合包装器。

证据见 `before-logcat.txt`、`before.png`、`constructor-stripping.json`、
`json-array-wrapper-il.txt`。旧安装包 SHA256 与最初交付包一致，已备份为 `original-installed.apk`。
网络日志中的 Curl 提示并非本次阻断原因；没有改动显卡、ABI、联网服务或清除存档。

## 修复

仅修改 `client/Assets/link.xml`，为 Newtonsoft.Json 的
`Newtonsoft.Json.Utilities.CollectionWrapper\`1` 添加 `preserve="all"`。
继续使用现有 JsonConvert、产品 JSON/Excel 与 Oathx 打包窗口流程，未另写 JSON 加载器。

原始 link.xml 备份在 `link-before.xml`；修复后的裁剪程序集重新检查，两个构造函数均存在，见
`constructors-after.json`。

## MuMu 实测

- 使用同一 Oathx BuildBundles 入口重打，BuildReport Succeeded，0 errors、0 warnings。
- APK 签名验证通过；当前 APK 为 197,542,845 bytes，SHA256：
  `5810eb73cc88e8791e19ad1837cd43eab2ef71a2fa0ebda4578ce9b9c9ab2afd`。
- 对既有 `com.gamecli.miniwow` 执行 `adb install -r` 覆盖安装成功，保留原应用数据。
- 启动后显示正常登录页，见 `new-login.png`。
- 实际点击“进入游戏”，正常进入开场剧情，见 `after-enter.png`。
- 剧情结束后正常进入村庄、显示玩家、NPC、建筑及摇杆，见 `after-home.png`。
- 修复后进程的 Unity/AndroidRuntime error 日志为空，见 `after-errors.txt`；完整相关日志见 `after-logcat.txt`。
- 未重置存档或继续操作后续任务、战斗和奖励；本次证明进入游戏问题已修复，不代表全部玩法验收。

当前安装包仍在 `client/Android/1.1.0.1/install/1.1.0.1.1.1.apk`，MuMu 中已安装该修复版本。

## 参考机制与范围

已重新验证 UI Studio 工程绑定与身份文件；development 源码漂移检查结果仍为 stale，196 项变化，
见 `source-drift.json`，未刷新全局基线。沿用 development/目标工程已有的 JsonConvert 反序列化机制，
核对目标 Newtonsoft.Json AOT 实际 IL 及 Unity 裁剪程序集后，补充产品 Android 构建所需的反射保留配置。
本次未修改 Unity C#、配置业务数据或目标框架实现。
