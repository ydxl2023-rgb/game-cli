# S0 基线

2026-12-04；M 主集成、A 英雄/阵容、B 装备/战斗、R 独立验收。目标是明确指定的独立 Miniwow 工程，不是 UI Studio 发起的同步任务。

- Unity：`D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client`。
- 身份：projectId `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`；unityProjectId `83c29c9f-21c1-4597-9691-6707ca146fa7`。桥接实际项目路径一致，Editor PID 21132，初始停止。
- Git 基线：`a207dc2c`，无本批提交、推送或发布授权。
- 已有修改：`tools/chapter-one-closeout/session.py`，`tools/development-tasks/{CHAPTER-CAPABILITY-PLAN,PARALLEL-PLAN,README}.md`；已有未跟踪 NEXT-BATTLE 四文档与 `tools/editor-background/`。保留原状。
- 原始差异、未跟踪文件副本、4919 项 Assets/Packages/ProjectSettings/config 文件哈希：`client/Library/GameCLI/MultiPartyBattle/s0-baseline/`。manifest SHA256 `09a5a55bbaa95445c5560f0cb08aca614873611e36ba09f2ab98829be344bc65`。该范围不冒称全仓库或全部框架源码审核。
- 用户原生存档：上述目录 `protection.json` 指向原生双备份，SHA256 `4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`。每次测试继承既有保护事务，完成后再核对本次 S0 保护。
- 当前数据库：已实际运行 `--check`、四工单 `--get`、`--ready`。63 项，missing/changed/dangling 全空。059/062/060 planned 且 ready；063 planned，依赖 059+062。060 依赖仍仅 MW-025。R 的原始查询输出在 `client/Library/GameCLI/MultiPartyBattle/acceptance/s0/`。
- development 漂移：本次实际运行 `index_sources.py`，结果 stale，索引共559文件；未刷新基线。按实际所用方法复核，不将索引等同全源码审查。
- 开发隔离区：A `D:/sv_client/miniwow-mw-a/GameCLI/examples/unitys/miniwow`，B `D:/sv_client/miniwow-mw-b/GameCLI/examples/unitys/miniwow`；均 detached 同一基线，不提交临时 commit；忽略的原作研究资料只读主目录。

## 原片环境短预检

运行既有 `tools/editor-background/verify.py`，使用已付费待播60112真实历史检查点（专项环境检查，不代表新档自然首章）。原始证据：`client/Library/GameCLI/EditorBackground/20261204-103140-verify/`。

通过：VideoStartupGuard 自动激活约0.129653秒后恢复原窗口；真实后台帧18→32→47→62→76→91→106→121→136→150→165；影片自然结束，60112已领、进入60113、没有重复扣费，Console0，原档已恢复，Editor停止。没有调用影片Play/Seek或伪造完成。

## 尚未通过的门槛

尚未冻结S1，尚无本批独立业务用例通过。招募后续池/重复转换和装备战斗换算需核对原方法与既有本地规则，缺乏服务器公式不能冒称一致。MW-058、027/028/029整章集成不在本批实施范围。
