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

## R3 最后一轮，3/3 未通过

2026-12-16 用户在[章节入口接通](ACCESS.md)后要求继续未验项，复用前轮有效证据。16:40:42 冻结 [R3](candidates/R3.json)，SHA256 7125b805a9eff5e1e45ffb05774971ab32baca42bd9695a2e8da43abd350d2f3。一次整批交接，guide、account、chapter 依次运行 40.89、61.83、122.80 秒。16:44:33 前后实跑及恢复结束。详见[结论与原始证据路径](FINAL-REVIEW.md)、[独立复核](independent/R3.md)、[独立审片](independent/media-R3.md)。

胜负结算、十步引导、历史章界、购买、兑换、回放与用户档恢复均有执行证据。统计页胜负错误、缺票提示与购票文字重叠，另有内页安全区和战斗连续画面缺证。达到上限，停止追加验收修复循环。MW-042 保持 blocked，原因已从缺少入口改为末轮缺陷和缺证。
## 用户追加授权的一次定向复验

2026-12-16 16:54:30 冻结 [Focused](candidates/Focused.json)，SHA256 133d904297961267d62b5aec42ef59bae9b4ccf86717336acd57cb88353f9ae4。用户在 R3 后明确追加一次集中修复和定向复验。原三轮不变，本次授权已用完。由同一操作者独占 Unity，两份历史输入一次交接。见[业务与恢复](independent/Focused.md)及[独立审片](independent/media-Focused.md)。

- 复核原 UIPvPArenaStatisticView.OnShow、PvPArenaStatisticPage 的 win 控制器、StatisticBar 的 color 控制器和原图。MiniwowArenaSetup.Stats 延用 Result 中原包 gear 到原生 Sprite 的序列化方式。保留已有预制体对象编号，仅写入背景、图标、条形图引用。UIArena.Statistics 共用 ArenaRecord.won，Tab 回到总览重选背景。机器人固定 Scope，无对端分数变化。UIArena.Purchase 通过上限检查后关闭旧浮条。两处均未修改结算。参考源码漂移检查仍为 stale，未刷新基线。
- 运行 focused_review.py --execute-focused。证据相对 client/Library/GameCLI。Continuous/arena-focused-account/20261216-085445-3b765250 耗时 36.31 秒，1080×2400 败场 998 分。Continuous/arena-focused-victory/20261216-085522-c064a9bf 耗时 29.35 秒，1080×1920 胜场 1030 分。两组都由记录和回放结果实点查看统计，切至对方详情再返回。双方图标、背景和三组进度条符合胜负，查看前后竞技场数据及物品一致。缺票提示在购票前可见，打开时消失。取消后未扣款，确认时 420→370 钻、0→1 张。两组精确还原，原档仍为 998 分、30 代币、420 钻。原始 actions.jsonl、view-*.json、recordings-000001、restoration.json 在各自目录。
- 安全区在竞技场创建后施加，实测上 96 下 64，控件内收通过。审片看到背景与遮罩也跟随内收，露出底层主城。账户组第二段约 3.918 秒看榜单，4.666 秒看战斗统计。此项未通过。下次应将全屏背景和遮罩同安全区内交互控件分层。R3 的胜场采样间隙、真实跨期及独立进程恢复等缺证仍保留。
- ArenaSystem/extra-run.log、extra-ui-*.json、extra-compile.json、extra-errors.json 留存执行记录。冻结时 extra-code.json 新增 OX010。两组收尾、七文件哈希复核后只补 UIArena.Purchase 返回前一个空行，移除该换行可逐字节还原 extra-frozen.cs.txt。格式整理后 UIArena.cs SHA256 a5e395af236bd53dca6afa3482095523cc42cea4379378e98a6f051eb0db8ec5。extra-format-code.json 和 extra-format-architecture.json 的 issues 与 R3 逐项相等，仍有既有 4 个代码错误和 9 个架构问题。extra-format-compile、extra-final-console 和 extra-final-status 确认编译完成、零 Console 错误、停止未暂停。未再次启动 Play。

## 用户单独要求修复长屏安全区

2026-12-16 17:02:52 冻结 [Insets](candidates/Insets.json)，SHA256 b40784d057601b7b0bc3f2def6e5941bba55e2db0820e205df14225435715322。本次只覆盖长屏安全区和尺寸切换，不重置整体验收计数。

### 实现

原包 PvPRankPage 的 n4 锚在顶部，n39 锚在底部，BlurBlackBG 宽高随父层伸缩。之前 MiniwowArenaSetup.Page 把两者和控件共同限制在 SafeArea 内。沿用 ViewportSafeArea.Apply 将屏幕边界换算到前景父层的做法。UIArena.LayoutBackgrounds 读取实际安全区锚点，仅延伸装饰层的外侧边界，保留内部接缝，按有效高度重新计算弹窗 Fit。原按钮与列表仍由安全区定位。未改通用 ViewportSafeArea、配表、战斗、经济或个人存档。按原生生成器预检结果在原预制体绑定 10 个全屏层、4 个顶部背景与 5 个底部背景，保留引用编号。

### 局部验证

- 路径相对 client/Library/GameCLI。ArenaSystem/safe-ui-dry-run.json、safe-final-compile.json、safe-final-errors.json 与 safe-final-{code,architecture}.json。编译完成，Console 无错误，静态检查问题逐项与 R3 一致。源码漂移仍为 stale，保留原基线。
- insets_review.py --execute-insets 使用上次同一败场历史副本。Continuous/arena-insets-account/20261216-090309-55544c2d 运行 49.60 秒，24 次实点。查看 actions.jsonl、bounds-*.json、geometry-errors.json、outcomes.json、recordings-000001。先开榜单再模拟上 96 下 64。1080 宽，依次 1920、2160、2340、2400、1920，关闭重开。短长屏均实点记录与统计。长屏另查挑战、购票、商店与防守。短屏返回后实点奖励并退出重开。
- 2400 下榜单 n4 上缘 2400，n39 下缘 0。记录、统计、挑战及购票的遮罩实测覆盖 (0,0) 至 (1080,2400)。榜单裁剪下缘约 628，上缘依次 904.5、1144.5、1324.5、1384.5、904.5。重开无内边距时恢复 564 至 1000.5。仅验证模拟边距，未宣称真机覆盖。
- 前后 arena 和 items 一致。restoration.json 精确恢复类型化档和完整命名空间，无活动备份与录制进程。final-editor 停止未暂停，final-console 零错误。冻结文件回算一致。
- [独立审片](independent/media-Insets.md)与[几何及恢复复核](independent/Insets.md)均确认上下漏出已修复。账户组片 2 的 12.244 秒榜单、13.128 秒统计与购票画面均未再露出主城。另见运行中切高后的榜单留白。直接在长屏打开的上次 Focused 片 2 第 3.918 秒可见第 7 名，本次从 1920 切到 2340、2400 后仍只生成第 4～6 名三行，第 6 行下方空余 147.5、207.5 像素。裁剪框已扩大，虚拟列表填充需要另查。不推断排行数据丢失。未追加整体验收，MW-042 保持 blocked。
