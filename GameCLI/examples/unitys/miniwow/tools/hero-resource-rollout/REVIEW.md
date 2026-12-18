# MW-071 独立整体验收

审查人 /root/review，未参与制作或修改候选。唯一操作者采集 Unity 与 CLI，我独立回读原件、代码、正式配置、资产、事务快照和 MP4。下文 R 指 client/Library/GameCLI/HeroRollout，C 指同级 Continuous。录像时间均为 clip 内本地秒数，采用 analyze-video 的 ui-motion 时间轴和关键区间采样。聚合图及复核脚本留在 R/Independent。未操作 Unity、写入存档或更改工单。

## 首轮 · incomplete

冻结清单 R/freeze.json 的 SHA256 为 2a90e1690830f764dfa113c653ba3b4bacdd43f6722c2b19f4420f841a987328，独立逐文件比对 1697 项无差异。工作区 HEAD 73f77ff1。读取 MW-071 实时范围，以 MW-070 现有能力为边界。

### 原始与正式数据

- 按 tbhero 原序对 57 行的 ID、名称、Model 和 FightModel，逐项比 propHero.xlsx 的 HeroResource、导出两种 Ready 及 HeroGrowth、RecruitHero、FightModel、FightModelSkill、BlacksmithHero 键。两种 Ready 均为 57。HeroResources.BattleReady 另查战斗和铁匠配置，WorldReady 对初始英雄走村庄入口，其他英雄要求 ActorID、Model 和 SkeletonPath。两者均未动态核每个片段、声音或所有权。
- 独立读取 tbherostarmaptoskilllist、tbheroskill 的 Target.Type 20 和 Effects，复算 1368 星级行、582 个技能和 729 个效果，按英雄比技能集。技能矩阵内 575 个不同 Buff。按台账逐文件复算模型组 58 包与 391 资产、技能组 146 包与 292 资产的 SHA256 以及正式 meta GUID，差异为零。未独立重建每个粒子系统的内部材质和像素，也未逐 Buff 实战。
- 回读 Editor 的 apply.json，57 个已安装战斗骨架逐个执行动画并清轨，动作名对表，事件为空。InspectActor 核材质、纹理与 Shader 支持，调用 AnimationState.Apply 后 ClearTracks。此检查只覆盖 CPU 和资源引用。未证明每个 GPU 画面或技能命中。BindArena 由 UIFight 的英雄身份、Tower 房间的播放键经 SerializedObject 和 PrefabUtility 装配，finally 释放预制内容。UIArena 与回放各补齐 28 人，补 157 的三个播放键。首轮未实点竞技场。
- 原 HotUpdate/Zombie/UIHeroDetailView.Refresh、UIUtils.ShowHeroSpine 取 FightModel[0] 循环 idle，隐藏时 DestroySpine。UINewHeroView 用同一展示方法。UIHeroCallingView 另用 BodyIcon、品质和背光。FGUI 原组件解码 HeroSystem/hero-components.json 的 HeroDetailPage 有 bg、spineGraph(335,764)、qualityIcon、skillList(83,804) 和左右翻页。正式 UIHero.ShowModel 重用 SkeletonGraphic，切换时 Initialize(true)，按可用高度限制比例。128 有原生引用，旧 BodyIcon 记录不豁免其他详情。品质 3 背景保留已批差异。
- 原 BattleCharacterEntity 按声音表和 BulletParam.FireTime 调度，BattleHeroEntity.Die/Flee 以及 BuildingHero 点击另有派发。正式 BattleLaneEffects.PlaySound 与 PlayReaction 梳理出格挡优先、闪避或未命中其次、再暴击。时间轴与共用声音可见绑定，未实听逐键验证。20 个点击键及死亡、逃跑两个键缺对应消费，反馈主城与战斗基础能力。未见八个 AttackSound 独立触发依据。158 正式读取片段中无 mining，ExploreEventDetailView.SetHeroMotion 对 Mining 直接 SetAnimation。缺动作路径交探索及资源来源处理，未实际触发异常。均不以 Ready 掩盖。

### 可复核的实际范围

