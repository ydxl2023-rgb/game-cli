# MW-074 R2 税页自然领取媒体复验

本批通过。R1 的说明断行及门槛前金额额外刷新均未复现。独立收入奖励弹窗、10秒使能及返回正常。复用 r1-income.md 与 SOURCE.md 已核的原 Tax/Common 组件、原协议、UITaxMainView 等原始方法、原表及点击探针机制。R2 的说明、税页、产量、反馈与返回以本次新证据为准。

## 证据

- tools/idle-production/r2.json SHA256 b01a34a8f26bd9ed041c7ddcdeedd141984a0227e9d70fea09f277ca73422f5d。相对运行目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210114-party-074-r2。
- income-window-video/capture.mp4 SHA256 8fe4a6b38732da76bcf62ee6f319d985fc6f36276fca3b64a9055ba3f61b306f。income-manifest.json 所列哈希全部通过，capture.json 为 closed。video-timestamps.tsv SHA256 e07a909189491c8ac1f987d0e7fecbf2b81f34c2b0573ee22e037732d4cad1bd，与 capture-timestamps.tsv 数值逐项相同，338个PTS严格递增，0～14.049498秒。validation.json 解码成功，时长14.091164秒。下文按 income-review 下 quick/ui-motion 索引近似秒数。
- income-selection.json 显示 Game View 1080×1920，目标 (257.6875,42,437.625,778) 加窗口偏移 (536,30)，采集 (794,72,438,778)。timeline-atlas-01 #01～23 全流程采样未见灰边、明显裁切或遮挡。unity.jsonl 第35、72行为 Editor 定位60020及恢复。第37、40、42、62、65、67、69、71行 ClickButton 通过可交互及中心首命中射线检查。

## 逐项结果

1. event-atlas-0002100-0003200ms #01～16，约2.1秒进入村庄收入，2.38～3.16秒显示说明。full-frame-000002735ms.png 可见四个编号均与正文同行，末行完整显示“上限是16小时”。timeline #08 返回原税页。
2. first.json 起点1797253325740，比 clock.json 采集起点早0.873秒。opened.json 第101001档2012ms时22。event-atlas-0004000-0009600ms #01～14 累计时间从00:00:04走到00:00:09，金额保持22，按钮灰。#15～16 约9.188秒起显示00:00:10、111、按钮蓝。unity.jsonl 第43～58行不可领，第59、61行可领，before.json 为10010ms、111余800000。符合原版时间和金额分开刷新及本地10秒门槛。
3. event-atlas-0009500-0011600ms #01～14，约9.774秒归零禁用，随后遮罩、金币放大和金色标题依次出现。full-frame-000010323ms.png 单个金币标118，提示点击下方空白关闭。TaxSystem 第216、237行打开及关闭 UIHomeTaxReward，独立预制复用 UIChapterReward 表现。after.json 结算1797253336367，10627×40000 = 118×3600000 + 280000。预览后又累计617ms。70001由23475至23593，一笔17e65013bcd94e8db6610d48372d237a，pending与elapsedMs清零，余数280000，税账未变。
4. 同图 #15～16 约11.421秒回税页，计时1秒、金额仍0、领取灰，11.558秒可见缴税记录总额0。timeline #19～23 显示日报、12.734秒回税页、13.1秒回Home，未见奖励重复或残留。

本片未覆盖步行、满分钟实刷、满16小时、余数再次消费、非零税合领、跨日、重启、其他尺寸及章节奖励同时打开。仅复验自然领取媒体，不以本片判定上述范围。未操作 Unity、存档或数据库。
