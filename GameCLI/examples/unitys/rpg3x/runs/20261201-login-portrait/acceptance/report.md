# 1080×1920 竖屏登录独立验收

2026-12-01；reviewer /root/acceptance。结论：本轮竖屏视觉与受影响交互 passed，未发现产品缺陷。竖屏要求覆盖前轮横版；未重复旧业务全套回归。

- closed.png / expanded.png 为原生1080×1920截图，已逐图查看：旧背景完整铺满，无黑边；Logo居中完整，服务器选择、唯一登录按钮及待接提示可见，下拉向上展开不出屏。
- initial.json / runtime.jsonl：正常Play入口启动，临时ResumeFrames只允许后台运行，未直接调用Startup；Login唯一实例。
- Enter实际EventSystem首命中并显示登录待接；Dropdown展开、实际滚轮滚至末项、12区首命中选择、点击外部Blocker关闭均通过。scroll.json / select12.json / selected12.json / outside-close.json 保存证据。恢复选择1，pid/recent始终0。
- 场景5个CanvasScaler referenceResolution均1080×1920，matchWidthOrHeight=.5。Player默认1080×1920，defaultScreenOrientation=0（Portrait），Portrait允许、两方向Landscape禁止。此次未执行Player构建或真实设备旋转测试。
- prefab.json对应Studio revision9：Metadata bindings passed，1 Widget / 3字段，无绑定差异或未验证字段。通用比较仍原始failed，仅2项已知Image射线比较器限制（Dropdown和ItemBackground必须raycast=true，比较器仅Button期望true）；35项其他未覆盖证据保留，不冒充完整保真通过。
- final-compile.json编译完成；final-console.json错误0；final-state.json isPlaying=false。LegacyAcceptanceProbe及开发者PortraitProbe均通过AssetDatabase删除；cleanup-hashes.json核对221份冻结交付文件无变化。未保存运行态修改到产品资产。

Unity控制权交还实现者。旧BGM、认证、战斗、其他分辨率及Player测试不在本次范围。
