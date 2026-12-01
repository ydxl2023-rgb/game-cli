# 购买任务先导航再开商店

## 原因与修复

HomeSystem.OnVillageAction 的 Purchase 分支直接 OpenShop，绕过了任务 GuideID。现改为发送 TaskGuideRequested，由 TaskSystem 读取任务配置执行引导。

60102 的 GuideID 为 1016001，对应 Navigate(60019)。已有 HomeVillageRuntime 在原始 NavMesh 上移动玩家，到达后发 HomeResidentNavigationFinished；HomeSystem 经系统激活完成事件请求 ShopSystem 开页。界面完成加载后才继续后续商品手指引导。没有新增任务 ID 特判或修改购买规则。

沿用 development HomeSystem.OpenEntry 的事件传递机制与系统职责约定；本产品已有居民导航负责原场景到达判定。参考源码漂移检查 current（559 文件）。

## 验证

verify-shop-navigation.ps1 创建独立用户备份，加载未购买宁神花的测试存档，通过 ReqHomeVillageAction 触发同一任务栏入口，检查立即不开页、玩家发生真实位移、到达配置导航终点后开页。原始结果见 shop-navigation-result.json，完整验收见 shop-navigation-acceptance.json。

第一轮复用了已有购买记录的历史 UI 存档，到达时累计购买进度使任务完成、引导取消，未打开商店。修正测试存档的购买计数后重新验证；不修改业务代码来绕过任务完成逻辑。

代码检查与全 Scripts 架构检查无 error/依赖问题。测试 finally 恢复用户备份并退出 Play，未提交或推送。
