# 新手六人招募修复独立验收计划

2026-12-07，R独立验收准备。**尚无候选/Unity租约，尚未实跑，overallAccepted=false。** 本目录只准备外部工具和报告，不改产品实现、任务数据库或用户档。M当前持有Unity独占；冻结manifest、静态/编译原输出和显式交接后才执行。不得重跑六章或照搬旧33项。

## 实际依据与批准语义

原配置`tbglobal.HeroCallFirst`为Pool[143,127,139]、DrawHero139。HeroProxy.UpdateCallPool把服务器ack.callPool权重按sum归一、Math.Round×10000；RequestCallHero的抽中结果、newPool与下一池同样来自ack，客户端没有后两名固定顺序算法。UIHeroCallMainView.Refresh给三个UICallHeroSpine传对应概率；UICallHeroSpine.probability>0显示basis points/100的F2%，零值切已抽/不可抽控制器。不能把原客户端接口称为取得原服务端无放回算法。

本次最新用户授权的本地修正：初始125/129/133，普通首139，三名新手池139/143/127齐备前仅抽未拥有者；剩余候选沿原RepeatWeight20/20/20选择，不编造后两名精确服务器先后；齐后三名池恢复原重复+10片。实际拥有情况决定是否齐备，不能只用regularCount>=3切全池。不是静默赠127、不倒扣旧哨子/碎片、不清零累计、不重抽已提交pending结果。138不入普通新手池。

目标已有RecruitEntity.Call使用唯一HomeVillage detached Snapshot/Commit，成本、ownership、regularCount、randomState、pending结果、callReceipts同次提交；已有ReqRecruitCall稳定transactionId及精确ack保留。只首普通抽的13行自动部署沿用；补齐127或143不能扩大为所有新英雄自动上阵。UIRecruitCall的三probTxt当前为空，须由同一实际有效池动态投影，不能UI一套算法/成交另一套。页面全池33.33%合计99.99%是原basis points舍入，不伪装修正抽样权重。

development漂移检查本次stale：559文件/196变化，原输出development-drift.json，未刷新。已读适用AGENTS、miniwow-project、共享development-rules/AUTHOR-STYLE、development README/SYSTEMS/FRAMEWORK/CONFIGURATION、Oathx index、Home development/独立acceptance及Entity/Widget；Home运营大厅模板无关项不适用。实际方法、目标框架重载和清理路径逐项记录在SOURCE-REVIEW.json；这不是全源码逐行审阅。

## 最小有意义事务矩阵

| 用例 | 输入/动作 | 独立判定 |
| --- | --- | --- |
| T1 首抽与补齐 | detached合法前置任务、125/129/133、count0、三次原Call；至少两组不同randomState | 首139且100%，后两次集合恰为127/143、无已有者/无碎片；每次哨子−1/count+1/receipt1；三次得到六人；随机状态和cost只随成功提交；仅首抽自动部署的产品路径单独核对 |
| T2 当前旧档兼容 | 明示detached count3和更大count，125+129/133/139/143、缺127 | 下一次只能127/100%，newHero=true/fragment0；已有139碎片10及所有旧receipt保留，count递增不迁移归零；确认后全池33.33各 |
| T3 齐后原重复规则 | 六人齐备，至少两组实际随机输入 | 仍只在127/139/143中抽；本人新英雄数不变，实际抽中ChipID+10、cost−1/count+1；138不入池；不扩池/改原20权重 |
| T4 新旧pending/幂等 | 已提交旧pending rule1或空legacy receipt、已读ack原接口；重放同transaction、新transaction while pending、旧ack→新pending | 不重抽、不重复扣费/加人/碎片/计数；旧pending按原值展示和确认；确认后才使用当前缺失池。调用前后完整detached JSON相等或精确允许差异 |
| T5 失败边界 | 哨子不足、未开放前置；成本/累计边界沿现有规则 | 无结果/收据/随机流推进，无局部扣钱；不重新执行已精确通过且代码无变的旧事务全量 |
| U1 实际概率 | 首139100%；剩127/143各50%；仅缺127100%；齐后三33.33 | First/Second/ThirdProbability按原ID顺序对应。fraction=0时文字为空且原common_bg_4/common_icon_4_0勾角标active，沿UICallHeroSpine.call控制器零状态；正数F2%。不留未经批准的0.00%表现差异，不新增一套抽样或概率硬编码 |

