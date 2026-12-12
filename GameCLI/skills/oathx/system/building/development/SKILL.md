---
name: oathx-building-development
description: Develop configuration driven village levels and building construction, upgrades, effects and world presentation in an Oathx product.
---

# Village and building development

Read and follow [shared development rules](../../../development-rules/SKILL.md), the development source study and its relevant chapters, [Entity](../../../entity/SKILL.md), [Widget](../../../widget/SKILL.md), [Widget Extension](../../../widget-extension/SKILL.md), and [template fidelity](../../../system-development/references/template-fidelity.md). A distinct reviewer uses [building acceptance](../acceptance/SKILL.md).

The building collection owns building state; the existing village snapshot owns levels, inventory, wallets and receipts. Validate current state again when executing a displayed intention. Costs aggregated by item, building/village level changes, receipts and observations commit together. Rejections leave state unchanged. Do not create another progression store or infer unlocks from scene objects.

For Miniwow read its project skill and the current full system task plan. Read actual original BuildingData/BuildingProxy, UIBuildingPanel/UIShopUpgradeView, PlayerProxy/UIGuildUpgradeView and BaseBuildingController methods and their configuration inputs during implementation. Record original method/configuration to target method, necessary differences, state owner and commit point, effects and test cases. An inventory or historical acceptance does not substitute for these reads.

Preserve original construction, confirmation, success presentation, model changes, formula differences, cancellation and resource cleanup. All current original upgrade times are zero; do not invent timers, refunds or accelerators. NormalFormula output must use the original set difference; service prices, reduction and capacity must reach actual inn/hospital consumers. Future hero, supply and manufacturing consumers are explicit output contracts, not implemented capabilities.

Maintain every configured level and all ChapterTask/GuildLevel/MapId/PassedBoss conditions. MapId reads the existing unlocked-area collection. Generic BuildingUpLevelTo/GuildLevelTo observations read actual parameters and state. Preserve historical saves, ongoing paid services, HP and unique cleared-stage truth.

Use product Excel and formal export, native asset/Metadata tooling with preserved GUIDs. Reuse original UI assets and existing lifecycle/list/binding mechanisms. Protect the current user typed state and complete native namespace before runtime checks; isolate fixtures from lawful progression. Deliver a lawful full upgrade chain plus declared boundary fixtures and independent functional, original process/UI dynamic and code convention evidence.
