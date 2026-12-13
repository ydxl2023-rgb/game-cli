# 英雄系统整体验收台账

本系统最多三轮，按完整候选计数。每轮统一记录功能、原过程与 UI 动态、规范，再按影响复验。主工程基线为 b115e9a5。下列路径均相对产品目录。

## 开发与工具预检

- 2026-12-13 首次导表因本机仅有 .NET 10，e2cs 目标为 .NET 8，启动失败。对本次导出进程设置 DOTNET_ROLL_FORWARD=Major 后通过，日志为 client/Library/hero-export.log 和 hero-export2.log。未改机器运行时。
- 当前命令入口为 client/Library/UnityCLI/UnityCLI.exe。无独立 refresh 命令，使用 compile --wait，首次运行时代码编译通过。call 不支持编辑态，改由 MiniwowHeroPageSetup 复用建筑页 Editor 请求约定，未在 Play 内写入资产。观察器首次离线编译遇到旧安全区类型，改用 ViewportSafeArea，属于工具问题。
- 唯一工具预检 09:31:03 至 09:31:23，client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-093103-party-hero-preflight。真实 EnterClick、Home 读回、Return、停止。preflight-window-video/capture.mp4 原始 H264 438×780，6.847 秒，164 帧，decodeExit 0。SHA256 为 847ad52d976b8380e7570fc9f19f4d8b330b4a25e781f2795bcfce7a751ff83e。聚合画面 #10 到 #13 为主城，#14 回登录。无旧海报。
- 预检保护位于 client/Library/GameCLI/HospitalSystem/20261213-013103Z-current-user-protected 及其 protection-mirror 同名目录。typed 和完整 namespace 两份分别比对，7 值完全恢复，规范化 SHA256 为 b4a9f0d0eef521ecfce76fe4219f0d374fab5f14d8ee2a022a58c9dfb67580e7。无活动备份，Stopped、unpaused，Console error 0。正式验收另取当时最新保护。
- 预检和开发隔离数值自测不作正式验收。原始媒体、用户数据及编译缓存仅留在忽略目录。


## 第 1 轮，2026-12-13 09:38:21–09:44:44

- 整体候选 client/Library/GameCLI/HeroSystem/candidate-01.json，SHA256 为 51670119c0a2c2e40dfd495b3f6c576c274dd2e206bf441f9d669f3ef941ab95，前后无漂移。原始目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-093821-party-hero-batch。见[独立核对](acceptance/REVIEW.md)和[八段原片审查](acceptance/media-r01.md)。
- 功能、原过程与 UI 动态、规范均未通过。自然 127 取得、重复、1→2、实际集结、返城、重启，付费服务、任务、合成、通用补差、满星及重复操作已有账本证据。139 换版进入实际战斗后出现 13 次投射物选择器异常。进一步离线追溯发现自然战报也有 20 个缺选择器的旧线路动作，故两类场次都列入影响复验。
- 工具问题单列。旧 pending 原始用例假设整份库存不变，同时发生旅店交易导致断言失败。保留失败输出，按同一访问标识精确重算个人金、收入、库存、时长，pending-reconciliation.json 证实招募未重扣。三键补充读回曾两次格式不符，使用标准 JSON 成功。未为上述问题重抽。
- 产品缺陷集中清单包括混合 v3 投射物、旧提示遮挡、升星预告及技能查看入口、技能分级与属性说明、获得表现、确认层背景取消、部署交接和预制固定中文。证据缺口包括属性明细、技能图标交互、切回短屏后关开、两类战斗无异常播放。
- 本轮最新保护为 client/Library/GameCLI/HospitalSystem/20261213-013821Z-current-user-protected，与双镜像比对 typed 及完整 7 项一致。无活动备份，Stopped 且未暂停，结束 Console 0，现场 replace-console.json 的 13 条错误仍保留。

## 第 1 轮集中修复

- 按同场 ID 复核两类混合战报，冻结目标时才写入对应投射物。旧线路保持原单发播放，未松动空选择器校验。两份开发重算没有缺目标动作，需实跑验证。
- 按原页面补三组属性与说明、技能气泡、升星预告与结果点查、确认背景取消、获得效果、清旧提示和部署交接。装备导航显式传递已选英雄，村庄常规入口仍使用主英雄。原固定中文改为 Excel 文案，品质 3 使用用户指定新生成图。
- e2cs 正式导出成功；Unity 编译通过，预览核对 390 图后正式生成，216 个绑定，Console 0。gamecli verify code、Hero 局部、architecture 分别扫描 330、13、400 个文件，均无错误。R1 静态记录副本留在 client/Library/GameCLI/HeroSystem 下。
- 下一轮按影响重验合法升星后 127、换版 139 的实际集结与返回，另跑边界、合成、四档布局与新交互。沿用未变的招募、旧档、旅店独立核账和任务证据。

