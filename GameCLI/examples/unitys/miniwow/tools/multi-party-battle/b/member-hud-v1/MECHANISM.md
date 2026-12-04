# D060-UI02 冻结隔离交付

入口为`candidate-v1.json`；`member-hud-v1.patch`只包含两个既有文件的最小hunk及三个新文件，禁止拿隔离工程整文件覆盖主工程。主工程只读`git apply --check`通过。B未操作Unity或写main Assets/config。M负责集成和原生迁移，R负责独立复验；此包没有宣称UI通过。

## 原作方法→实际机制→目标沿用与差异

|实际阅读依据|输入、状态和提交/清理时点|本次沿用及必要差异|
|---|---|---|
|`Dungeon/UIGroupBattleCom.Init:78/AttachHero:129`|从本路首fight的attackers为**每人**从heroList取一项；字典用character.idx；`i==0`仅控制captain；各项1+i×.2秒后显示并播放in|15个原生预制项按真实路/槽位填充，空项Clear；每个BattleMemberHud保存同一FightParticipant的instance/owned/model/maxHP，未用槽位或primary替代HP身份。保留现15slot部署/结算和场内alliedBars。|
|`UIGroupBattleHeroInfo.InitHeroData:64/AttachHero:101/OnAttrChange:154`|CfgHero.BodyIcon、本人姓名/等级、本人HP/max；事件按匹配实体更新，HP0进入dead；每次HP变化TweenValue .2秒|从同一冻结成员取原BodyIcon和名字/等级；room实际已消费的alliedHealth[instanceId]驱动本人HP，不求和。最大值只用本场冻结maxHealth；旧报告缺失时沿现MaximumHealth的100兼容约定。独立HP/百分比/死亡状态，.2秒线性。|
|原`GroupBattle.heroInfoCom(e7vj4cmj/iefhg)`及递归组件|192×68完整块：fight_bg_38、common_bg_3(.4)、hero组件(.4)及BodyIcon loader(.7)、原Ellipse mask116×116、HeroLevel(.4)、captain(.7)、HP82×12、morale76×12、姓名和dead caption|恢复完整原块而非复制历史RouteDetail四节点。原GGraph图形type2及无轮廓白色ellipse已从原包解出；BattleMemberMask移植EllipseMesh中心扇形，不引入近似bitmap。图标保留原trim offset/原始canvas及GLoader裁切/pivot。|
|`UIHeroLevel.SetLevel`、原tbglobal.HeroUnderframeLevel=5|`min(level/5,pageCount-1)`选择原style页，显示实际等级|精确六页图及原顺序，由源记录注入native字段；不加成长机制。|
|`UIGroupBattleMainView.OnShow:200`及原ShowHeroDetail gear|初始展开，4秒后关闭；玩家切换时取消自动关闭。原heroList显示xy=[0,4]，隐藏[-190,4]；详情显示时team plate/name/power的look alpha0|保留既有4秒和真实按钮，展开时隐藏相应九个heading，避免姓名/队名叠压；右侧stage、room布局和投影不改。原卡独立in/.2秒stagger/idle；不冒称完整士气、逃跑或HUD攻击动画已实现。|
|原GProgressBar.TweenValue及EllipseMesh公共reader对照|原HPTween显式EaseType.Linear；原进度titleType0=Percent。原hero mask type2、ellipse半径/扇形算法|17项自检含.1秒中点，防止把QuadOut误作HP插值。公共reader仅辅助字段/图形语义，原包字节/方法才是本产品证据，不称下载master就是原服同版源码。|

原UIGroupBattleHeroInfo同时消费Morale，但本批v3没有权威士气输入。保留原节点且隐藏整条moraleBar，不画满、不发明数值或士气规则。支持边界为本人的身份、BodyIcon、等级、captain、HP/百分比、死亡、入口与idle；原完整士气/逃跑/攻击头像状态机不在本缺陷修复内。

## 实际目标与失败清理

旧`BattlePassageView.BindPartyCards`使用roster[0]填单个routeName/portrait，UpdateRoom又把sum(currentHP)/sum(maxHP)填该条。R截图第三路有125/139两模型但只显示125名/聚合条，本次已直接查看原图并保存其SHA。

