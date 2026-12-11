# NPC 修复后显形

2026-12-11：参考用户选定的 ParticleFX Studio Blink 到达段，使用工程已有光效贴图重新制作；未下载或声称复用网站原资产。

- 修复完工 → 脚下光圈、青白闪光、竖向光柱与上升光丝 → 0.2 秒显示 NPC → 0.9 秒清理特效。
- 单次播放，4 层、24 粒子，无新增实时灯光和阴影。独立材质避免改变已有技能效果。
- propConst.xlsx 的 CONST_FACILITY_NPC_ARRIVAL_EFFECT（90008）指定 Assets/Data/Effects/NpcArrival/NpcArrival.prefab；显形延时与生命周期由 prefab 的 NpcArrivalView 配置。
- HomeDisplayWorld 管理播放、暂停与销毁。重复设施刷新不能提前显形或重复生成；重新进入 Home，已解锁 NPC 直接显示。
- 当前接入建筑修复完工路径；无修复模型的对话解锁、默认开放 NPC 不播放此效果。

## 验证

runs/20261211-npc-arrival/result.txt：PASS ALL。独立测试 SQL 账号登录；模拟服务端已经提交设施解锁，驱动真实修复完工表现，验证 0.1 秒隐藏、0.2 秒后显示、暂停、重复刷新、结束清理、世界关闭与重新登录不重播。此探针不重新覆盖修复 RPC 的扣费与交互距离。截图显形段允许 NPC Animator 播放 Idle。

CodeVerify 三个运行时文件无错误，架构检查无问题；两条 review 为原有修复按钮文案和动态加载名称模板。Unity Editor 编译与 Console 检查完成，未做 Player 构建。

工具源码归档 tools/facility-repair/NpcArrivalSetup.cs、NpcArrivalProbe.cs；需使用时放入 Assets/Editor，由 Library 同名 request 文件触发。Unity 资产由 Editor API 创建，未手改 prefab YAML。
