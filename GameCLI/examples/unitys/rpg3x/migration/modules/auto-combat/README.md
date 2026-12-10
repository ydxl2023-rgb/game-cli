# Player automatic combat and manual movement priority

Status: self-tested (2026-12-10). Actual Unity verification PASS ALL with zero Console errors.

Sources: old Game/AI/XAIPlayer.lua, XAIActor.lua, XAIInput.lua, XInput.lua, and Game/Fight/XUnitShape.lua target selection. XAIPlayer inherits the generic actor AI. Player targeting searches living fighting enemies without DetectionRadius; the old default SelectPrioritySkill actually chooses shortest configured cooldown, not the unused GetMaxPrioritySkill method.

Home retains AIMaster for player commands and advances an independent instance of the existing combat behavior tree from fixed simulation Update. The shared control selects learned, enabled, non-passive, ready skills with exported timing; player skills use cooldown then stable ID order. AI acquires targets, approaches casting range, faces targets and uses the existing authoritative skill/damage timeline. Monsters retain their current selection order.

Directional input and explicit click destinations suspend the player's behavior tree. Directional motion remains direct grid-constrained movement, without path searches. Manual movement interrupts the current skill as explicitly requested; this is stronger than the legacy DragByAxis restriction during casting. Holding the joystick at its center retains manual ownership; pointer release resumes automatic combat. Click navigation retains priority until arrival. Number-key requests remain available when not manually moving.

World appearance changes refresh the current weapon's skill repertoire, preserving cooldowns. Committed learned-skill notifications refresh the active Home hero through the existing system event path, rather than polling or requiring a skill-key press. Pausing both worlds freezes decisions; world shutdown disables the tree.

Evidence: runs/20261210-auto-combat. No new damage formula, resource cost, attack reward, UI toggle or server deployment is part of this slice.

Acceptance uses real Login UI and UIJoystick raycast/pointer-down/drag/up. It confirms automatic pursuit and damage without key presses, two seconds of manual movement without new skill starts, interruption, release recovery, target reselection, pause, no-enemy idle and exit. The extended run also switches SwordShield to Bow during combat, verifies the new skill repertoire and real arrow damage, restores the weapon, and verifies learned-skill notification synchronization using an in-memory learned-rank fixture (not a new end-to-end learning purchase test). Enemy AI is disabled and target HP increased only in the isolated test profile. Temporary probes are archived and removed via AssetDatabase. Code/architecture checks passed; no Player build or submission/push.

