# B 的 S1 最小契约提案（待 M 冻结）

2026-12-04。当前数据库 MW-062/MW-060 均 planned，读取了实时 --get；本批不改变060依赖。

1. M单写 HomeVillageSave：新增每额外英雄金币字典，primary保留既有heroGold；初始金额在真实招募提交时写一次，旧档缺值一次迁移取配置，不可每次Restore重置。给 BlacksmithEntity 候选操作可用的 `ReadHeroGold/SpendHeroGold` 或同等明确入口；HeroCollection只投影提交结果。
2. B在 BlacksmithEntity 增加 selectedHero、SelectHero，旧入口默认primary；真实UI按原 EquipmentDeal 对应英雄打开，不把显示角色当真值。所有权基于 next.heroId及next.recruit.heroes，职业查既有blacksmithHero配置；失败不改候选。UI业务事件仍放主UI源文件。
3. 保留 equipped 的旧武器字典兼容；若M决定本批通用多部位，迁移成按hero/slot映射并保存旧实例，不能两份可写真值。当前可制作仅Weapon；不得自行增加Armor/Ring配方或伪造多部位输入通过。
4. M源表BlacksmithRecipe新增Slot（原Weapon1）与绝对Attack/Health/Armor值（MW-062-MECHANISMS所列）；新增Hero基础属性配置由原tbherolevel中所选英雄lv1/已签收等级读取，配置原单位不丢。B提供 `CaptureAttributes(village,heroId)` 的独立快照：heroId、基础/装备三项、equipmentIds、规则版本；只由村庄权威记录派生，不持久第二份属性。
5. 未签收：装备映射到100HP/20伤害 v2 的换算、护甲减伤、本阶段新技能公式与101002数值。建议保留101001无装备v2行为，101002独立v3且明确本地规则；等待产品决定，无法只凭客户端冒充原作。可先实现原单位属性接口，060结构暂不赋造数值。
6. 多成员数据由M/A/B统一冻结：FightLane.members有序列表，FightParticipant新增ownedHeroId和slot，instanceId仍是本场动作身份，modelId仍查模型；旧hero显式迁移单成员。B单写FightReport/FightResolver/FightRuleSnapshot/FightRuntime/BattleLaneView，A只消费，不并发改。BattleEntryEntity/Gather及Deployment/UI文件M另分配。
7. 结算沿用HomeVillage.SetttleFight单候选、attempt收据，M将集合校验从lane.hero迁至members；新奖励需多项首通列表兼容旧单项reward，不重算历史奖励。播放与最后一路结束仍由Runtime发最终事件。原作退出重开继续沿用已签收放弃未提交策略，不实现无依据续播。

## 两组代表输入与自检计划

- 125/Tank持有113金币，材料12木/5矿/67玩家金币→制作110001→交易，英雄金币0、收入113、唯一武器实例归125；再次确认拒绝，重新选择新实例才可新交易。装备属性Armor60/HP724，其他英雄无增益。
- 129/Captain持有226金币，同材料足够两件110002→先交易/更换，旧实例返仓，Sold累计2、收入226、129余额0；125不得装备110002。112金币、缺一材料、未拥有英雄、取消与关页均不部分提交。重启保持余额、实例及计数。
- 最终用两名真实合法英雄有/无装备的输入对比战报快照，避免把纯属性测试冒称U3/I01。多部位用例是否允许N/A必须由原表范围和R判定，B不自行签收。

## 文件所有权请求

B实现Blacksmith下手写源码与经冻结的BattleEntry计算/播放源码；M唯一写HomeVillageEntity/HeroCollectionEntity/共享事件注册/Excel及生成代码/Unity资产；A阵容UI/Deployment独占。B提交最小差异补丁，不整文件覆盖，不操作共享Unity，不Git提交。共享属性/余额接口提案经M批准后才动代码。
