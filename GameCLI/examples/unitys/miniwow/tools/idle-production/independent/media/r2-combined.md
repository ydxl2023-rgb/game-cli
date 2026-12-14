# MW-074 R2 联合领取独立媒体复验

本批 3/3 通过，无新增阻塞问题。只读已有证据，未操作 Unity。候选 tools/idle-production/r2.json，SHA256 b01a34a8f26bd9ed041c7ddcdeedd141984a0227e9d70fea09f277ca73422f5d，清单 61 项与本地一致。R2 新增 UIHomeTaxReward 预制与脚本，税页、结算、奖励关联及文案也有变化，因此本次重新核查整段可见流程和两来源金额。复用同目录 SOURCE.md、r1-combined.md 中原组件、原表、代理和协议依据及未改的英雄交税路径研究。原 UITaxMainView.OnClickReceiveBtn 汇集两份结果后一次 ShowRewards。本次独立弹窗的可见验收以一次反馈及分层返回为准，媒体不能证明脚本依赖隔离。

证据根 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-210114-party-074-r2/。combined-manifest.json 所列文件哈希匹配。逻辑 1080×1920，采集区 (794,72,438,778)，约 40.5%，未切尺寸。746 帧，时长 31.089535 秒，解码 PTS 0～31.047869，采集最大 PTS 误差 0。combined-media/ 内 quick ui-motion 的 timeline-atlas-01/02 与 event-atlas-0028000-0031080ms 均有同名 txt 索引，时间约取对应近期 PTS。片头与 combined-visible.png 一致，首尾及过渡未见外部遮挡或画面裁切。

1. 通过，双来源就绪。unity.jsonl 第 98 行载入 MW-072 声明输入 declared-bags.json，第 121 行定位玩家。timeline 01 #03～23 至 02 #12 可见角色走近柜台、停留及离开。fixture-133-0:133 已提交，毛额 100、净额 78、税 22。第 179～180 行点击 TaxClick 后，末段细查 #02～03（约 28.22～28.40 秒）与 combined-open.json 对应，累计 29 秒，主线 311、税率 22%、税款 22，领取按钮可用。
2. 通过，单次反馈及金额。第 182 行 ReceiveButton 成功。timeline 02 #14～18 及末段 #04～10（约 28.50～29.84 秒）呈现遮罩、金币槽放大和金色标题展开。full-frame-000029418ms.png 可读「恭喜获得」「奖励」、单槽 346 和底部关闭提示。combined-before/after.json 中同号 2c7d45fb006d40db81cea30f8d86e747 分记主线 324 和税款 22，金币 23475→23821，税余额 22→0，领取计数 3→4。按 101001 每小时 40000，前快照 28003 ms 产生 311，领取时由 1797253427983−1012−1797253425726 推得再累计 1245 ms，29248 ms 向下取整得 324。页面秒表先行，原页秒表与金额分别按秒和分钟刷新，弹窗金额与实际领取一致。
3. 通过，分层关闭。第 184 行 CloseClick 后末段 #11（约 30.01 秒）回税页，两项归零，计时 1 秒，领取灰显。after 的 ReceiveButton 不可交互，新周期 pending 12 尚不足 10 秒。第 187 行再次 CloseClick 后 #12～16（约 30.22～31.05 秒）主城 HUD 和角色恢复，无重复弹窗、穿透关页或遮罩残留。尾部镜头变化对应第 188 行 RestorePlayer。左上场景气泡与标签局部叠放和 R1 相同，开税页前即有，未遮挡收入操作。

未由本批推断英雄身份与精确等待时长、10 秒临界、16 小时满仓、重复领取、持久性或后台清理。原作动态依据限恢复代码与资源。

## SHA256

~~~
6907cd8feb14170fe4a2f856d4186ebbfbc043f7c52339139ce2f4ac040f51ba combined-window-video/capture.mp4
bfdf3966d1c22934d44b69795c452f180b82088ef1ce8aff1182af3b7d0afe2a combined-manifest.json
d16ab476bf9e8c511ade1c53c33fbefeaae561de0489b101a2cb786ab747da15 combined-selection.json
8719b6c62280b97a6aaf890d3f52bda32047b4dbfeffff36a9c10b0756ca9562 combined-visible.png
f952f09ac68f78696bb087c5e1a663af11ed5c71a2164b15a1a490fb97cecbcf combined-open.json
ae97690d6c45d235170154f9344e1ea9ac775ac2eb3cda7c41ef1f26efc6010d combined-before.json
203bf03ef89622e925e16981432e3b188971d624fb7918da621d89f69d3cb926 combined-after.json
6ac090ba01600e529c9ce759ffef957aa77b3cbdb4008ef2eb465140d4bad68a unity.jsonl
~~~
