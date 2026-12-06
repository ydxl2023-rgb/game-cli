# B 最终交付索引

2026-12-06。B 负责英雄激活、获得展示、真实人数观察及138源配置/资源准备；正式合入、Excel导表、资源制作、Unity编译/实跑由 M/R 操作。本文列开发交付，不自行宣布 R 独立验收或自然章节通过，不更新工单 done。当前索引与证据 SHA256、原图来源/派生图/正式目标映射集中在同目录 `final-evidence-manifest.json`。

## 能力、事务和恢复

|交付|机制与边界|代码与证据入口|
|---|---|---|
|配置化 AutoUse 激活|原奖励物30127→127、30138→138，沿 RecruitResult.AutoUseItemID；原普通物品正常入账，AutoUse 不残留库存。新归属与重复转片均走 HeroCollection，不增加普通招募次数、不消费招募随机流、不自动部署|HeroCollectionEntity.patch、source-table-request-b.json；source-evidence.json 原 tbitem/HeroActiveEffect、tbhero TranslateChip|
|任务奖励原子提交|HomeVillage 原 Snapshot→Commit 同次提交普通奖励、激活/转片、待展示队列及任务收据；保存成功后才发布 VillageChanged。溢出或配置错误不提交局部候选|HomeVillageEntity.patch、HomeSystem.patch、RecruitEntity.patch|
|幂等和确认|已有 task receipt 的领奖重试不再激活/转片/排队；确认只删除当前队首且 taskId/itemId 都相同的已提交结果，不再发奖。1397 原任务数组未发现同任务重复奖励item行，60753原奖励70001×10及30138×1，因此沿已有任务收据使用 taskId+itemId，无新UUID|receipt-identity-proof.json；RecruitSystem.patch；UIHeroReward.cs|
|恢复与资源清理|RecruitSave.pendingRewards 持久记录已提交未确认展示；旧档缺字段用初值，不扫描旧库存假造归属。paid pendingHorn/pendingCall、openingStep 和已存在 Recruit/Call/Whistle 优先，结束后恢复奖励；卸载通过现 UISystem 关闭及框架加载所有权清理，队列仍保留。没有新增业务 loading/requested/generation/timeout|RecruitEntity.patch、RecruitSystem.patch；MECHANISMS.md 的目标重载/清理阅读记录|
|独立获得页|从原 NewHero 子树复用原模型、字体、材质、品质牌、职业及三技能；新英雄展示初星解锁，重复只显示真实碎片，不播新获得模型/星/特效。UIHomeOpening 普通奖励投影过滤AutoUse，避免 sprite[-1]|UIHeroReward.cs、VMHeroReward.cs、UIHomeOpening.Rewards.patch；MiniwowHeroRewardSetup.cs及后续局部工具修正|

代表参数与不足/重复/取消/失败/重启/旧档/清理判据见 `MECHANISMS.md` 的 R 矩阵；以上提交机制不代表这些动态项目均已通过。独立验收结果只引用 R 冻结候选及原始证据，不能拿 B 离线结果替代。

## 138 原参数、技能与资源

- 英雄138原名奥术科恩，Mage(3)、Epic(2)、Column2、初星1，原模型 hero_20038。原等级138001提供攻击100/生命600/护甲50；现 BlacksmithHero138已有此属性，未重造第二套属性真值。对应碎片31138，原 TranslateChip=10。
- 推荐列表1380101/1380102/1380103不是初星全部可用。原 star map 星1仅1380101，2/3星分别解锁1380102/03；初星主动技随机敌方3目标，6500万分比，一次伤害。随机目标通用增量由 A 提供并入 FightRuleSnapshot/Resolver，不写138专用判定。B表请求不覆盖A的 SkillRandomTargets 列。
- 原播放30014的 duration .267、hit .433、AdditionalTime .3；2003801的 duration .567、hit .533、AdditionalTime .3。原 SourceCastDelay .1/.2及MoveTime .333沿源表，不能因 hit 晚于动作duration就改原配置。按现 Duration+AdditionalTime 和实际HitTimes机制派伤害。
- Spine源4.2.43、SkeletonData scale .01；离线setup高度1.146225。原mesh位置(0,-.045,0)、Text(0,1.4,0)、hit_1(0,0,0)、hit_2(0,.5,0)，不凭图片猜挂点。binary SHA256 `983df530486b103f75e046e3301ab734670fbdd4a8f5a3833f6a69ee4587b2ee`；源PNG SHA256 `e9de80c1bf26f1bf6966d044b80f54822eaf4aad9e7ab6806b33b35c706c281f`。完整三Spine源及目标见 hero138-resource-request.json，原骨骼测量见 hero138-bounds.json。
- UI用16张原图派生，来源package/item/asset ID、源SHA、offset/size、派生SHA和正式目标见 `reward-asset-imports.quality-corrected.json`，这是有效索引。索引核对时 reward-asset-imports.json 也已是相同结构的正确16图映射，但其字节SHA已不同于原冻结记录；原冻结清单不刷新，final-evidence-manifest.json保留两者SHA和差异。旧品质图选择已被纠正，不能拿旧冻结SHA称当前索引未变。
- 品质牌实际为Hero包 NewHeroPage quality controller Epic页2的 GearIcon.default，`ui://e31fc1kbd23kbk34da`→Hero/Imgs/card_3_0，236×112；不是Common/HeroCard同名96×96方框。Hero包SHA `59b8019f98083562b67d299f2fbca6a8e47a0d27351223631031cf4eb456b182`；品质原图SHA `1a6d9ae5864a46993492bbeb35d5f398a305ad08f1e08c95a100f9bd208c9459`；派生图SHA `edc00e7e00d6688403d17f19eaf97976b0960eff66f68f8dbea24595eb3519d5`。查证链见 quality-source-correction.json，修正请求 quality-correction-request.json。
- 4个同版effect bundle按DefaultPackage_106.202611191278.bytes原MD5/CRC/size获取，16个材质节点关键字均命中已有SourceBattleParticle程序，9纹理保留原采样设置；没有新增Shader。见 hero138-effects-source.json、hero138-effect-proof.json、hero138-effects-imports.json。源码关键字与制作成功不能替代R动态粒子/材质/清理结果。
- 制作工具追加修正：assets-dry-run/install校28输入及冲突；模型直接读正式 RecruitHeroConfig.Model/SkeletonPath（127/139/143在Town，138在FirstBattle）；M修复全树ToDictionary遇重名pivots，保留Transform数组并分别Single唯一结果节点。沿 AssetDatabase 保GUID，不手写YAML。工具旧整文件候选不得覆盖M后续修正。

