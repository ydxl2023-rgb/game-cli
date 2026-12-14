# MW-072 第二轮独立复核

候选 candidate02 清单 SHA256 `5c3feef95905a9dd543d7d7fe46605be99b9963b0a20eaec4b663085042a1111`，批次 368.533 秒。此页是主台账附件。复核沿用 [原方法对照](REFERENCE.md) 与 [首轮未受影响证据](CANDIDATE01.md)，未操作 Unity，未改候选或驱动。

|签项|结论|依据|
|---|---|---|
|功能|incomplete|绿首场、两场声明失败、搜索、重启和交付中断可复用。自然链在本人交付后被玩家导航工具阻断。|
|原过程与 UI 动态|incomplete|六段原片可见战斗、结算、点击退出、回村、搜索和队列中途领取。自然两场手领与缺资源提示等尚缺。|
|规范|静态 passed，整体验收 incomplete|原生引用与代码无静态 error。两条旧域错误仍需单列。已核精确恢复。|

## 核验记录

原始材料均在产品 `client/Library/GameCLI/` 下。批次为 `MultiPartyBattle/acceptance/20261214-100448-party-072-candidate02/`，独立原始记录在 `RandomDungeon/independent/candidate02/`。各片采用 analyze-video quick ui-motion timestamp/atlas，可按 media-* 定位。未将状态字段当作实拍。

1. 差异集中在 BattleEntryEntity、BattleSearchView、UIBattleEntry、两处 Editor 构建与驱动。308 项绑定检查和 343 个手写运行时文件、14 系统、766 命名输入无 error。10 条 review 沿首轮。source-audit.json SHA256 `4387e86a2325f63e514869d77dc48f9dbb501ff6660bcde20e8700fdb7be32f2`。
2. natural-ledger.json SHA256 `7a1b6768c81f43debd26ac3b327bc3df2438057c50dca1bdeaa5a48000e26df7`。201002 的 c785a5d66cdb49008ce22ea361476563 三路五波胜，杀精英 7、8、8，另有总胜 1 份。材料 76001、76005、76006、76007 各 8、7、5、4。三路毛额 155、170、165，税 33、36、36，合计净 385、税 105。当日提交 24 份及税 105，旧账已领 481，余额 105。natural-1-walks 821 帧中 29 帧有图标，七人各自抵点距离 0，在跨过 0.5 秒的首帧提交。natural-1-battle 4.3 秒预览，7.3 秒集结，15.8 至 72.7 秒交战，73.6 秒结算，76.8 秒回村。natural-1-return 可见英雄从右上接近建筑与飞物。
3. declared-201003-ledger.json 与 declared-202001-ledger.json 复算三路全败均无收益。蓝色首地区杀精英 2、1、4，地区二为 0、0、0。前者原片 3.5 秒预览、15.2 秒三路交战、67.2 秒结算、69.5 秒回村。后者 4 秒黄色地区地图，14.6 秒见另一战场，31.9 秒结算，34.2 秒回村。两者均是声明解锁输入，非自然进度。
4. search-visible 4.1 秒进入，25 至 27.5 秒地图标记变化，回地图与重开，30 至 35.7 秒变更画幅并关闭。真实短期限输入在 639328109546424903 ticks 到期，快照中可用 3→2，探索补到 3 后声明券 1→0，仅付一次，换出三个独立同定义实例 11f33、26248、fadcb 前缀。拒绝、重开与重启保持。1920、2400 实点，2160、2340 几何。声明时间覆盖九时点及离线，区域二三个同定义事件点不同。26 个真实 TaskEntity.Apply 接受匹配、拒绝重复和非法参数，事件输入来自观察器组装，不能据此称 26 个玩家任务自然完成或已经运行完整生产发布链。
5. boundary-Qualification 资源未齐 202002 返回 Locked，号角保持 20。boundary-Pay 实际扣 20→19，换位、重启保持冻结结果，取消后 19，无重复或过期写入。boundary-TerminalCases 使用声明战斗，0、1、2、3 路胜总材料 0、4、11、15，零金币全胜 15，旧场全胜 0。queue-interrupt 8.7 至 10.1 秒可见税页 22 手领清零，另有人继续交材料。interrupt-before、after、final 待交 25→24→4，剩余 125、129、143、138 被远行、服务或死亡阻塞，重启无二次领取。
6. HospitalSystem/20261214-020448Z-current-user-protected 的 typed 与 completeNamespace 分别和镜像、SHA256 一致，原始 namespace 与恢复结果、typed-backup.fingerprint 与 typed-restored 均一致。终态三个播放标志 false，未见活动 MW024 备份，六片均封片。natural-console 两条 previous domain invalid GC handle 无堆栈，其他组与最终错误 0。

## 尚缺

walk-60020-0 有输入及 13 个可用指针、路径为空，玩家未能继续领税。natural-failure-state.save 与 natural-1-04-arrived 逐字段相同。可从这里继续，验证事件和税分别领取、防重、第二真实来源、完整重启。仍需核实缺资源提示、空奖励、跨日未领余额独立、日报可滚动与空态，并区分任务消费与真实发布证据。
