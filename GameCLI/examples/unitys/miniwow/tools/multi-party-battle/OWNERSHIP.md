# 文件和运行所有权

S0分工，S1具体接口冻结后补充精确文件。M负责协调，无需逐阶段用户确认。

|范围|唯一实现/集成者|约束|
|---|---|---|
|Recruit、招募展示|A在隔离区实现，M合入|S1冻结后实施059；059/062经R通过后才能实施063|
|阵容草稿、部署UI|A，具体BattleEntry文件S1再分配|不改B的计算/战报/播放文件|
|Blacksmith、属性输出|B在隔离区实现，M合入|装备绝对属性与本地计算规则分开|
|FightReport、战报计算、Runtime、播放|B|沿用现引擎，消费同一多人阵容和属性快照|
|HomeVillageEntity、HeroCollectionEntity、HeroEntity、公共存档/事件/注册|M|A/B只给最小补丁或精确方法提案，不整文件覆盖|
|Excel、导表、公共资源、prefab/meta|M|源表先行，UnityCLI dry-run/正式，禁止手改生成C#/YAML|
|数据库状态、冻结manifest、交付报告|M|独立验收完整通过后才done|
|验收PLAN/原始证据/报告/缺陷|R|不参与实现，不修产品代码；缺陷退M派修|

共享Unity开发权当前M；R实跑前显式移交独占。R期间M不导入、不生成、不Play；A/B继续离线。静态分析器共用构建目录也串行排队。禁止无故关闭/重启Editor。

各角色仅写自己的 `tools/multi-party-battle/a`、`b`、`acceptance` 文档；原始存档、截图和日志保留Library，本次不Git提交/推送/发布。

S3精确文件补充：A写BattleDeploymentEntity、BattleEntryEntity、BattleEntrySystem、UIBattleEntry、VMBattleEntry及新部署页。B写FightReport、FightRuleSnapshot、FightRuntime、BattleLaneView、BattlePassageView、UIFight、VMFight及其表现消费者。ReqFightSwap位于UIFight主文件，A提所需载荷，B单写实现。跨方变更先给M最小hunk，不因都位于BattleEntry/UI而互改。

原生资源补取只在Library隔离恢复目录完成，不触发Unity导入：复用既有recover-assets.py解析、下载和大小/MD5/小端CRC校验，避免同名Mesh/GameObject的JSON覆盖污染canonical导出。真正装配从原Bundle的container/PathID/type读取，M回收Unity租约后才执行正式导入/保存。

S6最终：候选03独立33/33、补充7/7与UI六门槛通过，211611/handoff明确Unity/录制停止并归还M；R-live/R-video/R-static不再有在途操作。M完成数据库四工单done及只读冻结/原档核对，交付后保持Editor停止，不做额外导入、Play或Git提交。
2026-12-04 13:00 S2：R完成062候选01独占，归还Editor停止/Console0/原档hash一致。M接回仅修D062-UI01；063仍不实施。
S3：R候选02签收062并归还Unity（停止/Console0/原档hash一致）；M接回集成，A正式实施063，B060离线已交付。最终冻结前R仅离线准备。

S5：s4-party-candidate-01冻结（6060文件，manifest SHA256 e541a2bf68a7e73e1dada81bf5d76000d025985c7ab292273eabdc572e4603b6）后，M正式将Unity独占移交R。M/A/B暂停Assets/config写入、导入、生成、Play；R独立运行全部剩余必需用例及自然I01。A仅补tools资源映射及机制文档，B仅离线答疑，M仅整理证据/工单review。发现产品缺陷先由R保留现场/恢复原档并显式交回，再由M派修和冻结新候选。