1. C/HeroBatch1 末级 043231-ef4ba57a，clip 2 从 3.700 列表至 5.000 详情，11.882 到 145。details.jsonl 共 13 个 ID，同一实例，visible=1，均为 idle。10.363、10.404、10.445 三个样点显示由 169 到 132 时中间一帧背景、品质牌和前两个技能图标消失。原组件把这些图层独立呈现，未见允许该缺图帧的差异。反馈详情资源加载。
2. 第 13 人 145 的 UIHero GUID 为 ba9b264c7a376114996e0f632a3d53db，战斗为 0d6c835492b22ec4b8dd692000b15cf4。两份骨架内容及图集和像素摘要相同。测试按战斗路径断言误拦，余 44 人、其他高度、安全区和竞技场未验，需按页面实际 GUID 复核。
3. C/HeroBatch1Draw 043310-ea708049，clip 1 在 7.1 主城、19.1 开门、20.3 三选、23.0 遮罩轮转、31.2 中位亮起、34.7 转片、37.0 返回招募、40.5 回城、46.1 起重启、61.2 再回城。独立比 checkpoints/00002、00003、00005。候选 138/129/125，收据 129、newHero=false，81001 从 99 到 98，31129 从 0 到 10，重启保留。隔离档合法重复获得成立，新英雄首次获得及自然经济未由此证明。
4. 仅复用预检 C/HeroCheckA 042736-1eaba118 clip 3，3.300 列表、4.800 至 6.983 部署、15.8 集结、22.5 遮罩、25.688 三路战、30.343 至 39.654 可见护盾、挥砍和远程效果，44.6 起首领，78.1 结算、81.1 回城、95.9 重启后回城。00005 的部署为 149/153/147/170/171/160/166/165/154/158/146/152/159/163/169，106016 获胜。未据缩略图认定各技能 ID、弹道节点、逐击时序或全员释放。
5. 三组原始 transactions.jsonl 的 checkpoint 哈希逐项复核。restoration.json 均 exactTyped、exactNamespace 为真，无活动备份、录制 PID 或恢复错误，编辑器停止且未暂停。异常中断场景同样恢复。依据为操作者的原始保护及恢复输出，未直接读取实时注册表。
6. R/code-final 通过，architecture-final 为 incomplete，9 个 OXA_CONDITIONAL 涉及 FirstRecharge、Home 与 Recruit，静态分析默认条件分支未覆盖其他符号、反射及动态分派。compile2 完成，console2 错误为零。源码漂移检查 stale，未刷新共享基线。未重跑未变的旅店、医院、墓地、探索派遣、铁匠、随机副本、塔或领地历史业务。缺少本候选的逐项运行对照，不作整体验收通过结论。

## 第二轮 · incomplete

R/freeze2.json 的 SHA256 为 1fb0a55216a472a7cebeee7384219bf12cbc127cf9a742be435f46bfb673dacd，独立复算 1702 项均一致。产品代码差异为 UIHero.Bind 的 Sprite 预取。未改动的单抽、原始模型和正式战斗配置沿用首轮核查。

