# MW-066 区域探索系统最终交付

MW-066 与 MW-041 已完成并记为 **done**。最终候选为 **candidate18**：独立验收61/61项、127/127原始子句、MW-041原五条全部通过，功能、原过程/UI动态、规范三签齐全；灵魂圣所作为显式子交付单独签收。

- Unity工程：`D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client`。
- 工程ID：`p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`；Unity ID：`83c29c9f-21c1-4597-9691-6707ca146fa7`。
- [最终候选清单](../../client/Library/GameCLI/ExploreSystem/candidate18/manifest.json)：8101项，SHA256 `b1cbb8236398c56fdabf604607790a4a9cf63dd114bedf70e8b0ef4335535e4d`。
- [独立最终机器签章](acceptance/FINAL-ACCEPTANCE-CANDIDATE18-R.json)：SHA256 `7c5b2bf8c8b0826fa7e45ea8508ca4d78c5e4811168e8e52c373811f902c9e57`。

## 已交付行为

|范围|最终行为|
|---|---|
|地区|原4个大陆、20地区；通关与北京日界双门槛；可见、锁定、解锁、当前、已查看分开；大小地图、云转场、拖动、焦点与资源就绪ACK。建筑MapId读取唯一解锁集合。|
|独立等级|原193行手动升级，扣当前行成本、发下一行奖励，品质权重按原表。各地区独立保存，满级、不足、重复、陈旧输入均复核；没有新增探索经验。|
|持续探索|七位现有英雄、最多六条在途旅程；真实世界出口、地图路径、四类原事件及80条配置、单次结果/行动力/材料/收据提交、地图离开与真实返城、本人恢复后再次派遣。|
|狩猎与HP|原20怪物，既有v3冻结英雄、装备、怪物、模型、单位及有序结果；实际整数HP为唯一真值。0保持死亡；药效/旧百分比迁移向上取整并封顶，装备上限变化不补血。|
|医院/旅店|复用已交付系统的本人付款、真实制药制食、冻结效果、原截止和收据；主非主真实治疗/用餐、已付重挂、互斥与部署资格通过。旧百分比反馈与新实际HP反馈分开。|
|灵魂圣所|60005实际建造，原世界点/队列/1～10级容量10～19；普通免费10秒恢复满实际HP，81玩家金币加速同事务；等待、重启、重复/竞态、灰度身体、进度泡与恢复后行动通过。|
|发现与消费者|223原定义、原五品质权重、独立实例身份和地区/等级关联；复用普通/绿色既有消费者、真实集结/战斗/领奖及税金。预览与号角沿原接口。|
|生命周期|真实召回、切区、集结/购装仲裁、完整Stop/Play、加载中取消、旧VM解绑、关页/重开及私有相机/RT释放通过。旧路线对象不能推进新路线。|

四类事件执行时间保留：狩猎3.000秒、采矿2.499秒、钓鱼7.267秒、采药1.599秒。三采集各产本区对应材料1份，地区6～20按原表复用第6档材料；不增加原表未消费的经验、金币或稀材奖励。

## 源码、正式配置和契约

运行源码在[Explore](../../client/Assets/Scripts/Systems/Explore)、[Hero](../../client/Assets/Scripts/Systems/Hero)、[Home](../../client/Assets/Scripts/Systems/Home)和[Graveyard](../../client/Assets/Scripts/Systems/Graveyard)。页面/原模型/地图资源保留正式GUID和Metadata，资源及消费依赖逐项列于候选清单与独立配置审查。

- 正式源Excel：[propExplore.xlsx](../../config/propExplore.xlsx)、[propExploreDispatch.xlsx](../../config/propExploreDispatch.xlsx)，以及[建筑/物品配置](../../config/propHomeBuilding.xlsx)、[村庄服务配置](../../config/propVillage.xlsx)、[战斗配置](../../config/propFight.xlsx)、[公共文案](../../config/propCommonText.xlsx)。导出沿现有e2cs/Config.Excel，不手改生成物。
- [原方法与批准差异](MECHANISMS.md)、[地区/等级/发现机制](REGIONS-MECHANISMS.md)、[地图与事件UI来源](world-ui/MECHANISMS.md)。
- [持久接口与提交边界](CONTRACTS.md)、[实际HP/迁移/旧反馈单位合同](HEALTH-CONTRACT.md)。
- [圣所开发来源](graveyard/DELIVERY.md)与[圣所原机制](graveyard/MECHANISMS.md)保持冻结原文；最终状态由下列圣所独立签收覆盖。

## 独立签收与复现证据