## 第 2 轮，2026-12-13 09:52:48 起

- 整体候选 client/Library/GameCLI/HeroSystem/candidate-02.json，1942 项，SHA256 为 0180344a7af1729f59431a27bfd852f0dae03273e980075191dce6304436ff58。原始目录位于 client/Library/GameCLI/MultiPartyBattle/acceptance，前缀分别为 20261213-095248、095727、095922，后缀均为 -party-hero-batch。同一候选未修改，后两处仅继续被断言或导航中断的未执行段。详见[独立核对](acceptance/REVIEW.md)和[原片审查](acceptance/media-r02.md)。
- 沿第 1 轮合法升星后的存档重开英雄 127 并出征，真实技能 127010201 触发，3 次冻结投射物均有目标，返村后重启通过。139 隔离换版的 139020202 触发，8 次冻结投射物均有目标，两个场次均无异常。首轮提示、部署返回、属性说明、技能交互、获得表现与固定文案缺陷已关闭。
- 工具断言两处。129 升星和未拥有预览期间，探索派遣分别带来 76001 和 77001 各一份。保留初次断言输出，按原派遣标识、事件和序号逐项核账，见 explore-reconciliation.json。合成、获得及装备跳转继续录制。
- 产品问题为确认层未解锁说明难读，属性图标白底不清晰，以及 139 的前往装备在铁匠尚未激活时只返回村庄。录像 088 后等待 18 秒未见页面。同轮按村庄常规入口实走至 60002 后打开 125，再从装备打开 139 成功。第 2 轮功能与 UI 动态未通过，规范通过。
- 三处原始证据均有候选前后无漂移记录和 7 项完整恢复。保护目录前缀分别为 20261213-015247Z、015726Z、015921Z，均在 client/Library/GameCLI/HospitalSystem 及其双镜像位置。10:00:02 正常停止，未暂停，无活动备份，Console 0。

## 第 2 轮集中修复

- 按[页面记录](UI.md)集中修复文字、属性图标、标题间距与首次铁匠跳转。未改表、村庄事务或战斗。Unity 编译通过，预览 390 图，正式生成 216 个绑定，Console 错误 0。三个 verify 均 passed，第 2 轮日志留在 client/Library/GameCLI/HeroSystem/r02。
- 最后一轮只复验所影响的说明、属性布局与交互、装备入口冷启动和热启动、村庄默认选人，复用前两轮不受影响的证据。

## 第 3 轮，2026-12-13 10:01:49–10:03:28

- 最终候选 client/Library/GameCLI/HeroSystem/candidate-03.json，1942 项，SHA256 为 72f7ccb7b36fecadd6850907050b78350f1dadaac44caf780bf0b678289284e5。原始目录 client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-100149-party-hero-batch。前后清单一致，主工程逐文件哈希复核无漂移。相对第 2 轮仅 HomeSystem.Hero.cs、UIHero.cs、MiniwowHeroPageSetup.cs、UIHero.prefab 四项变化。
- 三组均第一次通过。forge-cycle 的 012、015、025 依次为首次 139、村庄默认 125、再次 139。version-review 的 054 升星专属 25、通用 0，055 重复拒绝。stat-and-skill 复核短长屏、模拟安全区、属性图标、说明、技能及关开。139 的 13 星门槛有折行，录像确认文字完整。没有新增产品缺陷、工具中断或必验缺口。
- [独立功能及规范](acceptance/REVIEW.md)通过，[原过程与 UI 动态](acceptance/media-r03.md)通过。沿用前两轮未变的交易、迁移、任务、战斗和获得证据。三轮结束。
- 最新保护为 client/Library/GameCLI/HospitalSystem/20261213-020149Z-current-user-protected 及 protection-mirror 同名镜像。三项 typed 与完整 7 项原生值精确恢复，规范化 SHA256 为 b4a9f0d0eef521ecfce76fe4219f0d374fab5f14d8ee2a022a58c9dfb67580e7。Stopped、未暂停、无活动备份、Console 0。
