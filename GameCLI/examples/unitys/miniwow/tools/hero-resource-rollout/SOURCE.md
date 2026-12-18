# 原件、方法和差异

## 当前基线

0d62b467f 的 roster_all.py、hero_media.py、MiniwowHeroResourcesSetup 预览和整批安装路径，以及 [秘境表交付](../manor-mystic-realm/TABLES.md) 已包含原 57 人主城、部署、技能与房间装配。f5e0fc7d9 的 BindOwnedHeroes、prepare_reward_roster.py 和 BattleDeploymentEntity 变更覆盖早期已拥有英雄部署与 135 等补充。ea27558b3 后 UIArena 仍保留早期 29 人数组。后续 c06fd7bdb 补固定战，a051a7906 增随机副本及受击声。12 月 13 日的 7/8 只适用于历史快照。

## 原作对照

研究代码以 research/code-study/managed/decompiled/HotUpdate 为根，属于反编译结果。没有原版服务端。tbhero 的 Model 指主城挂载，FightModel 服务战斗及详情，二者的子节点、比例和方向分别记录。[原包、层级与骨架](MODEL-SOURCE.md) 以 v106.202611191278 清单、缓存 MD5、包内定位、骨架和图集载荷、贴图像素、Unity GUID 串联。不同 GUID 可以是同源资产，不能直接比较序列化文件和原始骨架的 SHA。

- Zombie/HeroProxy 的池初始化及权重有服务端输入。项目由 RecruitEntity.Dynamic 与存档决定候选和提交。UIHeroDetailView.Refresh、UINewHeroView 调用 UIUtils.ShowHeroSpine，详情循环 idle，UIHeroCallingView 使用独立 BodyIcon。FGUI HeroDetailPage 的 spineGraph、qualityIcon、技能列和翻页保留为原组件证据。UIHero.ShowModel 重新初始化同一 SkeletonGraphic，按实际高度等比缩放。128 已有真实动态资源，未给其他人扩展历史静态差异。保留已批品质 3 背景。
- CharacterIcon 图集包按原清单校验。verify.py 读取原 Hero、HeroHead、HeroGallery 的独立提取图及 sprite.offset、original_size，恢复透明边界后比较预乘可见像素。138 的一份头像沿用 next-capability-batch/b/prepare_reward_assets.py 的 hero_head_01 遮罩及 (-33,-34) 160 方形裁切，同时核 RawHead138。未对所有图集重新解包。头像与半身、完整 BodyIcon 分列。
- 原 BattleHeroEntity、BattleCharacterEntity、BuildingHero 与播放映射及音频证据见 [技能原件](SKILL-SOURCE.md)。技能动作和命中由播放表驱动，未为没有 Spine 事件的动作制造事件。原探索 UIExploreEventCom 与 CustomAnimator 的采矿调用见模型专项。

## 框架

源码漂移检查 index_sources.py 为 stale，559 文件、196 变化，包含 development 的 XBundleCoreCoroutine、XEventDispatcher、XEntity 及大量第三方文件。未刷新共享基线。参考 GamePlugin.TryLoadAsyncConfiyFiles 按 cfgBundle 在编辑器发现 TextAsset，包模式 XRes.LoadBundleAsync。当前 GamePlugin.TryLoadConfigFilesAsync 保留配置目录机制和产品安装代次校验。GameUILoader 的泛型和 Type 重载均转同一 XRes；本次未接管包下载或修改框架。

MetadataSyncFactory 对字符串先清图，再委托 UIResourceManager，使用 pending 标识拒绝过时回调，UnSync 使迟到回调失效。UIHero.Bind 走既有泛型 LoadAsync<Sprite> 和会话缓存，在列表阶段预取详情图。BeginLoad 合并在途请求，缓存命中增加 Ref，Shutdown 清空。预取没有订阅或捕获页面，重复开页引用计数风险详见阻断表。Deactive 清选择、列表、链接回调并隐藏模型。ArenaBattlePlayback.Close 释放战场和数字，UIArena 解除 healthChanged。制作沿用 MiniwowHeroResourcesSetup.Poll、Key、StringKey、SerializedObject、PrefabUtility，预览不保存，finally 卸载。

已进行专项调用链和数据复算。未逐行人工通读所有系统、协议及历史资料，未独立重建每个内部粒子材质，也没有原作逐帧全量对照。