|类别|最终独立原件|
|---|---|
|61项/127子句|[最终逐条裁决](acceptance/FINAL-CRITERIA-CANDIDATE18-R.json)、[最终矩阵](acceptance/MATRIX-R.md)|
|功能|[功能签收](acceptance/FUNCTIONAL-SIGNOFF-CANDIDATE18-R.md)|
|原过程/UI动态|[UI签收与精确复用范围](acceptance/UI-SIGNOFF-CANDIDATE18-R.md)|
|规范/职责/配置|[代码审查](acceptance/CODE-REVIEW-CANDIDATE18.md)、[配置与资源审查](acceptance/CONFIG-REVIEW-CANDIDATE18.md)|
|圣所显式子交付|[R01～R08独立签收](acceptance/GRAVEYARD-CANDIDATE18-SIGNOFF-R.md)|
|MW-041原五条|[独立区域增量签收](acceptance/MW041-CANDIDATE18-SIGNOFF-R.md)|

当前18合法核心从真实8027续档开始，无声明补值、零制作；主125与非主143分别完成五事件、真实返回、本人17金币/食品1/原4秒恢复和新派遣。[独立新账本](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/core-ledger18-independent-r01/REPORT.md)逐笔复算30新事件、6付款/6唯一恢复、16战报/19伤害目标；最终食品11、鱼36、铜矿107、药材159，实际HP净不变，不伪称本轮新增细伤或死亡。

[当前18原像素核心媒体](../../client/Library/GameCLI/ExploreSystem/acceptance/visual-core18-r01/REPORT.md)为真实地图采样，未将被地图遮住的Home恢复过程说成同片可见。医院/旅店完整世界过程、旧反馈、旧战报等按最终UI签收中的原件及精确差分组合；各媒体的角色、输入、单位、时间和有限范围均保留。

原始CLI、原生帧/四列时钟、失败轮、声明输入及来源索引见[最终证据封签](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-candidate18-r01/FINAL-SEAL-CANDIDATE18-R.json)。旧window冻结海报没有改判通过；后继原像素采集均事前声明并保留原数据，离线导览不替代原TSV时钟。

## 原档、编译与数据库收口

- 唯一用户原档仍为[072733保护](../../client/Library/GameCLI/HospitalSystem/20261210-072733Z-current-user-protected/protection.json)，native7/typed3/双镜像逐值精确，canonical SHA256 `f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928`。没有用旧保护或测试档覆盖它。
- 全项目代码/架构检查与真实Unity编译通过；实际CLR DLL SHA256 `97906098936cd72c7a0f60b45128a4a232c3242e7ba19f0c37b2c6b2830e7ca5`。最终Editor Stopped、未暂停、无转换，Console0。
- Root在R总签后再次[重算8101项、14个封签文件及213来源](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-root-close18-r01/verification-before-database.json)，零漂移；[最终原档再核](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-root-close18-r01/original-final.json)。
- [受保护数据库事务](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-root-close18-r01/database-closure.json)只更新066/041为done、追加旧说明与证据。032/033/064/065完整记录精确不变，任务定义未改。[更新后只读核对](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-task-database18-root-post-r01/capture.json)66项missing/changed/dangling均空。
- Git提交按后续用户明确授权执行；未推送、发布或启动后继系统开发。

## 明确的后继内容边界

1. 正式固定战斗目前为101001～101004；自然二区仍需原101012及日期前置。本次声明前置证明机制，不伪称自然打通14章，也不伪称已发放/领取61428。
2. 其他品质完整搜索/战斗/掉落/税金和后继章节内容另行交付；已有定义保持原权重，缺消费者明确Unsupported，不假装可打或已领奖。
3. 区域2的83004×1只用于用户明确允许的隔离声明夹具；没有新增材料来源，合法核心和原档均不使用这项补值。高区死亡/显示输入也明确标声明。
4. 当前七位拥有英雄少于圣所最低容量10；不制造额外英雄伪称自然满队。原10级容量参数及脱离队列边界与实际访客/世界过程分开签收。
5. 未新增独立离线收益、探索经验或未消费的ExploreProgress领奖流程；普通固定/副本战斗不因本轮顺带持久扣HP。

本轮历史开发说明已[逐字归档](../../client/Library/GameCLI/ExploreSystem/acceptance/preparation/final-root-close18-r01/DELIVERY-before-final.md)。旧候选、D01～D18失败与工具无效轮、032842启动器未执行分支的限定说明均保留；不回写原始失败或把历史pending文字当作最终裁决。当前权威结论是本页所引R最终机器签章及其三签、逐条证据。
