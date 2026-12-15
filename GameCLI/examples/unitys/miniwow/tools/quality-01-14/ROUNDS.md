# 交接台账

2026-12-15 上海时间。唯一操作者为主控。Unity 工程 client，PID 66688，起始 HEAD d41cd7b8，工作树干净。开发前 Unity 停止未暂停，无 MW024-player-backup.json 或 ffmpeg。原有所有额度按 ../continuous-01-14/ROUNDS.md 及前序工单记录保留。专项不推进章节，不上传原片。下述文件名以本机 client/Library/GameCLI 为根，未随成果发布。

## 排查

- 盲审记录 world.md、events.md、trade.md，后接原包及历史反证。88 个 UI 预制和 20 个内嵌入口或状态见 coverage.csv。原件 SHA 见 static.csv、assets.csv。claims.csv 逐一重读 96 个原档，60001–4 无道具回执，其余各一次。47 自然和另 49 辅助，不能算作一份自然连续通关。旧 checkpoint.py 因只允许 054002 异常而拒绝 060537，核原取消记录和断点 00012 SHA 51afbb2d…，未续自然档。
- 18:20 预检 closeD，dailywindow 原始输入 fcdff2dc…，只定位 80001，点第二箱、预览空白及每日页底部背景。原片和完整检查点见 runs.csv。已先核历史八次恢复、原片哈希和活动备份。预检后冻结 Q0（ISSUES.md）。
- 工具缓存、未脱敏日志、完整镜像和视频均在 Library。原先受限 .NET 8 启动失败后，仅为检查进程设 DOTNET_ROLL_FORWARD=Major，使用本机 .NET 10。代码检查发现 OX007、019、034，已在开发期修正。未改检查规则。

## 第一轮 qa1

- 先完成 Q01–11 开发，分工及原作定位见三个 *-r1.md。主控修改 BattleRandomMapCellView、UIBattleEntry、BlacksmithEntity。额外堵住零款重复发布更新。Unity 原生执行 author.ps1 的 activity、title、quote 三组 preview → apply → verify。原始结果在 Quality。旧预制仅 4 件改变，分别为每日、试炼任务行、主城、缺料确认。
- 18:32 冻结 Continuous/qa1-core.json，12885 项 SHA256 d3f25da5afde2d68c3a84a3b975e193da82e3987c91befdce3d397b9b748e20d，含脚本与输入检查的 qa1.json 为 8258abc06b3a0ed3dd83ce2fefb3f90199c05d3d4946d153130159e0e220d333。编译、Console、代码、架构原文为 Quality/{build,console,code,architecture}qa1.json。验收从此处开始，禁止修改候选。events 交叉审交易世界，world 交叉审活动交易，trade 交叉审活动及主城地图。
- 103210 付款场用真实商店 60003。连续录制中重启，SetResolution 默认 5 秒两次超时，异常采样 IsOpeningReady 也超时。保留 00007，交易和领取无重发。清理等到 Editor 响应后恢复完整指纹、原生命名空间并停播。仅停止尚在等待的后续排程，后续 CLI 设 UNITYCLI_REQUEST_TIMEOUT_SECONDS=90，不改产品、旧脚本或原始超时。独立审片首次提前尝试读未封片文件，未取得图像，正式审查使用完整封片。
- 各会话及断点顺序以 runs.csv、对应目录的 transactions.jsonl 为准。原生商店输入另见 native.jsonl 与 *-counter.jsonl。恢复按 report.checked_restore 核 3 组双镜像、指纹、原生命名空间、Editor 与录制 PID。

第一轮验收意见按 accept-e1.md、accept-w1.md、accept-t1.md 原件合并。103523 活动公告在每日页插入后暂停且关闭后续播。103708 地图切换四高度完成，左侧掉落仍遮字。103906 中途返回 Login 后完整 Stop、Play 并重新选购实付，通用 no-actions 保留，专用 native.jsonl 和逐帧探针另核。三场均无媒体错误且恢复成功。第一轮收齐的退回项和新增项见 ISSUES.md 后半。五张原图导入数据需定点修复，其他无源边界的图片不填充。跨轮沿用条件为原图、相关生成/业务/操作代码及实际状态一致，不能把旧视觉直接记为新实机。

## 第二轮冻结与交接

- 仅在第一轮独立意见收齐后修改。见 events-r2、trade-r2、world-r2。主控以 UIBattleEntry 当前 MapRewardPreview 和 fixedGuide 的实际位置避让，按原 UIExploreMapView 的区域底图机制，通过现有 WidgetSpritePath.Prepare 和 UIResourceManager 在开窗前准备 MapPath，沿用 SyncSprite 缓存和真实窗口打开通知，保留取消及失效请求判断。工具 build2.py 仅在本地观察器副本加入 discoveryId 定位，实际点击仍校验射线和实例。Q12 只改原包可核的 5 张导入边界。Q15 变更源表和生成物，增量见 Quality/Q15/delta.json。
- 18:53:13 冻结 qa2-core.json 共 12885 项，SHA256 6153e42d153f27aa5d607ce59273fa27dcf74864b384777bf5418e2baa1a3db8，qa2.json 为 88500b338d4dd6baee7ef720830b3aa32cb0cc8922ccc8777c49a0a0428272fa。使用 final_cases.py 顺序运行，单一操作者，各场独立全档保护，前场恢复后才允许下一场。不会重放第一轮中断的发奖或订单。readback 只取已付的 00007，原 SHA256 d0f63f98667166ab3b1b76f6b956f8cfa1e2fe150e22288b673d4cc7c0273f57。
- 第二轮沿用交叉分工。地图由 trade、events 复核，世界由 trade、events 复核，活动由 world 复核，交易由 events、world 复核。结果见 accept-*2.md，复用第一轮的项目按实际影响范围限定。冻结后只增加证据、报告、工单记录，没有第三轮。

## 第二轮执行结果

W、R、S、D 四场均 completed。R 跨域切换时 CLI 有临时端点令牌失效，等待重新就绪，三段仍属同一个连续会话。D 初启也出现端点重建，随后正常到登录。未重发已执行的订单。九场 transient 次数按 runs.csv 原值保留。D 首入、重入、免费刷新、单倍、重复英雄碎片和关闭均取同一场。regularCount 和 callReceipts 均从 18 到 19，狮鹫哨 41→40，钻石 2640 不变，31137 +10。所有检查点共 41 个。最终核心复算与冻结值相同。
