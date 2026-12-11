# MW-062 独立离线审查（冻结前）

R，2026-12-04。本文不构成 E01–E06 或 UI 通过；当前 Unity 仍归 M，尚未编译/加载 EquipmentReviewObserver 或执行 run_062。

## 方法与归属

已读原版本 HotUpdate `744389e4e7176fd4244b874bc4da95b0e863b04dc563b24e9c966a3dca77a415` 的 UIForgeView→ForgeProxy、UIEquipmentDealView→DealWithHero→BuildingHeroStateBuyEquipment→SellEquipment/OnSellEquipment，以及 HeroData 属性/装备消费方法。文件逐项来源见 B 的 source-sha256.json。

原作输入是明确英雄身份、建筑身份、仓库装备实例；职业 Common=999 或匹配、个人金币、占用状态均须校验。成功 ack 才更新英雄、移出仓库并按 revertEquip 返还旧装备；失败不预先发装。移动打断清目标、解除 dealing 并停止 timer，15 秒占用过期另行清理。当前产品的必要差异为已交付的直接确认后离线原子提交，没有实现原作世界移动取货 AI；不得称完整原作流程一致。

目标 BlacksmithEntity 当前已由 SelectHero 校验真实拥有者，Sell 在提交时再次校验归属/库存实例/职业/个人钱包；HomeVillage 复制候选后统一 Commit。Cancel 清 recipe/equipment/quantity，保留选定英雄；重开选择生命周期需实跑。CaptureAttributes 从同一村庄装备归属投影原单位基础/装备值及实例 ID，没有第二份持久化属性真值。S2只验该接口，060/063仍需证明实际战斗消费。

五个原首级合法配方均 Weapon=1。本轮必须验证两位真实拥有者各一件同槽、替换返仓、人数/件数/槽位分别正确；同英雄多部位不在此配方范围，不能暗造 Armor/Ring 后声称自然验收。

## 资源与源布局

当前 RESOURCE-MAP-equipment.json 31项内容/GUID独立只读审计全部匹配，原始输出在 `client/Library/GameCLI/MultiPartyBattle/acceptance/offline-062/resource-map-current.json`。该审计尚未绑定最终冻结候选，不代替 UI 实跑；bundle CRC 为记录的来源值，本轮未重算 bundle CRC。

新增根轴心原始块证据 equipment-root-pivot-evidence.json：HeroLevel 70×70，pivot=(.5,.5,true)；CommonEquipment 160×160，pivot=(.5,.5,false)；HeroHeadMask/ItemTier/HeroHeadPro/HeroHead/ShopHeroEquipment 根无 pivot。不能把根 pivotAnchor 与子对象 pivot 混同。RecommendationMessage 源区域702×120且非single，应按源换行/autoSize处理；已知剪裁和嵌套偏移正在M/B修复，不对已知有缺口画面运行签收。

## 冻结与实跑要求

冻结前 B 的 MW-062-MECHANISMS.md 仍需同步已实现 selectedHero、已导出属性源表和已确认本地规则，移除“拟增加/待决”的过期叙述。M需提供精确manifest及SHA并明确移交Unity独占。R随后核身份/候选/原档保护，编译外部观察DLL，按PLAN-062执行真实按钮交易、边界、旧档、1920/2400实跑及2160/2340几何；保存Setup与业务/Stop Console，不以清日志掩盖错误。

059签收不等于062签收；062未签收前063不得正式实施。最终I01自然开放、实际多人战斗与父章节状态仍需在联合候选另行验证。
