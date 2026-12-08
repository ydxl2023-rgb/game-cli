---
name: inn-development
description: Develop an Oathx inn with food production, actual hero arrival, personal payment, capacity, recovery and durable service ownership.
---

# Inn development

Follow the [shared development rules](../../../development-rules/SKILL.md), [source study](../../../references/development/README.md), [Core](../../../core/SKILL.md), [Entity](../../../entity/SKILL.md), [Widget](../../../widget/SKILL.md) and [Widget Extension](../../../widget-extension/SKILL.md). Run the source drift check, read actual reference methods and target overloads, and record reused mechanisms and product differences before implementation. Apply [template fidelity](../../../system-development/references/template-fidelity.md) when extracting or adapting a template.

Inn owns service rules and orchestration; the existing transaction aggregate owns inventory, personal payment, income, recovery and receipts in one commit. World navigation owns movement and visibility. UI owns VM binding. Do not duplicate inventory, wallets, recovery clocks or hero AI.

Distinguish waiting, reserved travel, paid service and departure. Revalidate stock, actual final price, eligibility and capacity at arrival. Unpaid cancellation releases ownership without charging; closing a page does not cancel paid service. Persist the paid deadline and frozen recovery effect; completing it must not charge again. Migration preserves previously paid services and their deadline.

Read every configured goods entry in its original order. Production observations belong to the actual product ID; a global count cannot be reported for each product. Capacity must have real consumers. Record waiting wakeup behavior without claiming FIFO unless the source establishes it.

For Miniwow, also follow the [product skill](../../../../../examples/unitys/miniwow/skills/miniwow-project/SKILL.md), [full inn plan](../../../../../examples/unitys/miniwow/tools/development-tasks/NEXT-INN-SYSTEM-PLAN.md) and current user instruction. They define MW-064, levels 1–200, the approved six-food correction, automatic production, process/UI requirements and lawful inputs. These local rules are not original server facts or hospital defaults. Keep original manual production commit timing and zero-second services.

Deliver the mechanism/ownership/configuration/acceptance matrix, formal Excel/export/resources, migration and recovery interface, and a frozen candidate for a distinct reviewer using [inn acceptance](../acceptance/SKILL.md). Full system acceptance is separate from historical MW-022 scope. Do not start another system or chapters as part of inn delivery.
