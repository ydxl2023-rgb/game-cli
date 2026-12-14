# MW-074 R3 自然领取媒体独立签署

**通过。** 独立审查人 income_media，2026-12-14。范围为 R3 税页自然领取、反馈与回城界面恢复。未见新增可见缺陷。只读复核，未操作 Unity、存档或数据库。

## 候选与证据

- tools/idle-production/r3.json SHA256 3699f90f6064336b682c62d897a10d5ebb19df12c3c633fb9df2a72fb2a5d2a9。对比 R2 清单，client/Assets 下仅 TaxSystem.cs 哈希变化，工具与编译物亦有更新。复用 SOURCE.md、r1-income.md 的原组件、协议、方法与射线依据，以及 r2-income.md 的说明排版细查。动态判断与账本均来自 R3。
- 根目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210704-party-074-r3。income-window-video/capture.mp4 SHA256 2bf61c94399ae5e8a23587a349387eec2d5326890365c2c96dd481477f0c670e。income-manifest.json 各哈希匹配，capture.json 为 closed，validation.json 解码成功。video-timestamps.tsv SHA256 504477621000db5be1dc26a847b79e117401b06f0223f7e0c85311ce7b367cea，337个PTS严格递增且与采集索引相同，0～14.002024秒，片长14.043690秒。以下为 income-review 内 quick/ui-motion 采样索引近似秒数。
- income-selection.json 对应1080×1920实际 Game View，采集(794,72,438,778)。timeline-atlas-01 #01～24 未见裁切或编辑器灰边。unity.jsonl 第46、83行定位60020及恢复，第48、51、53、73、76、78、80、82行中心射线 ClickButton 均成功。

## 实测

1. timeline #05～13 约2.1秒打开收入页，2.4秒见说明，3.2秒返回，计时推进且门槛前预览保持22。first.json 起点1797253679735，比 clock.json 开录早0.888秒。opened.json 档位101001、2006ms、22。event-atlas-0008800-0010600ms #03～05 约9.034～9.269秒由00:00:09灰转00:00:10蓝，预览111。unity.jsonl 第54～69行不可领，第70、72行可领。
2. 同图 #09～16 约9.738秒时间和数量清零，按钮转灰，随后遮罩、金币和金色标题出现一次。full-frame-000010324ms.png 可读117。before.json 为10004ms、111余560000，after.json 结算点1797253690333，继续累计594ms。10598×40000 = 117×3600000 + 2720000。70001由23475至23592，单笔1f0b2c71026a48e48a728bdab98b3abd，窗口清零，余2720000保留，税账未变。
3. event-atlas-0011100-0014040ms #01～16 约11.293秒奖励关闭回税页，新窗1秒，11.486秒见缴税记录总额0，12.259秒回税页继续计时，13.032秒回Home。至片尾未见弹窗、遮罩、奖励残留或重复出现。

本片只证实可见恢复，未触发未初始化时退出分支，无法证明后台资源释放。未覆盖步行、满分钟、满16小时、非零税合领、重启及其他尺寸。
