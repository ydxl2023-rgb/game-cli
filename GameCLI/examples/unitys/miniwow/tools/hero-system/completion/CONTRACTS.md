# 英雄基础契约

实现契约与独立验收结论分别记录。本文描述当前候选；完成状态由独立三签、机制矩阵及[轮次台账](rounds.json)决定。

## 招募

唯一持久所有者为HomeVillageSave.recruit，所有正式操作经HomeVillageEntity的Snapshot→业务校验→Commit。
查询不推进随机流。新手六人实际所有权完成后才开放动态池，原v2待展示结果优先恢复。

- 候选：RecruitCallLevel.Drop投影PoolIDs/Weights→RecruitCallPool.Probability；三名不同英雄。
  NeedActive使用真实所有权。抽取按尚未抽中的候选品质权重；池内已抽英雄本轮不再抽。
- 1/3倍：1/3哨换同一英雄1/3份价值。未拥有时一名英雄加余份TranslateChip，已拥有时全部转片。
  第二、三次分别100钻×倍率×80%，不叠乘折扣。一次成功操作次数加一、经验加倍率，NeedExp逐级结转。
- 刷新：北京时间日界免费次数补至3，付费50钻；1800秒期限、每日自动最多10次，离线只进行一次到期刷新。
  抽后可放弃剩余；未抽不可免费无限换池。未展示已付结果阻止候选覆盖。
- callResults/refreshReceipts保存操作来源、真实费用、候选、randomBefore/After及等级变化；
  已付pending与新英雄获得展示callReceipt同一事务落盘。获得页ACK只清展示项，之后才允许结果ACK；
  两者均不再次发奖。取消/关闭/重启不回滚已付交易。旧v2不补获得队列、不追补招募经验。
- 正式表：RecruitCallLevel/Pool/Quality/Setting；主页面、概率/等级、刷新、结果、获得与动画共用同一投影。

原客户端包含页面、协议消费和动画，服务端候选/结算算法不可取得；本地随机和经济规则按本次用户明确批准，
不标称原服算法。原依据和精确本地差异见[RECRUIT](RECRUIT.md)、[RECRUIT-UI](RECRUIT-UI.md)。

## 经验与成长

HeroEntity.GrantExperience是唯一升级器；键为heroId与调用者稳定sourceId组合，保留实际amount/credited及前后等级。
累计CostValue阈值支持连续升级；按原英雄MaxLevel和当前村庄HeroMaxLevel限级，门槛未达时保留已获经验。
已拥有英雄的实际HP、死亡、钱包、装备、服务deadline不因升级补满或重置；属性投影进入详情、部署、狩猎和新战斗。

真实狩猎在开始时冻结experienceVersion、英雄ID与经验来源值，实际胜利执行事件时将HP、经验、等级和事件收据
在同一村庄事务提交。Monster.Exp>0用原值；当前20种Exp均0，使用HeroExpAddValue1=60是用户批准本地规则。
失败、重放、历史和旧version0在途事件不追补，不添加金币或未知掉落。未来玩法只提供自己的真实稳定来源给同一升级器。

原NeedBuilding保留：60023 Lv1映射村庄等级是本次另行批准差异；不伪造60023建筑，未知条件阻止升级。
满级封顶和显示不依赖注入假经验。原HeroDetail/StarCom无经验条；必要经验显示复用原皮肤，布局是本地差异，
详见[EXPERIENCE](EXPERIENCE.md)及hero-experience-ui-source.json。

## 说明链接

原a/href语言键保留在正式技能说明和控件源文本中，不将Buff_9转换为战斗实例ID。
HeroDescriptionText沿development NoticeText的真实生成字形矩形取点，排除拖动并尊重mask；
按原UISkillDetailCom→UIUtils.OnClickTxtDescLink机制查询HeroDescriptionLink.Href对应Language说明，显示Common气泡。
不以整段中心触发代替词段点击。原嵌套文字颜色保留，刷新/返回/停用清理回调与气泡；获得页复用同一技能说明消费者。

## 所有权、业务资格与资源

三项独立：HeroCollection所有权；BattleDeploymentEntity等检查HP、死亡、远征与服务状态的业务资格；
HeroResources读取正式HeroResource以及同身份FightModel/RecruitHero等资源契约。
取得英雄或碎片不要求模型已铺齐；战斗和世界服务在各自入口检查资源资格，既有已付服务照原deadline完成。
旅店和铁匠铺的新选择名单同样消费WorldReady；保留实际未完成visit、交易待办及已选旧确认，
过滤名单不删除归属、订单或计时。静态Body复用069已存在的本尊原图；8名代表的头像和边框按原HeroHead/quality gear绑定。
同一原生装配作者覆盖英雄页、招募/获得、部署、地图、集结、HUD、结算、状态图标、各房间模型/挂点/粒子/声音、
探索和三服务反馈目录。第5轮冻结前34目录/267项实际保存读回通过，不将此编辑检查当作运行签字。

当前业务资源集合为原七人及145。145通过真实原hero_20045骨骼、正式战斗/技能/世界配置接入；
132/152/153/155/157/158/161仅为隔离播放类型代表，不因此获得业务资格或宣称自然拥有。
没有英雄ID专用运行分支，不借其他模型冒名。自己的模型未装时，招募和获得页使用自己的原立绘。

同类型新增英雄后续只需补源表/资源目录：FightModel/FightModelSkill及对应Play/Projectile、RecruitHero/ExploreDispatchHero、
实际骨骼/材质/粒子/音频及各消费者的序列化目录、原外观映射，最后将经验证的HeroResource资格置真。
候选/获得展示的模型、品质/星阶、技能链均为通用目录消费。未验证资源不能仅置旗标称已就绪。

## 战斗与后续边界

新OrderVersion5在完整回合起点按原基础速度×(10000+当前速度加成)稳定降序；同速沿旧阵营/槽位，
回合中变速下回合生效，额外行动和反击沿既有机制。这是用户批准本地规则，原客户端只消费服务端有序rounds。
数值Version2/3/4身份保留，旧冻结报不重算；source=false的v2播放仍走旧scalar行为。

多动画/cast、Hide、Lightning、声音沿既有actionTime与liveEffects资源所有权接入，原数组、时点和实际selector冻结入新报。
完整“原字段→消费者→已有证据→缺口→代表运行”见[机制类型矩阵](MECHANISM-TYPES.md)。
582技能、729效果、575Buff只证明数据存在；未运行消费者保持未完成。

MW-071只负责其余同类型模型、动画、材质、音效、特效逐项导入绑定和验证。
任何新随机、结算、升级、目标、效果/触发/叠层/驱散/到期、委托、播放或交互代码都仍属于基础机制，
不能通过“资源”或“章节配表”转移。当前未声称57人资源齐全，也未启动MW-071。
