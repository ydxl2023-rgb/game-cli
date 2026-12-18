# D-FIX 第二批连续挑战

## 资格与输入

2026-12-18 只读核对已落盘的原生命名空间。用户真实档的探索创建日为 12 月 12 日，旧首通止于 101002。实跑前另由原保护工具读取当时最新档，测试仅使用下述隔离链。本批脚本不补充物品、英雄或养成数据。历史接续链含已授权辅助输入，不能据此证明从零开始的自然经济。

原始文件均相对 client/Library/GameCLI/Continuous。固定资产和历史记录保持原样。

|来源|检查点|SHA256|
|---|---|---|
|MW056-R3B/20261217-120105-602e7a8b|00061|1f4320af9be0c08f9f23d77af349f2c377453a764f0c8aec3e59964208ec85c4|
|DFIX-R2/20261218-022305-3140aa53|00029|767d4026a0ed5e8e5c8dbe17c9773984ff9aee790adbe1ef85ff0b72a4534cf1|
|DFIX-R3/20261218-023713-fe99c62d|00010|d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd|

reopen056.terminal 复核第 40 章和 326 条任务收据。r.links 按 source、transactions 的 parent 和 sha256 串联前批 29+10 份检查点，核终点恢复证明。R2 首通后仅 3 人上阵，R3 真实复战、快速部署后有 15 名健康成员，三路成员 power 总和依次 2436726、2414496、2395621。地区 8 末关推荐为 2386940。战力值仅供安排阵容，无法预判战果。

ExploreEntity.ReadServerDay、AreaDayStart 按 ExploreHornSetting[1] 的 UTC+8 和 explore.createdDayTicks 计算。该链首日为 2026-12-14，地区 6～11 的时间条件分别于 12 月 16、17、18、20、23、28 日零时达成。12 月 18 日可依前置推进至地区 8 共 94 关。后 80 关另受日期制约。每区仍须前一区终关和真实解锁集合，绝不靠时间推定业务资格。

## 运行

使用 pwsh.exe，在 miniwow 产品根目录运行。默认命令只读，--build 沿用前批外部探针编译参数，以当前程序集重建隔离 DLL。每次重编后用未使用的标签。只有 Unity 独占操作者在工具预检或正式交接后可调用对应 --execute 命令。正式用例须沿用本批唯一台账。

```powershell
$batch = 'tools/fixed-battle-expansion/area06-10-174'
python -X utf8 -B "$batch/live.py"
python -X utf8 -B "$batch/live.py" --build DF174B
python -X utf8 -B "$batch/live.py" --observer DF174B --execute Pre1
python -X utf8 -B "$batch/live.py" --observer DF174B --execute R1
python -X utf8 -B "$batch/quick_index.py"
```

Pre1 仅用于一关、列表首尾滚动、射线、奖励、分片、重启与恢复预检。预检不会被正式接续或统计为正式验收。正式会话的 R1A 等后缀仅表示同一冻结候选的后续会话。先核实是否已经消耗轮次，严禁重置台账。R2、R3 限定未通过及受影响项目，已通过关卡自动从原始顺序剔除。没有合法前置或到达日期界限即停。

## 保护、证据与异常

独占操作者已执行 DFIX174-Pre1/20261218-060011-fd7b173a，102.250 秒。106017 的三路均胜，结算 00003、回城 00004，70047 从 190 到 192，70008 从 20830 到 20930，唯一收据。片 1 在 25.967565 秒观察集结，35.417951 秒见战斗，62.757747 秒观察结算，66.750139 秒回城。7 份检查点、两片原始 MP4 和 PTS 哈希已复算。完整 Stop/Play 后 00007 终点为 restored-map，最终 Console 无错误，原档及原生命名空间精确恢复，无活动备份、遗留录制或暂停。预检实际列表为地区 6 的 30 行，40 行列表需另验。

- 复用 preflight_chain.execute、protect_current_user、verify_original、Continuous 和原生窗口录制。开始前检查活动备份、遗留录制、最新落盘状态、存储空间、观察器及程序集哈希。运行中以原双镜像保护和受控输入为准。Home 登录继续先处理签到与自动首充遮罩。
- 以 tbbattlearea.Boss 原序生成 174 关，核正式 ExploreArea、BattleEntry、FightLane、FightRule。连续操作沿用 UIBattleStage.SelectClick、集结、DepartClick 和 ContinueClick，按区切换真实地图。对首关及跨区使用列表首尾滚动。检查点不改写前置。结算按实际 attemptId、三路战报、首通记录及七项物品变化比对。firstClearRewards 是定义，grantedRewards 是实际到账，二者分别比对。出发前检查点用于隔离普通经营变化。
- 沿用现有录制监控，回城后按录制时长主动 roll，预检明确触发一次。每次地区完成后执行完整 Stop/Play，复核收据、首通、钱包和地区。中断走原 finally 恢复路径，先核 restoration、最终 Console、未封片、活动备份及未结事务。发现无终点、交易不一致、异常中断后哈希变化、来源断链等，禁止自动重发。对异常中断单独审阅实际最新提交和未结算场次。
- quick_index.py 仅索引 DFIX174-* 已恢复会话。quick-sessions.csv 保存会话、来源和恢复证明，quick-clips.csv 复核视频及 PTS 哈希且列出关卡范围，quick-fights.csv 的 PTS 格式为片号/零基帧/秒。余额顺序为 70047、70008、83101～83105。缺少 PTS 表示尚无该时点的充分媒体证据。中断后无 visible 检查点的场次要回查原始交易和战报，不能当作失败或成功。未封片或自动分片跨关键动作仍需独立复核。实际结果见 [验收记录](ACCEPTANCE.md) 和 [轮次台账](ROUNDS.md)。


## 本次实际停止点

R1 中途获准调整采样方式，20 关安全回城后取消并由原保护工具恢复。R2 已为 live.py 增加 20 关上限。实际 R2 使用 list_review.py --execute，仅复核 UI。上述命令为历史重现说明，当前不要重跑正式会话。R1 的最后两片另用 report/media_index.py 索引，完整索引见 [录像](clips.csv) 与 [场次](fights.csv)。
