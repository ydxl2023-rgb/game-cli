# GameCLI development instructions

## Test output retention and disk space

- Check free space on the output drive before large test runs and builds, and again at task completion. Below 50 GiB, immediately inspect project-owned test output for cleanup. Low space alone never authorizes deleting unrelated data.
- For completed runs, retain test videos, screenshots, frame dumps and raw JSON/JSONL test logs for 48 hours from last modification. Remove expired outputs during these checks. Identify generated files by run location and purpose, never by extension alone. Keep acceptance conclusions, provenance, required summaries and essential failure evidence. Preserve raw evidence still needed for pending review or unresolved defects.
- Record the exact paths of temporary standalone projects and performance builds when creating them, including those outside the workspace. Automatically remove these disposable copies when the task or performance acceptance finishes, after syncing changes and retaining necessary evidence. Recheck deferred items at the next cleanup.
- Verify ownership, resolved paths, active processes, locks and unsynced changes before removal. Skip active projects, builds and runs, user saves and backups, tracked files, source assets, configuration, unique edits and uncertain targets. Never follow links into other directories. Recheck free space and report reclaimed space and skipped items.

## Development workflows

Before writing, modifying, or reviewing Unity C# code in this directory, read and follow [the development-rules skill](skills/oathx/development-rules/SKILL.md). These are required project conventions confirmed by the user.

Before Unity implementation or refactoring, also read [the development source study](skills/oathx/references/development/README.md) and its relevant chapters. Run its source drift check, inspect the actual reference methods and target framework overloads, and record the reference mechanism plus any necessary product differences. Do not invent a replacement mechanism where the reference already provides one. Update stale conclusions before refreshing the source baseline. An inventory is not evidence of full source review.

For com.oathx.* framework work, start with [the Oathx skill index](skills/oathx/SKILL.md) and read the relevant module skill. Keep all skills for this framework under skills/oathx, with one system per directory. New system skills must link to the shared development-rules skill and require agents to follow it.

For product development based on the Launch, Login, Loading, Master or Notice standard templates, read [the independent system development workflow](skills/oathx/system-development/SKILL.md) and the specific module skill. Templates are reference patterns, not mandatory product behavior. Their historical GameCLI examples are optional references; do not copy business dependencies or install unrelated systems by default.

For initial Oathx development environment setup, use [the framework setup skill](skills/oathx/framework/SKILL.md). It covers package installation, CLI setup, initialization, coding conventions, and acceptance checks for an independent agent.

For independent acceptance of an Oathx system delivery, select the target system’s acceptance/SKILL.md from [the Oathx skill index](skills/oathx/SKILL.md). Each system owns sibling development/SKILL.md and acceptance/SKILL.md under skills/oathx/system/<system-name>; acceptance must use that system’s specific requirements. Use a reviewer distinct from the implementing agent; preserve raw CLI evidence and return defects to development rather than editing the delivery during acceptance.

For a clean GameCLI practice project based on development, use [the practice setup skill](skills/oathx/practice/SKILL.md). Use development's branch packages and retain only the base entry infrastructure, with no business systems.

For Launch work, also read [the launch skill](skills/oathx/system/launch/development/SKILL.md).

For SV Login work, also read [the sv-login skill](skills/oathx/system/sv-login/development/SKILL.md).

For Loading page work, also read [the loading skill](skills/oathx/system/loading/development/SKILL.md).

For requests to continue Miniwow development, follow [the reusable development workflow](examples/unitys/miniwow/tools/development-tasks/DEVELOPMENT-WORKFLOW.md): inspect current progress and source evidence, select the next scope, ask only unresolved product questions, and deliver one complete prompt for the user to copy into a new chat. Planning, decomposition, conventions, UI/function comparison, and acceptance are agent responsibilities; do not require routine plan approval or start the next implementation batch during this planning handoff. Final functionality, UI and dynamic behavior must match the provided references except for explicitly approved, documented differences. Preserve factual source provenance and acceptance records.

Use the latest installed PowerShell 7 (`pwsh.exe`) for Windows shell commands. Do not use `powershell.exe` unless the user explicitly requests compatibility testing.

## UI Studio project / Unity identity

For development, code synchronization, or prefab generation initiated from a UI Studio project, first call `gamecli_ui_unity_binding` with that explicit `projectId` and `requireVerified: true` (or validate the project's `/api/studio/projects/{id}/unity-binding` response has `status: verified`). Use only the returned local Unity path. Check `ProjectSettings/GameCLIProject.json` matches both IDs before writing. An unbound, unavailable, or mismatched binding blocks Unity writes; do not infer a target from the project name or the reference engineering directory. Preserve the identity file when moving the Unity project. A standalone task explicitly targeting another Unity project is not implicitly a UI Studio project task.
