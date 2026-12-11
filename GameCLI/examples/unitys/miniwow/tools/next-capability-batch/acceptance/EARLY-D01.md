# 早跑D01：独立结果与退修

2026-12-06。R独立于M/A/B实现，持明确Unity独占完成本轮；没有修改产品/Assets/源表/数据库或Git。候选 `client/Library/GameCLI/MultiPartyBattle/next-capability-early-d-01/manifest.json`，SHA256 `021c03732a7207e52618bf974d850f8dc97411d3c7845c6d13953448e9c25426`，6128项前后无漂移。本轮只早跑D及合法招募，不验当前仍有已知制作缺口的A。

外部观察器复用章三/多人独立源码，正式csc编译结果 `client/Library/GameCLI/NextCapabilityBatch/acceptance/observer-early-d-01/compile.json`，DLL SHA256 `77f3955724ffe20cee428b00465aec106b9c20cb268c2299e4b3a75419862a8d`。当前M提供代码/架构/编译记录作为交付前置；本轮不重新宣称R执行这些检查，也不签全部能力或工单。

## 结果

|项|结论与证据|
|---|---|
|真实铁匠修复与10010|通过。原第三章末自然检查点SHA `47a499cdfcbfc056a7073ff69b1e19c22792703a2123bbc91f15ad227dedf4b6`，真实走向60002/ForgeClick/RepairClick，玩家金币21010→19910，铁匠0→1，修复不预发材料；随后独立真实手领10010得微光10/训练物100，重复意图不重发，奖励自然清理到queue0/tracked0/rootChildren2，原Play Console0。|
|60432/3036对话与所有权|业务通过。TaskClick真实导航，原3036逐字两句与原铁匠立绘、唯一UIRecruit且经营页0；第一句后正常Return/完整Stop/Play，任务仍Active，无未确认奖励；重开完整两句确认后才Completed，手领前库存/收据不变。|
|60432材料发放|业务到账正确，表现/清理失败。真实TaskClick手领铜锭30/微光15，最终铜30/微光25，收据60432唯一。UIHomeOpening.PlayRewardQueue在Rewards.cs:79抛IndexOutOfRangeException，20秒后queue0/tracked0但rootChildren2→3，残留inactive RewardIcon(Clone)。原Play立即保存Console1；未重启或清错冒称通过。此项退M，未签收D整体。|
|第6名合法取得|通过本次实际路径。沿同候选真实60432已领后typed原字节继续，未注入归属、资源或seed。5次实际普通招募依次139/143/143/139/127，前四重复各10碎片，第五新127；regularCount3→8、81001哨5→0、归属5→6，部署始终原4人，完整重启保持。有限哨子的一次实测结果不推广成保证机制；没有新增补给/保底/扩池。|
|60644/3041第二参数|通过独立声明fixture。配置数组实际属于章5，不按任务编号猜章界；仅声明该对话的已领奖前置/村庄3级，不当自然章证据。真实TaskClick到60004，原3041文字/立绘、唯一对话所有者，正常Return/完整重启后仍Active；最终确认才Completed，原奖励手领/重复不重发且自然清理Console0；再点HornClick打开普通招募、对话实例0，关闭恢复Home输入。|
|自然章节|未完成。合法自然档实际到章4/60330 Active；C发现/号角/随机结算/税金规则未批准，未造事件、税金或跳任务。MW-028/029/031均不通过；60644fixture不跨越该阻塞。|

自然D失败run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-091959-party-natural-prefix/`。核心证据 `natural-before1100-forge-repair.json`、`natural-repaired-before-any-reward.json`、`10010-after-hand-claim.json`、`3036-first-line-before-interruption.json`、`3036-first-line-restored-without-completion.json`、`60432-before-final-confirmations.json`、`60432-after-hand-claim.json`、`original-play-console-before-teardown.json`，完整CLI与恢复记录同目录。20秒轮询的RewardFlow scalar在unity.jsonl完整保留，工具超时前未写汇总trace，但不丢原始观测。

招募run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-092452-party-natural-draws/`。输入是上述run退出前原CapturePreferences字节 `fixture-preferences.json`（历史Session字段名不代表注入夹具），SHA256 `35688b5f074fab70e620b2741c90189a3eb6a1f06eb8de229bff156adbce4d54`，无修改地继续真实已领奖状态。结果 `natural-draws-scoped-result.json`、五份draw-ledger及提交快照、完整重启快照。后续真实6英雄输入为 `natural-draws-continuation-final-natural-preferences.json`，SHA256 `f33769316580d3731c86065ea164a00f255c0355a7cde8be703f708dfd0375d8`，部署仍4人；可后续真实手动加入143/127，不自动迁移或伪部署。

第二组run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-093005-party-dialogue60644/`。声明文件与逐字段前后差异 `client/Library/GameCLI/NextCapabilityBatch/acceptance/fixtures-early-d01/dialogue60644.origin.json`；fixture SHA256 `385e6c4045d52f600355dfff349a4f92e4a1a6ce98f01e3b6913c5c0a2612f25`。结果 `dialogue60644-scoped-result.json`，确认、收据、原Play Console与完整恢复均保留。

## 视频及静态边界

三段自然D、五抽一段和第二组两段，共6段实际渲染录制。原帧/frames.tsv/哈希留各run的raw-manifest；沿既有encode_recording.py按真实时间戳生成观看副本，唯一变换为已有GPU帧上下翻转。媒体目录 `client/Library/GameCLI/NextCapabilityBatch/acceptance/media-early-d01/`，各子目录video.json记录来源/视频哈希与原帧未变。

每段均执行analyze-video quick/ui-motion scan，实际阅读全部聚合图及txt时间索引；3036重开段另inspect4.3–5.3秒（首次立绘短暂白图后原图正常）及10.1–13.7秒（完成/领奖区间）。可见真实场景行走、逐字/立绘、经营页关闭、招募轮转/重复碎片/新127和返回。3036奖励缺陷由原Play异常及真实残留对象判定，压缩录像不能单独证明原子性或清理。未执行本轮1920/2400安全区专项，不凭旧布局不变宣称新立绘全部尺寸已独立通过；后续按候选差异补必要端点即可。

制作阶段已知50003校验异常在Play前独立存档，正式进入Play后、任何业务前仅清此已知旧错；招募无关专项另独立保留D失败错误后清基线，D项仍failed不抹掉。捕获utility与旧protect均按秒命名，一次同秒双capture触发exclusive-create拒绝，未进入Play/未改档，保留空run后重试，不是产品缺陷。60644fixture工具初稿错误假设章6，正式生成前以源数组查得章5并纠正，未加载错误夹具。

## 原档与交接

每轮开始重核本次原档；完整native7值与0857逐值一致，另双备份新捕获，停止态live/typed明确N/A，不为读取强开Home。0900最初原Home证据继续保留。三轮结束均正常Return等Home实例0，登录态用正式PlayerPrefs还原引擎session缓存并Save，再原Backup/Restore/Fingerprint及Stop；最终完整namespace逐值等于唯一0857目标，SHA256 `7258e8615d9ae43871bf7179848094944533d258164023a324cf747f608b5eef`，无活动backup、UnityStop，原Play与Stop Console按各run保存。最后只读再验 `early-d01-final-integrity.json`。

唯一产品退修：补齐60432新材料76001的原图/配置映射及奖励实例自然清理；M已核得rewardItemIds/sprites和HomeBuildingItem均缺76001，不能只补图。由M合入新候选，R只按精确差异复验该领奖和新资源路径；自然取得127及未变对话/路由证据可评估复用，但不得把本轮D失败自然前缀拼成完整第四章通过。
