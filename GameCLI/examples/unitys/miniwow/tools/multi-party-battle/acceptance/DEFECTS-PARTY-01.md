# S5 联合候选01：独立缺陷与工具记录

R，2026-12-04。候选6060文件，SHA `e541a2bf68a7e73e1dada81bf5d76000d025985c7ab292273eabdc572e4603b6`。当前不签收060/063或最终I01；059/062既有独立结果保留。R未修产品。

## D063-UI01（P2，open，I05/U4/U5）

部署页依次切换1920safe/2160/2340/2400full/safe再回1920，四张卡持续上移并被viewport裁切，root中心y1023.75，最上射线InputBlock。独立诊断在回1920后0/.5/2/5秒分别保存几何与图，累计>7.5秒仍如此；实际139点击accepted=false，未绕过射线。不是短暂未settle。

证据：`20261204-160019-party-resize-settle-diagnostic`，`diagnostic-result.json`、`reset1920-after-{0,0.5,2,5}.json/png`、`after-settling-real-pointer.json`和原始CLI。责任063原Fancy/Scroller resize消费者，开发按实际原框架刷新派生布局，保持原滚动位置/绑定身份，不新造列表引擎。新候选复验相同尺寸/安全区序列及真实按钮。

## D-INTEGRATION-02（P1，open，I01/I06/U6）

实际101002首胜后回城、完整重启，HUD真实领取60329，70001+800及83008×3已入账，但触发产品`IndexOutOfRangeException`。`UIHomeOpening.Rewards.cs:79`以`Array.IndexOf(rewardItemIds,reward.Id)`直接索引rewardSprites；堆栈为TaskClaimed→HomeSystem.OnTaskClaimed→PlayTaskRewards→PlayRewardQueue，不是native域消息或观察器错误。

证据：`20261204-162835-party-natural-I01-prefix/console-after-natural-prefix.json`、`console-after-stop.json`、`natural-before60329-claim.json`、`natural-after60329-real-claim.json`及原始CLI。要求补原83008资源/配置/实际奖励映射并核失败/取消/清理；与用户已授权10010的76002/81005原奖励一并窄刷新。禁止吞异常、跳过未知图或换同名对象。

## D060-UI02（P2，open，U1/U2/U3）

原`UIGroupBattleCom.Init`逐attacker创建heroList，`i==0`仅队长标记；`UIGroupBattleHeroInfo`用自己的idx更新自己的HP。当前`BattlePassageView.BindPartyCards:1284/1285`只显示roster[0]姓名/头像，`UpdateRoom:1037`的routeHealth绑定`BattleLaneView.HeroHealth()`即整队currentHP总和/maxHP总和。真实2/1/1图中第三路仅“石盾加伦”+一条，未显示139的HUD身份；139受伤后其伤害进入该带125姓名的血条，会造成生命归属误读。

这与场内独立血条是两个消费者。R已证实125/139各45个正常可见bar采样（active/alpha/inheritedAlpha均正常），其中受伤可见采样30/17；不以HUD缺口否认第二actor存在，也不以独立bar存在豁免HUD原结构。要求按原逐attacker HUD与精确源资源恢复可见成员和个人HP，保留现有独立场内条；不能只改名“队伍”跳过原结构门槛。

证据：`162835-party-natural-I01-prefix/actual-multiple-member-battle.png`、`party-observations.jsonl`、`actual-created-report.json`；原方法hash见B的`health-consumer-study/source-sha256.json`，R已读原消费方法及实际target链。最终复验两名受伤/第一死亡/第二继续、换位与多尺寸。

## 已授权但候选01尚无实现的材料来源子项

76001原身份为铜锭，76002为微光碎片；历史验收脚本/文案中的wood/ore俗称不准确，数字ID/数量/归属核账结果不变。当前商店只售6001/6006/6011（77001/77011/76001），原tbshop也无76002，不可加伪原商品。自然原档无76002，五武器都需5片，故本候选合法装备后缀尚不可达。

用户已通过M授权原10010最小接入：真实铁匠修复Lv1后按明确本地派发时点、现HUD手领76002×10和81005×100，会长经验仅入通用库存、不发明成长。保留60329，原收据防重、不实现委托整章/058。新候选必验未开放/0级/失败不派、真实修复派发/手领、重复/重启、旧已修档补派和章节不伪推进。最终自然I01必须新候选从原自然字节重新连续走，不用旧前缀拼签收。

## 工具与环境记录

- `153814-party-deployment-ui`首次全save==baseline断言失败，独立diff仅125被动探索真实arrival推进。R读实际HomeExploreDispatchRuntime→ExploreDispatchArrived→ArriveDispatch/BeginMapMove及UpdateExplore时钟后，精确允许dispatch自然路线/计时、与消耗相等的event计数/primary能量；其他部署/拥有/钱物/装备/收据/旅程字段仍严格比较。不是删除业务断言。
- `155512-party-deployment-ui`实际139点击被InputBlock拒绝，形成上面的真实resize缺陷。
- `162157-party-natural-I01-prefix`真实招募新增127后，139排序落第二行，root中心在viewport外。工具未先检查accepted便读取null部署；这是工具输入错误。原失败保留，随后用真实Mage筛选让139移至第一行、再次核VM/index/最上射线后才点击。没有业务事件/射线绕过。
- 外部导航observer首次编译缺UnityEngine.AIModule引用，离线补引用后0错误。新自然脚本的Python语法错误在任何Unity操作前被py_compile发现并修复。
- Play切域仅SetResolution这一幂等环境调用允许针对明确canceled的有限重试，业务突变不重试。原生previous-domain消息先完整保存、仅首开前建立基线；不归因产品或观察器。真实60329产品堆栈从未清作环境基线。

以上目录均相对`client/Library/GameCLI/MultiPartyBattle/acceptance/`。每轮finally原档hash恢复、冻结无变化。最终短败局后handoff记录Editor停/Console0/原档`4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`一致；这是当前状态，不擦除先前60329异常。
