# MW-042 独立整体验收唯一台账

**后续更新**　用户已批准接通至 15-2。当前入口、存档和实战验证见 [ACCESS.md](ACCESS.md)。下文第 14 章止点为原 R1、R2 冻结时状态。

2026-12-16，北京时间。初始 planned，未用轮次。上限含首轮共 3 轮。HEAD 为 88b677d7b57abdff6c59e72cfd6fe094acf6e22e。候选清单是 HEAD 加工作区覆盖文件的 SHA-256，不含验收文档与独立记录。主操作者独占 Unity，独立人分别审功能及媒体。原始证据保存在本机 client/Library/GameCLI 下，以下路径相对该目录。

## 预检

- Continuous/arena-preflight/20261216-074236-8b6c2b17 等待主城输入遇自动首充，工具失败，恢复成功。20261216-074506-ee439b3c 真实点击关闭后跑通手领、完整重启和锁定。共用处理办法见 [INPUT](../continuous-01-14/INPUT.md)。两次不计候选轮次。
- 保护当前用户全档、类型化备份、完整原生命名空间及各自镜像。测试输入为 MW078 留存的合法第 11 章 61201 待领取档，哈希 56446e5ecb09dd5c22bdd5a05cbaf680287972d1e64b41c53b71c017297c84ac。仅切换整档，未注入 61501、未改时。第 14 章止点是配置事实，实点档为第 11 章。
- 观察器由 check.py build 构建，受保护执行继承 preflight_chain.execute、Continuous、History.close_first、Media 与 MiniwowPointerProbe。原片在各次运行下 recordings-000001/clip-*/window-video/capture.mp4，校验及 PTS 见 recordings-000001/video-index.json。射线、原始命令、时序分别见 actions.jsonl、unity.jsonl、timing.jsonl。双镜像及还原见 protection.json、typed-restored.json、restoration.json。实跑耗时采用 duration.json。

## R1 退回

[候选 R1](candidates/R1.json) 15:58:22 冻结 695 项，c0c09dbcb5bc214dbbf2c27c350239b550a6945ae56d150f5b50f2c6f075caaf。Arena042B，Continuous/arena-R1/20261216-075826-520e039c，89.38 秒。[独立报告](independent/R1.md)和[审片](independent/media-R1.md)。ArenaSystem 下 compile7、errors7、R1-code、R1-architecture 的 JSON 与 R1-ui 中的预制件报告。领取 61201 后重启恢复通过，锁定首击有效，余四档被持续模态反馈拦截。合并修复六项后交 R2。

1. PlayerProxy.IsFeatureUnlock 经 UIUtils.Tips 调 UITipsBar.SetContent。读 Common/TipsBar.in 的 24 fps 时间轴，原背景 common_title_25_1。替换主城试炼锁定模态为专用非阻塞提示，0 至 3 帧移入，41 至 48 帧上移淡出。移除本路径安全区遮罩断带原因。保留其他主城弹窗行为。
2. 战报回放成功关闭记录页，失败仍允许重试。
3. 商店补原包数、区域快捷数量、总价、袋子淡入淡出及粒子、连续动画和关闭清理。
4. 不足、售罄、过期和待结算分开反馈。新增四行 CommonText，其中后两条为本地事务提示。
5. 调整方法顺序、空行、请求定义位置和打开回调的正向判空。
6. 第五席优先较弱的下一档，席位不足再按距离补全。

## R2 复验范围与实测

[候选 R2](candidates/R2.json) 16:07:50 冻结 698 项，ba3b2773054123d620c0a7fc02d6705a48e4e5a8096af633cde033f6b22917eb。Arena042C，Continuous/arena-R2/20261216-080756-71971149，46.24 秒。复用 R1 的原表及战斗解算覆盖、61201 手领重启。复核退回及受影响项。

- 023-initial-checks.json 失败列表为空。005 记录自动首充关闭。010 至 021 中 1080 宽、1920 与 2400 高均实点 (629,90.5)，2400 上 96 下 64 安全区实点 (629,154.5)，均真实命中 OpenClick、锁定、未打开、提示消失。2160 和 2340 首射线与几何通过，未派发。两片分别 437 和 535 帧。
- ArenaSystem/export4.log 为最终官方导表，8 个生成类和 8 份数据逐字节核对。text-crosscheck.json 对比 HEAD，5 个成长试炼物品名、1 个任务及 12 个通用文字发生键重用，解析文本全部相同。ui-dry-run、ui-apply 与 UIArena*-False 的 JSON 为 15 层 244 图及 95/95 绑定。native.json 五个预制体扫描，145 份材质、13 个 Shader，扫描错误为空。
- 008-initial-isolated.json 从真实英雄与装备投影解算 7 场，隔离候选参与 7，后激活 3，重复拒绝。没有在运行档开启系统。ArenaSystem/ledger-final.log 是独立内存夹具，799、800、1000、1200、1201 各刷新五席，1000 得 1005、1005、995、995、990。四种商品不足、满额与售罄断言通过。10 场 9 胜 1 负，历史钻石合计 950。battle/isolated-run.txt 覆盖 1053 支机器人队伍，属解算测试。
- ArenaSystem/compile10.json、errors10.json 与运行目录 final-console.json 为编译等待、Console 零错误。R2-code.json 整体失败，4 项原错误在 ViewportSafeArea、FirstRechargeSystem、HomeRewardView。R2-architecture.json 状态 incomplete，9 项既有 OXA_CONDITIONAL，含本次编辑的 HomeSystem、UIHome 原有条件编译段。未以屏蔽规则或修改无关模块取得通过。
- 两轮 exactNamespace 和 exactTyped 均为 true，备份未激活、录制进程列表为空、编辑器停止未暂停。最终另查 ArenaSystem/final-status.json、final-console.json。不得据隔离解算或预制体引用通过签自然业务。

## 结论

[独立复验](independent/R2.md)与[独立审片](independent/media-R2.md)确认可执行范围通过。R1 交接至冻结下一候选含集中修复约 9 分 28 秒，R2 冻结至两方结果约 2 分 13 秒。已用 2/3，停止。正式全量代码 failed，架构 incomplete。第 15 章尚无自然入口，MW-042 保持 blocked，后续逐项按 [README](README.md) 联验。商店、回放及其他开放后界面的修改仅有静态、资源与隔离证据。不能把全局检查或自然业务写为通过。