detached可设置多组状态/任务，只签边界，不签自然来源。新建TaskCollectionEntity只通过Dispatch和TaskEntity.Restore准备**分离任务fixture**，不调用Save、不注册第二业务实例、不触碰live tasks；结束Destroy清理。原TaskCollectionEntity.GetTask/IsClaimed、TaskEntity.Restore确实有上述重载。新规则最终API冻结后再编写/编译外部观察器，不猜新方法签名。

## 一条生产UI实跑

优先用本轮最新受保护5-2用户档**副本**，原有哨子5足够。实际原Horn入口→UIRecruitCall：先截图/射线/有效池，只缺127应100%；一次真实DrawClick→原候选灯光/结果→实际确认，完整成本/收据/新增127/原碎片不变，英雄集合达六人。真实页面三概率切全池后再一次正常抽取，验证齐后重复+10片及成本；保留真实随机结果，不选seed、不reset挑结果。若出现原输入不足则保留并说明，不补资源。

在第一次结果未确认处完整Stop/Play一次，原pending精确恢复无额外扣费/抽签，当前显示及确认不产生第二交易；其他取消/skip/自然清理尽量与这条链复用。显示沿现有RecruitCallingView和UISystem生命周期，不造loader/取消代次。录制分段同步，按analyze-video先scan/读全atlas和索引、必要才inspect；新增文本至少原1080×1920，2400/安全边距快速真实点击及2160/2340几何按最终改动影响收缩，不机械重复无关页面矩阵。当前新VM若重新绑定必须正式生成并保留绑定/编译输出；API不能冒称Inspector逐项目视。

此链只是当前旧档升级兼容，不称真新档六章。首三次的性质由detached边界与既有首抽合法来源/自动部署精确复用说明，不拼接为自然前六章。若另取历史真实60219未付费档，只能明示来源用于首UI投影，不作为本次用户恢复源。

## 最新用户保护及串行纪律

当前M刚捕获`client/Library/GameCLI/RecruitStarterFix/20261207-135844-recruit-current-user-protected`，原本已Stopped，initiallyPlaying=false。没有为了采typed而额外启动Play。完整native七项及双备份SHA `3c8c594383dae0e35b1df107cb6efc9c5427cb32ad9dc66060c94c4536578169`；namespace文件SHA `65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1`。本次从生产native字符串只读解码已证count3、heroes[129,133,139,143]、hero125、whistles5。

`MaterialShortage/recruit-latest-readonly-observe.json`只是此前Play观察来源，不是此刻恢复源；上轮EquipmentPurchase保护源、1321/0857/184623全部不使用。执行前再次读实际Play、当前完整namespace并比对；若用户又开始玩或有新值，M重新捕获最新live/typed/native、双备份/哈希后才能安装测试输入。未收到租约不调用UnityCLI、注册表读写、运行态反射、导入/导表/制作/编译或Play。

结束沿正常Return→Runtime0/Login→安全停用→typed/cache/native精确恢复→Stop→完整七项逐值相等、生产JSON原字符串、双hash、无活动backup。测试续档永不覆盖用户新进度。CLI域后读取最新endpoint，只重试只读桥，不重试业务意图；尺寸正确不重复AddCustomSize。缺陷先交M，R不修产品；合入并冻结后按影响复验。最终REPORT/RUN-INDEX分别列静态、编译、方法review、真UI、事务、媒体与恢复覆盖。
