# MW-072 战斗材料开发核对

以下为开发证据。Unity 原生执行、画面、真实存档与独立验收仍须另行记录。

| 原方法或字段 | 产品消费者 | 本地差异与提交时点 | 核验证据 |
| --- | --- | --- | --- |
| Zombie.UIBossEntranceView 的 BattleGroupCost，Dungeon.UIGroupBattleMainView 的 GroupBattleStart | BattleEntryEntity.SelectRandom / Gather，BattleSystem.OnAssemblyReady，HomeVillageEntity.RecordRandomAssembly | 入口、发起和首次扣票前均检查 ConsumerAvailable。首次成功集结在同一个候选存档内扣票、保存战报、税率与抽取。已付换位沿用首次材料。 | 静态追踪，待实际集结与拒绝验证 |
| tbadventurerandomevent.TypeEffect.BattleId → tbbattle.RewardPreview、BattleDrop.Num → tbitem.ItemType | FightRuleSnapshot 与 FightMaterialDrops.Freeze | 服务器 DropID 内容未知。仅把正数 Material 预览数量作为权重。独立随机流按 Lane、波次、槽位对完整预抽阵容中 IsElite 的怪物逐个预抽，随后冻结通关额外抽取。每抽一份。 | 223 条关联检查，正权重材料池长度 1～6，BattleDrop.Num 为 1～3。201001 的 70039 未纳入材料池 |
| tbmonster.MonsterQuality、Gold，LevelProxy.AddExploreItem | FightResolver、FightMaterialDrops.Assign、TaxEntity.AccrueBattleIncome | 以实际战报中生命归零的唯一敌方实例核销获胜路精英。胜利路按槽位轮转，总胜额外按所有路编号及槽位轮转，包含败路。按英雄合并同物品，结算与金币同事务暂存。无 materialDrops 的旧场不补抽。 | PowerShell 7 Add-Type 编译实际 FightMaterialDrops.cs 与隔离 DTO 夹具，验证五波、重复击杀、未杀、两胜、一路胜、全败、旧场。此项仅为算法冒烟 |
| Dungeon.UIRandomGroupBattleOverviewView.OnShow / SetTeamItem / CloseView | BattleSettlementEntity.CompleteRandom → UIBattleRandomOutcome.Show | 从本次已接受收据按路及物品汇总，沿用原品质逆序、空态、队长、统计与逐队入场。显示和返回均不发货。 | 核对原方法、已有 UI 及 UIWidget.Ref / Unref。待原片复核 |

换位沿用 BattleDeploymentEntity.Swap 的同 attempt 及 inputs。FightRuleSnapshot 的复制构造保留抽取，FightReport.Capture 用现有 JSON 契约保存。重启后的已付战报没有非持久计算输入，沿用冻结阵容，集结页可用换位次数显示为零。该限制需在恢复验收中明确。

development 源码漂移检查返回 stale，未刷新基线。核对变更中的 UIRewardEntry.Unref，延续共用组件的嵌套订阅释放方式。此次使用已有结算 Widget 和已有绑定。

## 地区 2 代表场 202001

原 tbbattle 指定 map_2、MonsterShow 91004、普通组 10028、精英组 20028。30190～30196 的原始 Spine 素材齐全。91004 与 30190 均指向 moster_53_lang，沿用原 SkeletonData scale 0.0125，其余六个为 0.01。用已有 NativeGeometry 及项目 Spine 读取器实测 setup pose，乘原 MeshRenderer 所在 Transform 的 y 缩放，得到 DisplayHeight。核对 7 个模型的 attack、battle_idle、hit、run。原始动画长度见 native-bounds-202001.json。已有 Explore 对同图使用另一缩放，战斗采用独立 Skeleton.asset。

沿用 battle-system/assets/prepare_assets.py 的 rooms 读取器，限定容器 assets/data/models/room/map_2.prefab，跳过上一批 Spine 清单。按本地同版四个 bundle 解析 4 个网格、1 个材质和原贴图。按 DefaultPackage_106.202611191278.bytes 的校验信息取得 ef_pre_gw_chilun_zd_01 和 ef_pre_gw_dangong_zd_01，复用 recover-assets.py、collect-effects.py 读取原粒子、材质、纹理与依赖。大体积中间输入在 client/Library/GameCLI/RandomDungeonSystem/assets，prepare_area2.py 以该目录内 room-source.json、effects-imports.json 和原导出为输入，生成绑定。已导入的 Assets 与 meta 不依赖此缓存运行。

MiniwowBattleFoundationAssetsSetup 的 random-area2-plan 和 random-area2-apply 沿用 ImportInputs、CreateEffects、CreateScenery、BindModel、BindPage。map_14 仅提供现有 BattleLaneView 及关联组件，场景子树、房间、阵营点、贴图与网格均替换为原 map_2。原弹道使用程序 1、27、95、102。27、102 对第二纹理要求 MASKONEUVCLAMP，两个材质的 _Tex2 都指向专用 ef_tex_mask_12.png，通过 random-area2-mask 将该贴图的 U/V 限制到边缘，原生回读 Clamp。此为本地采样适配，未做像素等价断言。

静态读回 verify_area2.py 通过，详见 area2-refs.json。106 个怪物骨骼槽位、113 组模型几何及四类挂点、49 组特效键并行一致，台账核对新增 7 个骨骼 GUID 与攻击施放、命中、弹道 GUID。UIFight 第四组路径和房间引用匹配，入口四项依次为 201001、201002、201003、202001。另对正式导出 223 项逐条核实 MaterialItemIDs、MaterialWeights 与 BonusDraws，均与原正权重材料和通关次数相符。上述结果不代表实际战斗播放与最终验收。
