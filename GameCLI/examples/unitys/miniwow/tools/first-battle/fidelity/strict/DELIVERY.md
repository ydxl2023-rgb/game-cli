# MW-024 首关101001整改交付

2026-12-01。**本页为上一轮交付记录；“严格视觉通过”的结论已被用户指出的差异推翻，不能作为当前精确还原通过依据。** 当前目标继续整改首关战前、战后，研究、开发证据及未关闭问题见 [exact/SOURCE.md](../exact/SOURCE.md)。历史功能用例结果保留，当前候选需重新独立复验。

按原客户端源码和参考视频04:00–05:10还原选关、集结传送、三路攻击/技能/受击、逐路与总胜负、回城和首通手领。Game View为720×1600，战斗设计画布1080×2400。缺失特效按原播放表与视频连续帧重建，现有原生粒子、网格、纹理、Spine和UI素材保留来源，不用整屏截图替代交互。

## 验收证据

- [最终独立报告](../acceptance/strict-round5/REVIEW.md)：第五轮完整实际点击、66.906秒录像及1337原始帧，署名/战力图标、Boss末击、结算肖像及职业格全部通过。
- [Unity完整实录](../acceptance/strict-round5/unity-playthrough.mp4)、[原始CLI](../acceptance/strict-round5/unity.jsonl)、[原始帧与索引](../acceptance/strict-round5/raw-capture.zip)、[SHA-256](../acceptance/strict-round5/raw-capture.sha256)。
- [第四轮功能专项](../acceptance/strict-round4/REVIEW.md)：正常胜负、失败重试、重复领取/重登、旧档、快速重进、迟到旧场A回调均重新实测通过。第五轮只有展示改动，功能专项证据沿用该轮。
- [代码检查](code-full.json)和[架构检查](architecture.json)为passed，Unity编译成功，最终Console error=0。每组测试退出前Restore并核对原存档指纹。

## 数据与机制

满血按模型125/129/133余血65/58/44，弱队0/0/44，沿用v2伤害基线。胜利前不提交通关；首胜未领为19000，手领400后19400，重复领取不加钱。先按1→3→2预警，再按1→2→3结束，三路全部结束后汇总。

本地动作数量与原服务器战报不同，逐路普通/Boss间隔是披露的表现适配；技能命中时间和原动画依播放表，未声称恢复原服伤害公式或随机战报。原包缺失项及本地重建来源见[SOURCE.md](SOURCE.md)，新增配置结构与正式CLI数据写入见[SCHEMA.md](SCHEMA.md)。

交付608文件哈希见[CANDIDATE.json](CANDIDATE.json)，独立验收后回读一致。全部改动留在当前工作区，未提交或推送。失败的开发自录与各轮退回报告保留，不能替代最终通过证据。

## 静态人工提示

GamePlugin资源为空会报告装载失败；ActorEntity/HomeEntity拒绝无效输入不留半初始化对象；HomeScene缺引用明确返回false；TaskEntity缺可选领奖接收器返回MissingRewardReceiver。Editor分支用于编辑器资源加载，Player构建本轮未执行。UIHome的既有动态数量“万”单位仍属历史格式，未宣称全主城本地化。真实账号货币、解锁入口和居民任务状态与原片可有差别，回城恢复按同档入场前后比较。
