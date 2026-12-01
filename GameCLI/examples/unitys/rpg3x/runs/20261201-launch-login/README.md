# Delivery record

- Studio project: p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9, design revision 3.
- Unity identity: f07967e6-d02e-446b-a1da-374ec97b101c, verified local binding to rpg3x/client.
- Published sources: SvStart v7, SvLogin v11. Frozen JSON and extracted source/material files are retained here.
- Runtime installation follows development: local configuration load → entity startup → FunctionSystem-driven module activation; UI intent events route through GameUISender and the plugin dispatcher.
- Product adaptation: only Login installed, with local demo catalog and explicit pending-service text. No fake login success, no server protocol or unrelated product systems. Friends remains hidden because its service is not installed.
- Config pipeline: published CommonText workbook plus local LoginServer/FunctionSystem tables → e2cs generated classes/JSON → editor local configuration loader. repair-config.ps1 supersedes the first table-creation attempt in prepare-config.ps1.
- Primary prefabs generated through CLI ugui from frozen project roots. Field and class GUID bindings applied through CLI. ServerSelect uses the published native prefab and its original assets.
- stage contains the final installed files for its existing paths; sources/materials are the original frozen inputs. This is an audit package, not an idempotent one-command installer. Installation/scene helpers can overwrite assets; do not rerun casually.
- code-final.json retains five OX007 findings caused by the checker's Bind lifecycle classification. Framework/style requires Bind lifecycle before public operations; other findings marked review concern explicit editor/config/storage boundaries. architecture.json passed.
- Independent module results and raw runtime evidence belong in acceptance/. Read the module verdicts and uncovered cases; generic tool status is not rewritten to claim complete coverage.
