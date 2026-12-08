# MW-064 early01 独立集成结果

R `/root/inn_acceptance` 于2026-12-08按M冻结候选和独占租约实际重放。仅签本文限定的早期集成证据，**不签完整旅店功能、最终UI动态或代码规范，不据此将MW-064/MW-022置done**。最终候选继续按[MATRIX](MATRIX.md)验收。已交还Unity；最终状态Stopped/unpaused，无活动backup。

## 候选、输入及方法

- 候选：`client/Library/GameCLI/InnSystem/early01/manifest.json`，6697文件，manifest SHA256 `0eb1e1fe30761f29e71f0fbe82a5c53889f9cae6d5c7b8b159b10138b7907c1a`；结束后文件数及SHA完全一致。
- 合法输入：`MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json`，SHA `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`。旅店1、主125行动力60%、129/133原dispatch为0、鱼48、食物0；保留原钱包/任务/seed。没有改鱼、本人币、行动力、到达、任务结果或deadline。
- R重新编译外部只读observer，采用正常启动/停用、实际原生指针/首射线和实际Game View分段录制。使用当前旧页8次`CraftClick`，没有调用历史`PrepareReplay`。新增完整UI尚不在该候选。
- 原始目录：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261208-113923-party-inn-early-nonprimary/`；逐文件bytes/SHA见[EARLY01-INDEX](EARLY01-INDEX.json)。`unity.jsonl`、指针前后实体、只读轨迹、录像原帧manifest均留存。

## 独立复核通过的早期范围

`audit_early_trace.py`对778个观察样本、96.339秒逐笔核验，输出原始目录`early-trace-independent-audit.json`，SHA `4d5e843b3f2c410e58d3511203bd61490d9a9b9f112af60306481a7177bbc670`。

|实际行为|证据与结果|
|---|---|
|8批手动制作|每个真实点击同帧鱼−1、成品+1、全局及77111产物计数+1；钱包不变。3秒为后续表现，无第二次经济提交。|
|129/133已有耗尽恢复|分别从真实位置走RestWaitPoint，再走RestPoint；到店本人各付17，4秒后各恢复原生stamina5/5，离店再探索。|
|129/133新一轮真实耗尽自动返店|各自真实探索后耗尽0、返城、等候/到店、本人再付17、恢复5/5并再次Departing。第二次收费分别在轨迹89.505秒/89.145秒；身份、食物和账本不串。|
|主125自然耗尽并服务|同一轨迹主英雄60%→0→真实回店本人付17→100%→继续探索。属于观察到的有效事实；本轮脚本主目标是非主英雄，最终候选仍重验主链与首次引导。|
|5次付费及5次完成|每次首次paid样本均位于RestPoint的XZ(−19.59,−5.33)，前样本为未付GoingToRest；本人−17、食物−1、收入+17同时变化，其他本人钱包不动。各截止差4秒；截止后完成收据与对应恢复各一次；恢复前后dispatchId不变，未以重建dispatch掩盖恢复。|
|自然产出守恒|探索计数增：采药6、钓鱼6、采矿3，总15；对应草药+6、鱼+6、铜+3。总鱼48−8+6=46，食物0+8−5=3；全局制作3→11，用餐3→8。|
|真实收入领取|玩家走入原范围时原收入51被实际领取；玩家币21371→21422。新5餐收入85，最终旅店85；没有把领取当赠币或本人收入。|
|Console|业务段0条；原始baseline/console独立留存。|

付款身份/visit/start/end/逐阶段位置和实际模型animation/visible详见审计JSON及`actual-inn-world-frames.jsonl`。观察采样不能独自证明事务代码的原子性，最终代码审查仍必需。

## 视频复核与边界

已读analyze-video技能，分别先scan两张聚合图及时间索引，再inspect疑点：制作段8～14秒、第二循环43～53.4秒。聚合图和索引复制至各段`analysis/`，避免缓存覆盖。源逻辑视口1080×1920，实际帧按时间编码，review为720×1280；不冒称原生1080p录屏。review只做D3D11垂直翻转及缩放，原帧不改。

- `01-crafting-and-first-paid-service/review.mp4`：42.04秒，SHA `bf708a1f95cb15b10e73450f5f32e7605d6c0d166a54f9870c2d40b14829aca7`。可见真实走路、旅店打开、制作进度及原料飞行。旧页没有新增逐英雄列表，不能签该UI。
- `02-real-depletion-return-and-second-meal/review.mp4`：53.48秒，SHA `eded96c2b78139ddcdca0531486aac1024252430b33312ae0f8b99d9ff9a64cc`。可见真实地图探索、关图、回城进店隐藏、出店显示和恢复反馈，与身份轨迹及账本互证。

early01仍保留[INN-R03](DEFECTS.md)出店反馈期间额外阻挡动作缺陷；最终候选必须修复复验。R01/R02源码修复尚待最终重启/旧档生命周期实跑。容量3满员、完整多档、0秒、自动生产、并发、首次60110、重启迁移、竞争、安全区及最终规范没有在本批签收。

## 用户原档恢复

唯一恢复源是本次开工`InnSystem/20261208-030725Z-current-user-protected/protection.json`及镜像，非历史用户备份。正常停用/持久化后完整原生7项逐名称/类型/值精确一致，typed一致，完整namespace规范化SHA `a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca`。结束`activeBackup=false`，03:45:20.289Z Stopped/unpaused/no transition。详见`restoration-summary.json`、`full-native-namespace-restored.json`、`typed-restored.json`及`final-editor-status.json`。后续若用户进度变化，须重新保护再测试。
