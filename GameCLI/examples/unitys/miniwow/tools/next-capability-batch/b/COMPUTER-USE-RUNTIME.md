# Computer-use runtime dependency preparation

2026-12-06. This is a tool dependency repair, not a product change or an acceptance result. B read the installed computer-use SKILL.md and guidance.md, coordinated with R, and performed only filesystem preparation and Node module resolution diagnostics. B did not import Sky, launch a helper, control a window, operate Unity, change a user save, modify global Node, or modify the portable/plugin source.

The installed portable package root is `D:/ai/my_git/codex-hack/portable/codex-26.1117.4957.0/app/resources/cua_node/bin/node_modules`. It uses `%40oai` and `%40statsig` encoded scope directories. `@oai/sky` 0.7.24 requires `@statsig/js-client ^3.32.6`; installed js-client 3.33.3 requires exactly client-core 3.33.3. Both original dependency packages are present. No npm download, substitution, or package implementation change was needed.

R had registered a task-owned module directory whose `@oai` and `@statsig` junctions pointed into the encoded portable scopes, and a second task module directory containing normal scope copies. R still observed `Module not found: @statsig/js-client` after reset. The old registered path could win package resolution and realpath Sky back into the portable tree, where native scoped transitive resolution cannot find the encoded dependency directory. This is the working diagnosis; actual node_repl recovery must be established by R's import result.

B copied the complete installed packages into the ignored runtime:

`D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client/Library/tools-runtime/computer-use/node_modules`

- `@oai/sky`: 0.7.24, 277 files.
- `@statsig/js-client`: 3.33.3, 26 files.
- `@statsig/client-core`: 3.33.3, 107 files.

All 410 copied files were individually compared by SHA256 against their original source. The runtime's `source-manifest.json` retains every path and hash. `resolve-only.mjs` uses Node createRequire/resolve without loading package code, and `resolution.json` proves Sky, js-client, and client-core all resolve into this runtime using the normal scoped tree.

R explicitly allowed replacement of the task-owned old scope junctions. They were preserved, not deleted: in `client/Library/GameCLI/NextCapabilityBatch/acceptance/computer-use/node_modules`, old `@oai`/`@statsig` became `@oai-original-junction`/`@statsig-original-junction`; new junctions under the original names target the prepared runtime scopes. `task-junction-changes.json` records original path, original target, backup path, and new target. The original portable tree and R's other task directory were untouched. An earlier deletion command was rejected before execution by automatic approval review with only `blocked by policy`; the successful action preserved and moved the old links before creating replacements.

R should reset its node_repl session, register the runtime's absolute `node_modules` path with `js_add_node_module_dir`, and follow the skill's standard package-name initialization:

```javascript
if (!globalThis.sky) {
  const { sky } = await import("@oai/sky");
  globalThis.sky = sky;
}
```

No absolute-path Sky import, helper execution, implementation patch, stub dependency, or custom control protocol was used. B's resolve-only result does not prove node_repl import or Inspector visual inspection succeeded; R owns those actions and evidence. This tool work must not cause already passed Unity capability checks to be repeated without an affected-behavior reason.

R's first retry passed the scope dependency boundary and exposed two encoded filenames in client-core: `%24_StatsigGlobal.js` and `%24_StatsigGlobal.d.ts`, while the original implementation requires literal `./$_StatsigGlobal`. B created byte-identical literal filename aliases only in the prepared runtime, retained the encoded originals, and recorded both source/alias paths and hashes in `filename-aliases.json`. No other encoded filenames were found in the prepared tree. The JS alias SHA256 is `de8374b8008eb52f30d523e7c2a8a92884b473b207fa79eb1b9ef5a757ce530c`; the declaration alias SHA256 is `cb7e651ad4b1df5632e97e7a08011866fe705a83e6cc15183b3d5a3438da29ba`. A resolve-only scan then checked 372 literal dependencies without loading package code: all CommonJS requires and Sky ESM relative/scoped/node imports resolved. This regex-based scan has a limited static scope; its initial unfiltered result retained one false match inside a minified string in `static-resolution-unfiltered.json`, and the constrained actual dependency report is `static-resolution.json`.

R's final reset and standard import passed all missing-dependency errors, but node_repl rejected the trusted RPC entry with the exact message: `Trusted RPC package must resolve within a configured trusted module directory: @oai/sky/service`. Dependency preparation is complete; Computer Use initialization is not restored. R and B stopped at this tool trust boundary: no trusted-directory setting was modified and no custom RPC, helper execution, or bypass was attempted. Inspector visual inspection remains incomplete; R continues other permitted acceptance evidence separately. The runtime and all provenance/resolution/link/alias ledgers remain intact for diagnosis.
