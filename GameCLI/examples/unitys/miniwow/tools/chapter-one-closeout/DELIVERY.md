# 首章闭环收尾交付

2026-12-03，前两步完成。MW-024、MW-015、MW-017、MW-025 已依据当前版本独立验收全部更新为 done；MW-026 保持 planned。

[独立验收报告](acceptance/REPORT.md) · [39项机器汇总与证据哈希](acceptance/SUMMARY.json) · [实施机制及原始问题记录](README.md)

|任务|完成结果|
|---|---|
|MW-024|首战胜败、手动400一次、返回Home、资源/模型失败、关闭重入、战报/奖励所有权、旧档兼容、四高度安全区、被动世界标记独立验收通过。|
|MW-015|自然开场、真实原生视频结束、携水/救援/招募等完整Stop→Play恢复、跳过/取消及准备中退出通过。|
|MW-017|医院claimed60004、旅店/首图claimed60101及直接请求、显示/锁定组合、未实现反馈、重登条件独立通过。|
|MW-025|同一独立全新档自然完成18项、首战、手领400、第二章边界60212及完整重启恢复；库存、英雄金币、收入和收据全量对账通过。|

本轮补齐医院原标题、实际人数/收入的被动投影与集结覆盖；修复完整医院制作漏掉既有组件及覆盖共享导航绑定的问题；补齐60106哨子奖励的原物品名称/说明/图标显示。开场使用实际Prepare/Play/loopPointReached及借用原生纹理，释放时解除引用；首章1→2使用显式源表配置并复用既有OpenChapter，不重复发奖，不增加第二章玩法。

唯一签收候选为[candidate-reward-repaired.json](candidate-reward-repaired.json)：5290文件，SHA256 `6e26125ab9d715c23b837dd32166f778008f05ea65cd7459ee5e01e7fa27d829`。早期两个候选的真实缺陷、失败录像/CLI及验收工具修正均保留，不能作为当前通过证据。

独立验收39个required检查全部通过，无required failed/incomplete。当前[final-fresh-01](acceptance/final-fresh-01/scoped-result.json)从Movie开始，全部18任务Claimed；领取60111之前18710金币，手动领取之后19110，重复领取不增；完整重启后仍为第二章60212。实际治疗、实际探索、已付费且原生视频有帧时均执行完整重启，恢复不重复消费。

四档1080×1920/2160/2340/2400各普通/模拟安全区共8组，32张原始PNG逐张匹配目标尺寸；真实地图、集结、战斗、结算、返回及标记均通过。实际人数1/收入50补测及地图先开、入口后加载的158个EndOfFrame样本通过。marker-only官方dry-run/apply/apply全部5290哈希不变。完整医院重建是开发实跑证据的独立复核，未冒称由验收者重新全量制作。

最终编译、32原生预制、5组Metadata、Console0通过；代码检查0 error/7项既有review已人工说明，架构检查通过且源码哈希与当前版本一致。development源码漂移仍stale，未刷新共享基线，不声称完成所有参考源码的全量审查。

当前用户采用真正的GameCLI/Miniwow命名空间，原始三键归档及镜像SHA256为`ebcf493b53daae801f8412944e06aa8e6b2eb882fa86150820f5398a1d22d965`。独立[48轮保护审计](acceptance/final-integrity-audit.json)确认原用户typed指纹、原生键存在性/类型/字节全恢复，5290冻结文件无漂移，Play完全停止；root收尾再次核验一致。备份原文仅留在被忽略的本地目录，不上传当前用户存档。

root另核对机器汇总111份证据文件SHA后才回填数据库。回填前后记录保留在`client/Library/GameCLI/ChapterOneCloseout/database-completion.stdout.json`及同目录database-progress记录，原任务定义、既有进度记录与历史证据均保留。当前报告SHA为`ed8bb11c0326a860015fe63b6f848888d25a786544b1152421d665161bc83da4`，机器汇总SHA为`7e5dd9b7d95b1ebbab8574e914791de932d57bc7836b39fc7b3ee66f7454f229`。

本次只签收首章本地产品及章界。完整原作服务器、全VFX/shader/整片像素同一性、实体Android和历史49841账号恢复未列为通过。旧格式缺失字段按明确的既有兼容策略导入，不冒称恢复历史服务器时序。MW-026未开发，未提交、推送或发布。
