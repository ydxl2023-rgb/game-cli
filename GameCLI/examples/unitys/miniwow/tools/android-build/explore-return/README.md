# 探索完成后地图无法返回

2026-12-02，在 MuMu 当前用户进度上定位并修复。

## 实际原因

用户当前的首次探索已完成：`ExploreSave.phase=Completed`（5），`completed=[1]`，
采药事件类型 4 的计数为 1。任务 60105 的 progress=1、status=Completed，尚未领取。
没有新的 Unity/AndroidRuntime 异常，英雄返程规则已经执行完成。

地图的原始画布高度为 2400，但当前产品 1080×1920、MuMu 900×1600 的可见页面高度只有 1920 个画布单位。
MapVisible 和 MapControlsVisible 都是居中固定 2400 高；CloseClick 锚定该层底部，原 y=106.5。
因此返回键中心相对可见页面底部为 `106.5-(2400-1920)/2=-133.5`，完全落在屏幕外。
页面只剩“回城休息中…”的原始地图占位说明，用户无法看到原来的返回控件。

## 修复

- `UIBattleEntry` 增加实际页面 viewport、既有 CloseClick 控件和导航边距的私有序列化引用。
- 在原有 LateUpdate 中将同一个返回键定位到实际可见视口左上方，位于资源条下方，避开底部六个角色槽。
- 沿用原返回箭头、入场动画、Metadata、CloseClick → ReqBattleEntryClose → CloseEntry → UISystem.CloseWidget 的流程。
- Native prefab 操作由 `MiniwowMapNavigationSetup` 执行，先 dry-run 再 apply，保留 prefab 和资源 GUID。
- 不改探索计时、事件结算、寻路、任务奖励或“完成探索后手动返回营地”的既有业务规则。
- 不修改“回城休息中…”原始占位说明的业务含义；这次恢复的是可见、可操作的返回入口。

若重新生成该地图 prefab，需要重新应用本次序列化引用：退出 Unity Play Mode，将
`dry-run`、`apply` 依次写入 `client/Library/miniwow-map-navigation.request`，分别确认
`navigation-result.json`。作者工具只修改当前验证身份的 miniwow 工程。

## 验证

- Unity 编译和 Console 检查通过；全项目编码规范、系统依赖检查通过，见 `code.json`、`architecture.json`。
- 现有 Oathx Android BuildBundles 构建 Succeeded，0 errors、0 warnings；签名验证通过。
- 新 APK 197,506,710 bytes，SHA256：
  `4bef2b18ffeb34b65be7bc15ea58e99b9f0f2a1c2831ef20b22124c7911ecb53`。
- `adb install -r` 覆盖安装到现有 MuMu，保留当前应用数据。
- 实际登录后打开底部“探索”，返回箭头在屏幕左上方清晰可见，见 `map-with-return.png`。
- 实际点击该箭头，地图关闭，营地与主界面恢复，当前探索任务显示 1/1，见 `returned-home.png`。
- 修复后 Unity/AndroidRuntime error 为空，见 `after-errors.txt`。
- 村庄和任务两个业务存档与修复前备份逐值一致，见 `save-preservation.json`。没有领取探索奖励或推进后续任务。
- 原始用户 checkpoint、修改前源码和 prefab、修复前地图截图均保存在本目录；不使用历史验收存档覆盖用户进度。
- 本次实际交互验证覆盖 MuMu 900×1600；其他屏幕比例采用同一实际视口定位机制，未逐设备实测。

## 参考机制和产品差异

已验证工程绑定和两项身份，重新执行 development 源码漂移检查，结果 stale，未刷新全局基线。
参考 development UIShop 的私有序列化 UI 引用模式、目标 UISystem.CloseWidget(Type[]) 的页面关闭机制，
以及当前 HomeSafeArea 使用设备可见区域定位控件的产品适配方式。
地图原始资源与动画继续沿用；必要产品差异是让退出导航适配当前 1920 高视口，
不将原 2400 高地图整体非等比拉伸，不建立另一套系统退出或资源机制。
