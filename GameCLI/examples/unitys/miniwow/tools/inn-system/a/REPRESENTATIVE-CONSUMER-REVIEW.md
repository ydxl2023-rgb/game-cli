# 旅店代表消费者138：原生地图身份增量草稿

状态：仅workspace草稿和离线原来源核对，尚未编译、导入、保存prefab或动态验收。R继续独占Unity；A未动正式输入、Assets、用户档或computer-use。heroArea四源草稿仍独立保留同批集成，不与本增量互相覆盖。

## 范围与配置契约

M/B只为旅店容量与本人金币不足的必要代表消费者补正式ExploreDispatchHero138一行：ActorID12、Return为现Recruit138.End(-19.59,35.3,-5.33)。现初始HP100/Gold0不变，138真实探索取得18币不足22售价的场景由R实跑，不补币/挑seed或宣称现已通过。A只做显示身份接入；不实现完整探索、章节、钱包、行动力或新AI。

已纠正初始口述概念：当前正式ExploreDispatchSetting.MaxHeroes是6；原生occupied/empty和map markers均已有6槽。125/129/133是**现显示身份字典**三项，不是上限或三个显示槽。本草稿仅字典变[125,129,133,138]四项，所有6槽及MaxHeroes6不变。

## 读过的实际机制与原来源

- 当前正式方法名是`MiniwowBattleMapSetup.InstallRoster`，而非BindRoster；其full作者目前固定modelIds三项，按既有文件公式装160×160footer图。
- `MiniwowBattleMapExplorerSetup.Install/Apply`读取map-explorer-assets/binding.json，按modelIds顺序配rawPortraits和portraitQualities；当前正式binding只有三项。Apply会重建marker显示，不能为本次只补身份而运行它。
- `BattleMapRosterView.Show`按实际current explorer.heroId执行Array.IndexOf(modelIds)，分别取footer portraits与marker rawPortraits/portraitQualities。现缺138会越界，不能靠把其投影成其他英雄或增加槽来修复。
- `BattleMapExplorerView.Show`直接使用本人raw head、quality和profession，继续投影唯一stamina比例；不写业务。
- 原`UIExploreHeroCom.SetHero`取本人Cfg.HeadIcon与HeroQuality/TradeType；原`UIHeroHead.SetHero`同时切quality controller；UIHeroHeadPro继续调用其本人头像/等级/星级/职业。新身份首次引入quality2，不能让页脚固定quality1底框。
- 已阅读共享规范、development README/FRAMEWORK、Widget、Actor/Battle相关技能与上述完整方法；新任务再次执行漂移检查仍stale/559，未刷新baseline。不把文件清单冒称全库源码审计。

## 138原始头像与品质：不是近似替换

原tbhero138：HeadIcon=`ui://CharacterIcon/hero_head_20038`，BodyIcon=`ui://CharacterIcon/hero_20038`，HeroQuality Epic=2，Trade Mage=3，InitStar=1。

|用途|实际来源/正式资源|本轮处理|
|---|---|---|
|页脚头像160×160|Common/Icons/hero_head_20038_native.png|已在内存按原226留白+HeroHeadMask及(-33,-34)重建，RGBA逐字节完全相同；复用正式GUID `8a97093dfb94ec44f9cc16d4e69befff`，不复制到BattleEntry另造一张。|
|地图标记raw226×226|原packed113×128，original226×226，offset(60,43)，upright|复用现prepare_map_explorer_binding.py的原padding算法，新增RawHead138.png；不能拿160footer裁切图充当raw图。|
|页脚quality2底框|BattleEntry/Images/hero_head_epic_frame_native.png|与原Common/images/common_bg_4_1原生160像素逐RGBA相同，复用GUID `8045218c0c2ff314cb003c71489db492`。|
|旧quality1底框|BattleEntry/Images/hero_head_frame_native.png|与原common_bg_4_0逐RGBA相同；旧三身份仍指该原GUID `1951bdf47119cb04fb05df98f9abd354`。|
|原Body|BattleEntry/Images/hero_20038_body.png|已经正式存在，原GUID保留；本次地图头像不借用Body截图。|

原HeroHead实际quality gear页序0..4分别对应common_bg_4、4_0、4_1、4_2、4_3；2→4_1不是按名称猜测。完整原表、packed/meta SHA、正式图GUID/尺寸/SHA及页脚等像素证明见workspace/representative-consumer/SOURCE-MAPPING.json。

