# MW-074 R1 真实旧档升档媒体独审

本批通过，未见阻塞缺陷。仅验隔离旧档升档，绝不计入主线进度。

- 候选 tools/idle-production/r1.json SHA256 5ee944d9f23403a0c6f13e70cc4ea95883f5f6c26a8a75a964b821eee8f99e6e。
- 运行目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-205023-party-074-r1。promotion-manifest.json SHA256 b9b13b05db0d75deff7d9d46884407e08ccbe1494056334adec1774c089e343f，清单各文件哈希相符。promotion-window-video/capture.mp4 SHA256 0475edacd28576f98d6ae95b5c4de4e88c3b13c962b63adb14b1f90a03ec1ed7。
- promotion-selection.json 逻辑 1080×1920，窗口区域 (794,72) 438×778。2058 样本，解码退出 0，video-timestamps.tsv PTS 0–85.709693 s，按墙钟 VFR 审 0–83 s。以下为 promotion-review 聚合图同名索引近似秒。首次 quick scan 自动将缓存定位 Git 根 .ai-debug/video-analysis/capture/quick，显式指定 OutputDir 重扫后只采信运行目录图。

## 输入、动作与可见结果

1. unity.jsonl L256–276 恢复 client/Library/GameCLI/MW054/20261214-105718-late/0368-claimed-60978-natural-preferences.json 后重启登录。SHA256 7fd0315f8ea523eba2fcac4d2c8f56f9f6f687ca631dad8037e234e6885d0131。旧 village 无 idle，已过 101001–101004，战斗收据与 promotion-start.json 一致。任务 60212 Claimed，初始 101001，elapsedMs、pending、remainder 均为 0。
2. timeline-atlas-01 #01–16，0–11.5 s 村庄、地图、选关、三队集结、出发进传送门及转黑。L281/285/287/289/294/313 对应地图、关卡、101005、集结、出发和继续。actual-stage-101005-pointer.json 首命中 SelectClick，departure.json 出发可交互，实际点击首命中 DepartClick。
3. 01 #17–24、02 #01–24、03 #01–18，12.955–80.486 s 三路独立攻击、首领提示和血条变化，中下路先成功，上路继续战斗后成功。event-atlas-0080800-0083000ms #01–16 三路成功后出现三队结算及奖励、返回按钮（81.232–81.376 s 采样，邻近解码 PTS 81.254860、81.348066），随后载入，82.814 s 可见村庄 HUD（邻近 PTS 82.803096）。L487–492 返回首命中 finalReturnButton。采样未见明显裁切、跨路错位或战斗残留。
4. departure、settled-route、promotion-end 三份 JSON 同一 attemptId 53f58f0c6f764e1e966b777ff783c18a，finished 由假转真，最终 mode 0、wins 3/3、won 真，新增唯一该收据和 101005。首胜由关卡集合差及收据佐证。

## 档位核对与边界

原 HotUpdate/Zombie/LevelProxy.HandleNotification、RequestIdleInitData 与 SetIdleBeginTime 处理解锁及起算。zfoocs/IdleProductionInitResponse 提供 id、idleTime、items，UITaxMainView.Refresh 按 id 查表。research/config-study/tables 中 tbfeatureunlock 1048 对应 tbtask 60212 领取医院收入。tbbattle 1-1、1-5 序号 1、5 对应 tbidleproduction 金币 70001 每小时 40000、40500。按本地契约复算，throughMs 1797252846280→1797252931291，elapsedMs 85011，终档 101005。由两档速率反推旧段 82860 ms、新段 2151 ms，82860×40000 + 2151×40500 = 944×3600000 + 3115500，吻合待领及余数，切换约为采集起点后 81.058 s。该时间由账本反推，无独立逐帧提交时钟。

本片未打开税页，不能据此声称界面直接显示两档速率、已领取、重启持久化或原服计算细节。仅查已有证据，未操作 Unity、用户档或数据库。
