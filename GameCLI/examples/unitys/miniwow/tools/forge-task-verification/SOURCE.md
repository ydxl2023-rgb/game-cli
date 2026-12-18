# MW-051 源码依据

原件从 research/code-study/managed/decompiled/HotUpdate/Zombie 起算。配置位于 research/config-study/tables。产品从 client/Assets/Scripts/Systems 起算。

## 操作、回包与表现

- BuildingInteractiveModule.cs 462–480 处理商店交互，BuildingProxy 的三店升级独立。UIEquipmentShopView 订阅 ForgeEquipment 与 JumpToForgeEquipment，UIForgeView.OnClickMaxBtn、GetMaxNum 和 OnClickForgeBtn 读取 ItemProxy.GetItemNum，按 FormulaCost 和图纸计算并核验数量。原配方是 tbheroequip，tbcrafting 的四项 RawMaterial 与 tbequipmentshop 的售卖资格不能替代它。
- ForgeProxy.cs 168–185 以 GetEquipBuilding(paper) 求 buildingId，HeroEquipForgeRequest.forgeId 为 paper，num 为所选件数。仅通过 UIUtils.CatchError(ack.code) 才向 CurBuildingStorage 头部插入 ack.equipMetaList、调用关闭回调、打开 Forge/ForgingPage、通知 ForgeEquipment。失败不进入成功块。UIForgingView.OnShow 取 tbbuilding.NPCUiModel，idle 与 1 秒进度并行，完成转 ForgeFinishPage，OnHide 销毁 Spine。UIForgeFinishView.OnShow 按 oneCtrl 分单件详情与列表，后者每项延迟 0.07 秒，点击可看详情。组件及素材定位见 ../equipment-system/resources/source-ui.json、source-usage.json 和 manifest.json。
- UIEquipmentDealView 的 DealWithHero、HeroEquipSetHeroResponse 与制造不同；ForgeProxy.DecomposeEquipment 删除实例并展示返还。ShopProxy 的商品、HeroProxy 的英雄数据各有独立消费者。原 TaskProxy.UpdateTask 接收 TaskMeta，未恢复服务器据何事件加多少。UIMainView 使用场景领取，UIChapterTaskView 调 TaskReceiveRequest。GotoTaskGuide 取 JumpType，../GuideManager.cs 依成功 NextID 或失败 FNextID 走链。
- 1041001–1041010 依次导航 60002、等待 0.4 秒、推荐、打造、等待 0.5 秒、结果交易、推荐、英雄交易、两次交易列表指引。逐节点表达式见 forge-tasks.csv，静态目标见 ../full-game-gap-audit/chapter-guides.csv 和 UIBlacksmithHero、UIDealItem。交易手指不改变计数。尚未由 63828 自然触发。

## 本地机制

MW-077 已确认的本地规则为制造成功件数。三店复用 BlacksmithEntity.Operations.cs 的 CanProduce 和 BlacksmithEntity.Forge。HomeVillageEntity 在单一候选内扣款、生成实例并追加货架，用尾部本批实例播放 UIBlacksmith.Production.cs 的 PlayProduction，ReleaseProduction 清理表现。UIBlacksmithConfirm.Bind 注册滑块、最大与确认，解绑移除监听。BlacksmithSystem.ExecuteAction 成功后关闭确认，发送 HomeVillageChanged，OnVillageChanged → ReportProgress → VillageTaskObservations.ReportEquipment，TaskSystem.OnProgress 仅有变更才保存。退出由 UnsubscribeAll 取消。无新增经济、事件、资源、预制或导表。

## 框架与漂移

development/index_sources.py 只读返回 stale。涉及参考 HomeEvents、商店、编辑工具、XEventDispatcher、XEntity、RPC 和第三方等。复核 development HomeSystem 订阅与取消、XEventDispatcher.DispatchEvent/Unload 和 XEntity 的 Merge 路径。当前 Miniwow 采用自身 LocalPackages 的 XEntityManager.QueryEntity<T>() 按类型名找已注册实例，缺失抛错。XPluginUtility.FireEvent<T> 经 XPluginManager.FireEvent 同步分发，任务由系统订阅接收。村庄及任务已有 PlayerPrefs 保存边界，不改用框架 Merge 或模板商店。配置沿用正式 Excel 与 IConfigData.GetName/GetData。漂移不能作为迁入模板业务或刷新共享基线的依据，未改共享基线。