新`BattleLaneView.HeroHealth(instanceId)`只读同一播放字典；`BattleMemberHud.Tick`对每个已绑定实际成员查询本人HP。没有推导战斗公式、写存档、读取最终预计算HP或改变目标选择。UpdateRoom仍由实际`UIFight.Passage()`消费者进入，未绑定历史孤立Passage。旧routePortrait/Names/Health序列化字段仅供历史制作工具兼容，迁移后清空数组、旧四节点被删除，实际Runtime完全不用这些聚合引用。

本项不创建协程、GTween、订阅或外部资源所有权；动画由现Frame UpdateRoom按UI elapsed采样。Clear清实际身份并关空项；自动隐藏详情时保留已绑定身份以便真实按钮再次展开。页面/场景销毁后所属项一并销毁，没有晚到回调可写新战场。加载或绑定资源缺失、hash/GUID不符、预览后page变化明确抛错，不替代原图、不吞错。Apply在finally卸载PrefabContents；失败不会删除用户原存档或撤销业务收据。

## 资源与原生迁移

`resource-map-v1.json`覆盖12项：3个精确已装字节/GUID复用、9个已在本地原FGUI包中的图，按原rect/offset恢复透明canvas。原图、派生图、目标路径、既有GUID、itemID及原包版本/manifest/size/hash/CRC/PathID逐项列出；新GUID由M原生导入后补录。`resolve_sources.mjs`用既有DB连接在READ ONLY事务核15条原asset/parent及三个源包，对原106 manifest核size/hash/CRC，全部verified。没有联网恢复游戏素材。

原字体复用已装`Common/Fonts/fangzhenglanting.ttf`；StartGame.defaultFont实际为FangZhengLanTing。R原图、原客户端方法、原包组件、现目标文件的SHA均有清单。

M在当前main完成C#集成/编译后执行：

1. `MiniwowBattleMemberHudSetup.Preview()`，保存原JSON；仅报告来源/当前实际UIFight.passage/三drawer旧子节点与page SHA。
2. `MiniwowBattleMemberHudSetup.Inspect()`，核实际owner、旧/新memberBindings和page SHA。
3. `MiniwowBattleMemberHudSetup.Apply(inspect.sha256)`；仅修改UIFight实际passage三drawer及对应绑定，导入缺失九图。保留其他模型/资源/room/部署/结算节点和GUID，不重建全页。
4. 再Inspect，核15个typed member、每路5项、九heading、每个field非空、实际native GUID；记录候选hash。原生Apply校验Miniwow身份及独占Edit状态，预览后page变更必须重新预览。

## 适配与已完成检查

原heroList为单列autoResize、lineGap=-6、overflow Visible，显示xy0,4，item名义宽192被list189同宽。1080换算1.5；每项高102、步长93，保留原相对结构/字形/图标比例。现1920路高约466，未来5项连末级盾及原BackOut overshoot会约501高；仅高度不足时整个drawer一次性等比缩小，不按尺寸微调，不改战场。`geometry-check-v1.json`在1920/2160/2340/2400、1/2/4/5项共16几何组合均不越本路底边。**当前自然总容量4、同路最多2；4/5项是未来几何边界，绝不声称自然5人通过。**

- 全量离线编译：当前main的实际298份源码/真实生成Config，加5份隔离HUD覆盖，0error/2既有warnings；原始`compile/raw.txt`，所有输入SHA见compile/inputs.json。M实际ConstructionTaskID生成Config已授权原样copy到隔离；没有shim/手改生成类。
- 两组17项：实际候选BattleMemberHud及实际lane getter抽出体，UI对象替身；覆盖139独伤125不变、本人maxHP冻结、实际owned/instance/model分离、换位、死亡/百分比、captain、独立延迟、Clear/重绑。原始selfcheck/raw.txt。初次工具替身漏GameObject的失败日志保留；修复仅在tools替身，未改产品掩错。
- main最小patch只读apply check、隔离diff check通过。工具断言/几何/编译不替代原生UI通过数。

R复验：真实125/139同路两完整卡；指定139或125受伤时仅本人条/百分比变化；交换位置后名字、BodyIcon、ownedID/instanceID、等级和HP仍对应；详情真实切换/4秒自动、死亡、变速、回城重开与清理；1920/2400主要位置/点击/遮挡，中间尺寸几何。其余未变部分只能按新候选差异依据复用既有证据。
