# MW-074 R1 税页自然领取媒体独审

结论为自然领取、计时、奖励、日报出入和返回通过，说明排版有缺陷，另有金额刷新节奏差异待核。仅审现有证据，未操作 Unity、存档、数据库或候选。

## 依据与原片

- tools/idle-production/r1.json SHA256 5ee944d9f23403a0c6f13e70cc4ea95883f5f6c26a8a75a964b821eee8f99e6e。下文相对运行目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-205023-party-074-r1。
- income-window-video/capture.mp4 SHA256 e937799363c4bf032ad1b06b0aa5dd3f83dfd6a0ffdb15212b882da0acf1cb73。income-manifest.json 列出文件哈希均匹配，closed，validation.json 解码成功。video-timestamps.tsv SHA256 3b305c38a14c2dbefb40d548b7a70e230e92ec9a41bc3d30900e5916a20f65d1，338个PTS严格递增且与 capture-timestamps.tsv 一致，0～14.049597秒，时长14.091263秒。clock.json 起点1797252674.123767，按采集壁钟计，非 Unity 帧钟。下列秒为审片索引近似值。
- income-selection.json、capture.json 的 Game View 1080×1920，目标(257.6875,42,437.625,778)加窗口偏移(536,30)，实际采集(794,72,438,778)。income-review/timeline-atlas-01 #01～23 首中尾可见完整游戏区，未见编辑器、侧边栏、跨页面残留或关键按钮被裁。
- 重解 Tax_fui.bytes 及 Common 包，哈希与 SOURCE.md 一致。TaxMainPage 上部累计/主线/提升提示、下部税率/税收、说明/领取/日报及关闭位置符合原组件关系。原 HotUpdate/Zombie/UITaxMainView 的 Init、OnSecond、OnMinute、OnClickReceiveBtn 以双来源初始化、按秒显示封顶 HH:mm:ss、每分钟重读及合并一次奖励为依据。LevelProxy 维护起点及成功重置，TaxProxy 单独处理税收与日报。zfoocs 的 IdleProductionInit/ReceiveResponse 与 TaxInit/Receive/DailyReportResponse 分列时长、物品、税额及日报。UIIdleView 的120秒刷新不适用于本页。原表 tbidleproduction 101001 为70001×40000，UpTxt 为霍尔山「5.半山营地」，tbglobal 为10与57600秒。小时制和余数按本地口径，未推断原服算法。

## 可见过程和账本

- unity.jsonl 第36、73行及 placement.json 为 Editor 定位至60020及恢复，未验步行。第38、41、43、63、66、68、70、72行 ClickButton 全部 True。MiniwowChapterProbe.cs 112～130 要求可交互、中心射线首命中归属正确后派发左键点击，非实体鼠标操作。1.9～2.1秒税所进入，2.38～3.16秒说明，3.2秒回税页。
- first.json 起点1797252673221，opened.json 2007ms 22余1080000，税率22%、税余额0。unity.jsonl 第44～59行未使能，第60、62行为真。income-review/event-atlas-0008900-0010400ms #01～04 显示00:00:09灰至00:00:10蓝，约9.094～9.192秒，起点早于录像约0.903秒。before.json 10000ms 111余400000。#09～16 领取后清零变灰，出现一次金色标题与金币奖励。full-frame-000010261ms.png 可读118。
- after.json 结算点1797252683860，距起点10639ms，40000×10639 = 118×3600000 + 760000。比预览多639ms，实收118符合计算。70001由23475至23593，单笔 dfc78d323fcf4c70b0db39853d4b5e85，pending与elapsedMs归零，余760000保留，整个tax对象相同。
- event-atlas-0011100-0012600ms #01～16 奖励关闭，约11.39秒可见新窗1秒11，11.59～12.27秒缴税记录页有总额0和历史行，未混入118，12.36秒回税页2秒22。timeline #20～23 约13.1秒回Home并恢复。原 UITaxReportView 为总额和英雄记录，本地另列可领、已领及历史汇总，未逐行核税。

## 缺陷及边界

1. 说明易误读。event-atlas-0002100-0003200ms #05～16、full-frame-000002735ms.png 可见 tblanguage.Tax_Info 第四条“上限是1”断行“6小时”，前三条编号单独占行。原文为16小时，未丢字，建议保留数字整体及编号同行并复查。
2. 刷新节奏差异。event-atlas-0004000-0008800ms #01、04、13、14 在10秒前显示44、55、55、89，开页仅22。原 UITaxMainView.OnSecond 只更新时间。候选 TaxSystem.OnVillageChanged 经 RefreshTaxPages 调 UIHomeTax.Invalidate 会重填数量，可绕过 RefreshTime 的分钟及门槛检查。录像未记录通知来源，需核查额外刷新是否有业务依据。该差异不影响本次实收。
3. 未验证16小时实跑、跨分钟、跨日、余数再次消费、非零税合领、重入/重启、原作运行视频逐帧一致性及其他尺寸。本批只证明16小时原表与说明内容、短窗余数留存。聚合图按 quick/ui-motion 抽样。
