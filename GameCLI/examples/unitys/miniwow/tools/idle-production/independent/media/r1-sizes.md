# MW-074 R1 税页适配与满仓独立审片

本批 5/5 通过，无阻断。只读核查已有录像、CLI 与观察记录，未操作 Unity、存档或数据库。

候选 tools/idle-production/r1.json 的 SHA256 为 5ee944d9f23403a0c6f13e70cc4ea95883f5f6c26a8a75a964b821eee8f99e6e。以下文件相对 client/Library/GameCLI/MultiPartyBattle/acceptance/20261214-205023-party-074-r1/。已逐项复算 sizes-manifest.json 列出的文件哈希。sizes-window-video/capture.mp4 的 SHA256 为 67884777abe821a29d39ce81f8fef33b43df4bf33ca77820eb591e0f13eb3ab3。Unity 2022.3.61f1 编辑器窗口区域 [794,72,438,778]，VFR 350 帧，解码索引 0～14.554656 秒，片长 14.596 秒。逻辑宽 1080，画面按窗口缩放，高屏两侧留边，非真机原生分辨率。片头、切换后、片尾游戏区域完整。

按 analyze-video quick/ui-motion 查看 timeline-atlas-01 及索引，细查 event-atlas 的 A 3.450～5.450、B 10.450～11.850、C 11.850～13.700 秒。下列 PTS 按 video-timestamps.tsv 取邻近帧，点击另核 unity.jsonl 行号。

|验证|画面与记录|判定|
|---|---|---|
|1920 与模拟安全区|0～3.086 秒探索红点、税楼、税页。h1920.json 面板 x=33～1047、y=186～1710，主关闭键最低 y=42。h1920-insets/safe/info 对应底 64 顶 96，面板等比收至宽 929.6，关闭键最低 y=102.5。行 216～228 TaxClick、InfoClick、InfoCloseClick 成功。A09～14 显示说明打开与返回。|通过|
|2160、2340 几何|6.597、7.931 秒，行 229～232 和 h2160、h2340。面板宽高保持 1014×1524，底边 y=306、396，领取、说明、关闭随中心同移 90，红点底边 y=123 不变。|通过|
|2400 与模拟安全区|9.223～11.628 秒，行 233～242 和 h2400、对应 insets/safe/info。面板底 y=426，底 64 顶 96 后为 410，红点底 y=187。B05～14 说明开关成功，背景无断带，未见关键控件越界。领取发生在恢复正常安全区后。|通过|
|原页面布局、图标与说明|重新解码 SOURCE.md 对应 Tax、Main、Common 三包，哈希相同。TaxMainPage 的 infoBtn (622,347,36,38) 在 2340 屏对应 x=933～987、y=1762.5～1819.5，时间、金额、升级提示与领取、日报位置同样符合居中换算。A01、B01 可见问号、上方主线金币、下方税收与右侧日报。两档 InfoBody 与 tblanguage.Tax_Info 逐字一致，CommonInfoPage 正文顶部起排，标题为村庄收入。A10 原帧约 4.626 秒，前三项编号各占一行，末尾“16小时”跨行为“1”和“6小时”，字全、无裁切，建议改善断行。|通过，断行为可读性观察|
|封顶、领取与红点|dot-before 第 257 帧 IdleFull 激活，h*.json 税额 0，16:00:00、64.0万、通关霍尔山「5.半山营地」产出提升。行 244、246、248 点击领取、关奖励、关税页成功。B16 约 11.798 秒金额清零、按钮变灰，C01～12 奖励展开一次，C09 原帧约 12.8 秒一格金币 64.0万。13.304 秒回税页已重新累计约 1 秒、11 金币，仍灰。13.553～14.509 秒回城无弹层残留，dot-after 第 916 帧红点关闭。|通过|

原始依据为 research/code-study/managed/decompiled/HotUpdate/Zombie 下 UITaxMainView 的双源刷新、上限计时、Tax_Title/Tax_Info 和一次 ShowRewards，TaxProxy.RequestReceiveTax、LevelProxy.ReceiveIdleReward/SetIdleBeginTime 及 107009 满仓判定，tbreddot 父 107001 对应 MainBigTab 红点。UIIdleView 的独立列表及 120 秒刷新不用于该税楼入口。原作动态只据代码和组件，无原作运行片逐帧对比。

起点为 batch.py 的 sizes 声明模拟时钟，101001 起始回拨 60000000 毫秒。research/config-study/tables 的 tbidleproduction 对应该行 70001 每小时 40000，tbglobal 门槛 10 秒、封顶 57600 秒。capped.json → cap-collected.json 显示 57600000 毫秒待领 640000，金币 23475 → 663475，新增一笔 618b3cbf820748a5aa85ed4e9d950206 金额 640000，重计 2006 毫秒待领 22。同期铜锭 76001 从 1 到 2，探险等状态也有变化，不能据此将铜锭归入挂机奖励。本批不签自然等待 16 小时、精确门槛跨越、重启持久性、其他来源归因、原子性或重复领取防护。