新RawHead138输出SHA256 `20e8fe4241197c7e53ed57ff46b3df3d0b88c9275bc2ebb05006e2d048abfe3d`。A隔离调用本次实际generator草稿，把ROOT保持原只读来源、OUTPUT改workspace；旧125/129/133原全部source字段及PNG SHA完全一致，新行quality2/226尺寸符合原表。原正式生成输入和PNG没有被覆盖。见GENERATION-CHECK.json；这是原工具隔离运行，不是Unity运行验收。

## 最小正式差异草稿

`workspace/representative-consumer/minimal.patch`包含六现有文本文件差异，INPUTS.json记录各自正式输入/草稿哈希；新RawHead138 PNG单独在workspace。M合入前需复核输入sha。

1. `BattleMapRosterView.cs`仅追加private SerializeField的backings（现6槽Frame Image）和portraitBackings（按modelIds四身份的源品质底框），均有英文注释。Show复用同一modelIndex为现head和Frame.sprite赋值；没有新增UI节点或业务状态。
2. `MiniwowBattleMapSetup.cs`长期InstallRoster不再固定三身份，读取同一binding.json的ordered rows；原6槽建造不变，仅保留现Frame引用并写四身份footer/quality backings。这样下次正式full作者不会删回138。
3. `MiniwowBattleMapExplorerSetup.cs`新增明确窄`InstallIdentities(bool dryRun)`，不运行Apply、不重建markers或动几何/星/职业/选中监听。dry先核现footer/quality资源与raw源，拒绝覆盖任何不等于源的现raw PNG；write只更新modelIds/portraits/rawPortraits/portraitQualities及上述两组底框引用。已存在raw Sprite直接复用，新RawHead138沿原Import→AssetDatabase生成meta和GUID。序列化前后移除这六个允许字段作DeepEquals核对，保留其他roster字段；prefab原GUID保存不变。
4. `MiniwowBattleSceneSetup.cs`沿现Stopped Editor队列窄加map-identities-plan/map-identities操作，均只调用上项。沿现队列`client/Library/MW024/rebuild.request`，原result为同目录rebuild.result；请求是对应操作的纯文本，写完临时文件后原子发布。这个历史目录名不是新建系统/工单框架，不运行full或map-motion。
5. `prepare_map_explorer_binding.py`保留原padding生成方法，只补138及已核正式footerPath/qualityFramePath映射；quality/trade不从UI猜。支持范围止于四个实际字典身份，不伪造未来英雄资源。
6. `map-explorer-assets/binding.json`新增138，旧三行原字段不变，只增加两列正式资源绑定。raw/quality/footer的顺序统一由这份输入驱动，非另造运行时配置或重复钱包。

新raw正式目的路径`Assets/Data/Widgets/Common/Icons/RawHead138.png`；M先正式安装/运行现padding准备器，再Stopped Editor native dry/apply，不手写YAML或meta。现UIBattleEntry GUID及所有未触字段须通过原生检查与序列化对比保留；A尚未实际保存，不能提前声明已保留通过。原BattleMapRosterView及Explorer runtime除本人头像/品质投影外不改。

## 集成与独立影响复验

M/B按Excel先新增dispatch一行再正式导出；A不碰该共享源表。准备器与binding/RawHead138来源、三位作者及runtime映射应进入新候选冻结依据，旧输入和失败证据保留。此增量与heroArea草稿没有共同正式文本文件，可同批集成；不要调用旧三身份full作者覆盖本窄结果。

需要M当前代码/架构检查、Unity编译及Stopped native dry/apply；原生检查四字典长度与顺序、quality1/1/1/2、原6槽/6markers数量、footer/Frame实际引用，UIBattleEntry GUID与非允许字段DeepEquals、Console。规则检查不会自动覆盖原表/纹理或动态选中身份。

R独立实际投影138的footer/rawmarker/quality2与本人wallet/stamina身份，穿插旧125/129/133仍相同；切选/关闭/重开/回城及旅店实际等待、本人18不足22、释放名额后的调度按新候选实跑。若自然取得或经济场景与预期不同，以真实数据为准，不能靠本显示接入宣称已满足。不得在本修复自动启动完整探索或批量章节。