## 人数口径与自然来源

|输入|真实观察与任务|不能混用|
|---|---|---|
|拥有|HeroCollection真实归属；第三章自然档125/129/133/139/143共5人|不是已拥有6人；专项6/7夹具不是自然取得证据|
|装备6/7|60540/60755原 HeroEquipmentLevel(1,0,1)，当前已支持普通初级武器tuple；从Blacksmith唯一装备实例归属统计实际不同英雄人数，目标6/7|不是总物品件数、拥有数、部署数或重复装备累计；不声称高等级/品质/全装备部位已支持|
|部署6/7|60754目标7沿当前真实合法slots.Count，村庄2/3级容量分别6/7；反复卸下/上阵不累加|不把“新上阵1名”文案解释成目标1，也不把归属/装备数量替代部署。原服务器任务算法未恢复，当前真实入驻口径及后续60975目标8交叉依据见MECHANISMS|

自然第6名127仅可沿已支持普通随机招募实际取得；自然档有限5哨不保证抽到，B未改seed、扩池、加保底或赠资源。原405是Material/集市Feature1013，500钻购5哨、日限30；当前拍卖行60019不是该商城，未把405塞入拍卖行。12004是TimeLimitShop、411需村庄5级，均不冒充当前可达常驻补给。自然抽不到127就保留阻塞；专项30127/30138及6/7拥有/装备/部署输入只证明参数能力。

60753的30138是AutoUse HeroActiveEffect：必须由实际任务领奖事务产生英雄138及收据，不能仅库存+1便声称自然第7名。60543只证明集结；村庄升3仍需A的真实101003通关。B不代签固定关卡/自然章节。

138 InitialGold=0：原服初始个人资金缺证，旧本地规范50万样例只覆盖当时免费英雄，未找到扩展到奖励激活英雄的明确授权，因此未给138赠款。该值是缺证时不擅增经济的交付边界，不是原服资金事实，也不证明自然七人装备资金链已打通。装备材料仅认原任务奖、已批准10010、真实铜锭商品和实际余额；玩家金币/英雄钱包/铁匠待收/税/事件奖励分账。C尚未批准的收益分账、税率、副本发现、号角退还、随机波次与未知掉落方案均未由B实施，不为收口补钱/删判据/虚标done。

## 补丁状态和证据限制

初始8个最小patch、UI/VM、表/资源请求见 `candidate-b-frozen.json` 和 `patch-manifest.json`，已交M集成；冻结记录不刷新。后续有效补充为 authoring-assets.patch、authoring-configured-skeleton.patch、quality-preparation-correction.patch及正确16图索引。M实际制作与其局部pivots修复记录在 MECHANISMS.md；不重发旧Setup整文件。

**待M集中合入：`ui-request-location.patch`。** 仅将 ReqHeroRewardClose 完整声明由侧页 UIHeroReward.cs 移到主UIRecruit.cs的ReqRecruitMovieFinished后；全局命名空间、注释、类型/属性/签名、Send、Subscribe、确认行为均不变。补丁SHA256 `4da867a7521f03d67fff7544a194588b6504670e5bea17f8350bee59ff8aba8e`；当时git apply --check通过，正式基线/隔离候选SHA在ui-request-location/manifest.json。合入须复核最新基线、仅应用hunk并保正式换行，不能整文件覆盖M改动。

初始12文件当前Roslyn及局部架构0issue、308源离线编译0error；声明修正两文件Roslyn/局部架构0issue、当时最新311源离线编译0error，2个既有/引用warning。原始检查输入/输出及日志随本目录保留；局部静态覆盖与离线Unity引用不能代替M正式检查、Unity编译/Console、R动态验收或用户档恢复证明。development源码漂移两次均stale/559，原始输出保留，未仅刷新基线掩盖过期结论；规范与当前框架重载、原方法调用/清理核查及必要差异见MECHANISMS.md。

B未操作用户档，最新捕获、typed/native完整namespace双备份、自然连续候选、账本与结束恢复均须引用M/R原始证据。本索引不把这些未由B执行的工作写成已通过，不把能力通过等同MW-028/029/031自然通过。B未执行Git提交、推送或发布。

工具依赖辅助独立列在 COMPUTER-USE-RUNTIME.md：正确依赖和文件名别名已准备，但R标准import最终被node_repl的trusted RPC目录检查拒绝。未改信任或绕过，Inspector目视仍incomplete，不影响其余合法能力Play继续。
