# MW-074 R1 联合领取独立媒体复核

本批可见流程 3/3 通过，未见阻塞本批的产品缺陷。仅核查声明的 MW-072 税袋输入和一次联合领取，不签收其他用例。审查者只读已有证据，未操作 Unity、数据库或用户档。

候选 tools/idle-production/r1.json，HEAD 3c3ecb4343124eb1ee1f826d6dc5c2afbcbcfc0c，SHA256 5ee944d9f23403a0c6f13e70cc4ea95883f5f6c26a8a75a964b821eee8f99e6e，清单 55 项本地哈希相符。运行根 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-205023-party-074-r1/。combined-manifest.json 所列文件逐项哈希匹配。combined-window-video/capture.mp4 为 gdigrab VFR，原逻辑 1080×1920，窗口区 (794,72,438,778)，缩放约 40.5%，无尺寸切换。734 帧，时长 30.595503 秒，解码 PTS 0～30.553837 秒，与采集索引最大误差 0。以下为媒体秒数，聚合图的采样目标与最近 PTS 有少量差异。combined-media/ 中 quick ui-motion 的 timeline-atlas-01/02 及同名 txt 覆盖首尾。片头与 combined-visible.png 一致，未见编辑器遮挡或采集裁切。

## 依据

直接解码 tax/tax_fui.bytes 中 TaxMainPage，包哈希与同目录 SOURCE.md 一致。核对 timeTxt、idleTxt、upTxt、goldTxt、receiveBtn 和 reportBtn 的分区。原表 research/config-study/tables/tbidleproduction.json 第 101001 行为 70001 每小时 40000，tbglobal.json 为 10 秒、57600 秒。HotUpdate/Zombie/UITaxMainView.cs 的 Init、Refresh、OnSecond、OnMinute、OnClickReceiveBtn 使用双来源、秒表、分钟更新和等待两份回包后一次 ShowRewards。LevelProxy.ReceiveIdleReward、TaxProxy.RequestReceiveTax 分别处理领取。zfoocs 的 IdleProductionInitResponse 带 id、idleTime、items，TaxInitResponse 带 gold、items，两个 ReceiveResponse 均有 items。UIIdleView 是独立页，未作为税页入口。原作依据为恢复源码和组件，没有原作实机录像，不能据此推断服务器精确结算算法。

## 逐项结果

1. 通过，税页未开时有英雄走近、驻留、交付。unity.jsonl 第 99 行载入 declared-bags.json，第 121 行 PlaceAtResident(60020) 定位玩家。timeline 01 #03～19 及 event-atlas-0004900-0007800ms #01～16 显示多名角色沿柜台两侧移动、停留，可见亮点和飞币，约 6.22～7.17 秒右侧角色靠近后再移开。第 132～133 行税余额 0→22，fixture-133-0:133 的提交 UTC 12:52:30.0598416，换算约 PTS 6.768，毛额 100、净额 78、税 22。英雄身份取自记录，多人重叠无法由图像独立辨认 133 或精确证明 0.5 秒等待。净额已在声明输入中，本次不验证生成税袋。
2. 通过，event-atlas-0027450-0030590ms #02～10，约 PTS 27.67～29.30。第 177、180 行 TaxClick、ReceiveButton。combined-open.json 第 1528 帧和画面显示累计 28 秒、主线 311、霍尔山「5.半山营地」提升提示、税率 22%、税收 22、领取可用。一次点击后金色标题展开，单个金币槽显示 342（full-frame-000028896ms.png）。combined-before/after.json 的同号收据 917e3b7ba1014d0889ac8d8f59a1f29b 为挂机 320 和税 22，玩家金币 23475→23817，税 22→0，领取计数 3→4。开页累计 28008 ms 折合 311，领取时刻按新周期起点 1797252772162−1007 推得 1797252771155，比前快照 throughMs 多 822 ms，累计 28830 ms 折合向下取整 320。显示与收据相差 9 可由点击时继续累计解释。
3. 通过，末段 #11～16，约 PTS 29.50～30.55。第 182、185 行依次关闭，先回税页，主线和税均为 0、累计 1 秒、按钮灰显。新周期 1007 ms 虽有 pending 11，仍未达 10 秒。再回主城，HUD 2.4万，场景恢复，无奖励遮罩或税页残留。第 186 行 RestorePlayer 后镜头变化属于测试复位。观察项为左上 NPC 对话气泡局部与成长标签重叠，开页前约 13.195 秒已出现（event-atlas-0011900-0014100ms #10，返回见 full-frame-000029929ms.png），未遮挡税页或领取，归属主城场景。

本段没有验证 10 秒临界、16 小时满仓、分钟刷新、崩溃原子性、重复提交、重启持久化及持续清理。日志证明探针点击调用，未从录像推定原生射线细节。

## SHA256


~~~
fa92ad76595f5f2df2b61bac28bb4e766abc332f0c0e62b0638b4148f558dcb2 combined-window-video/capture.mp4
a5e3c79734e29093231f16ebbbd059be128a6a72b95b9f192ec8e479cc2f0999 combined-manifest.json
d16ab476bf9e8c511ade1c53c33fbefeaae561de0489b101a2cb786ab747da15 combined-selection.json
7a4d388ee8c485f349a5671bd3ddcd0495f436fd7c954922ea4b24d98322b8b6 combined-visible.png
b00fbb8b457b3a397302f4e491207b6f1779c48ba070947ebac209e9b23382d9 combined-open.json
b79446a562477fd657c9fb1c55087732774415ec49f2ba5e9b8087e14e5be2f7 combined-before.json
3bbf05812040d10e699ebd5132ac282afd8ce29bfdfe6210c0af58f7d154b8fd combined-after.json
11d936ad5172a0fa44eac6eafd025122eab647565c29078b8c5eac475cd23dbb unity.jsonl
~~~