- **详情切换通过。** C/HeroBatch2/20261218-043719-8e7e1149 的 details.jsonl 逐行比实际 Skeleton.asset.meta 和对应页面 GUID。1920 的 57 个 ID 无重复，均 active、visible=1、idle 且轨道时间已推进，同一展示实例。其余三次重开各换实例、每次两个人，共 63 条。clip 2 在 5.500 进入详情、11.205 至 11.244 从 169 切 132，背景、品质、三技能图标同时切换，原缺图未复现。12.800 见 145，19.500 起见未拥有英雄的合成入口，35.238 回已拥有，37.800 回列表、38.200 回城。没有把未拥有状态中的预览计为授予或招募。
- **四高度代表操作通过，首开存在短暂缺图。** clip 3 在 3.900、5.300、6.400 对应 2160 的列表、详情、返回，2340 在 11.743、12.622、13.110、13.597 可见列表、158、146、返回。2400 在 16.100、17.400、18.400 为列表、详情、返回，模拟安全区上下内缩约 96、64 逻辑像素。未见稳定态关键入口遮挡、明显非等比拉伸或双人串图。首开 1920 列表已有文字及战力但卡面未呈现，R1 clip 2 的 3.531 至 3.645，3.683 完整，R2 clip 2 的 4.141 至 4.264，4.305 完整。属原有异步初显差异，无对应原作同帧资料证明获批。
- **竞技场实战与结算呈现可见，正常退出及重启未验。** C/HeroBatch2Arena/20261218-043845-1dcd7ed2 clip 1 的 16.800 进入、17.200 选敌、17.800 至 18.900 清阵换人、20.766 两人可见，21.500 转场、22.357 入场，23.100 至 28.000 普速接战并有命中亮光，Skip 后 28.300 胜利。读 00001 与 00002 时攻击阵容变为 160、166，70041 从 10 到 9，参与 7 到 8，积分 1210 到 1240。独立解压 records 中 id 8 的 archive，双方共 19 条战报动作，含 2006002、2006602 和 1600401 对应的 2006001。跳过后的战报动作不计为实际播完。未触发 157 三键的逐键验证。
- **工具错误。** accept.py 请求 ResultExit 的 timeout=125 超过 120 上限，未执行退出。隔离检查点 pending=8，HomeVillageEntity.FinishArena 按 ID 清零。后续只应接续已提交的记录，避免重复付券。两组 transactions 哈希已核，restoration 双重精确、无活动备份或录制 PID，Unity 停止未暂停，final-console 错误为零。上述 pending 属隔离档。
- **规范和生命周期。** R/compile3、console3 编译完成且错误为零，code-r2 通过，architecture-r2 同前 9 个条件编译缺口。GamePlugin 采用 UIDefaultCacher，UIHero.Bind 预取含 119 个不同技能图标。UIResourceManager.BeginLoad 对在途请求合并、缓存命中调用 Ref，CompleteLoad 校验请求身份，null 回调合法。重复开页会再次请求已经缓存的路径，未见对应的预取引用释放，Shutdown 清空缓存。存在会话内引用计数增长风险，未据此推断重复生成纹理或 Spine。未对全员生命周期逐个销毁取证。

本轮没有给其他工单增加轮次。未验证的模式、技能分支、缺失派发及探索动作仍按首轮边界保留。

## 第三轮 · 续接通过，整单仍 incomplete，已用 3/3

R/freeze3.json SHA256 为 f4324f4c789adcbcf205a0e5ee2c81a1816c2131a9ca509695c7337fb3933b2c。1703 项哈希复算一致，较第二轮仅 accept.py 和 resume_arena.py 改动，R/accept-r2.py 与上轮清单一致。无产品改动，沿用第二轮代码、编译与四高度结果。另独立通过 UnityPy 从原包按容器定位 TextAsset，65 份正式 skel.bytes 与原始骨架二进制逐字节一致，见 R/Independent/binary.py 和 binary.txt。

C/HeroBatch3/20261218-044139-88b96c4f 使用第二轮已提交记录 8 的中断检查点。ArenaSystem 在 pending 非零时打开 UIArena，按记录 ID 回放。clip 1 本地 MP4 长约 48.55 秒，6.900 短显主城、7.500 自动回放、8.796 阵容入场、14.100 左方受击闪白、21.800 右侧群体特效、24.190 敌方倒地。分段细看 24.332 至 24.463 胜利与奖励，24.507 返回排名，26.473 回城，26.800 开始重启，39.100 重入主城。没有新挑战。actions.jsonl 仅 ResultExit、RankExit，acknowledged、before-restart、restarted 三个快照的 pending 均为 0，券保持 9、参与 8、积分 1240，攻击阵容和整组 records 与第二轮中断档相同。已复算快照哈希，末次 Console 错误为零，双镜像精确恢复、无活动备份和录制 PID，Unity 停止且未暂停。

**结论**　57 人模型已有真实骨架、正式绑定、隔离装配和逐人详情切换依据。原生检查与真实战斗覆盖分列。重复获取、代表固定战、竞技场双人出战及中断续接成立。未取得全部音效派发、158 采矿动作、各差异技能与跨玩法动态时序、全量切换释放的充分证明。列表初显缺图、预取缓存计数及架构条件分支仍须保留。MW-070 已有表和战报能力可复用，新增派发与缺动作处理交相应基础能力。保持 MW-071 未结项，不追加验收。章节可达性与本结论分开。
