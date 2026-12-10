# MW-065 独立验收准备

2026-12-09，R `/root/hospital_acceptance_r`。本文件记录最初验收准备，**不是验收通过**。R 不参与产品实现，不改产品代码、Excel、原生资源或迁移；缺陷返回主 Agent。最初准备阶段没有调用Unity；此后各次获租约实跑及归还见具体run报告和矩阵。当前candidate02真实多档图加载缺陷R02已精确恢复并交还Unity，等待开发冻结新候选。

## 依据与边界

已读用户完整附件、根/产品 AGENTS、Miniwow 项目技能、共享 development-rules、Oathx 索引、development README/SYSTEMS/FRAMEWORK/CONFIGURATION/AUTHOR-STYLE、医院计划全文及第5节、workflow、路线接续、旅店 DELIVERY/RECOVERY-CONTRACT/FINAL03 签字、Home 职责迁移、医院/商店历史记录、成长及其 NEXT-INPUTS、购装和税金交付，以及 analyze-video。医院专属 `skills/oathx/system/hospital/acceptance/SKILL.md` 补齐后已全文读并按其验收；旧旅店技能只用于核已交付依赖，不能代签医院。

独立数据库读取时 MW-065 为 planned（定义 SHA `5430f333aeea1173d0d52aefefef82d4a159096ac7fdfcf48a14fa3f27c3f066`）、MW-019 为 review、MW-020 为 in_progress；check 为65项，missing/changed/dangling 均空。它是查询时快照，不替代后续状态。源码漂移为 stale559，未运行 `--write`，不声称全源码逐行复核。

MW-065 必须按 [MATRIX-R](MATRIX-R.md) 全项满足后才建议 done。旧019按生产自身定义、旧020按60104及60105/AdventureEventTimes(4)自身定义另签；不批量变状态。医院签收不表示完整探索、狩猎伤害/死亡、墓地、地区解锁或章节铺量完成。

## 现有工具与执行路径

- 正式 CLI 文件存在：`client/Library/UnityCLI/UnityCLI.exe`。已读工程包内 `client/LocalPackages/com.oathx.unitycli/unity-cli/SKILL.md` 及命令参考；候选移交时先实际 `ping`/支持路由/`run status`，文件存在不冒称 bridge 可用。
- 保护及回放机制复用 `tools/inn-system/acceptance/protect_current_user.py`、`tools/growth-capability-batch/acceptance/run_growth.py` → `tools/equipment-purchase/acceptance/run_current_chain.py` → `tools/dungeon-tax-batch/acceptance/run_natural.py`。旧脚本包含旧系统名、对象名和输出目录，调用前逐项核当前候选，不能直接将旧脚本当医院测试。R 只在 acceptance 目录增加本次薄适配，不另造录屏/事务/恢复框架。
- 实际指针优先现有 `GrowthReviewObserver`/`EquipmentPurchaseReviewObserver` 的 Canvas camera + 顶层 GraphicRaycast + 同帧 pointer 前后快照。不得改 VM 值代替按钮，不能连续盲重试业务请求。新医院列表按稳定药品/英雄 ID 匹配展示记录。
- 现有 `MiniwowBattleVisualCapture.Begin/End/Ready` 使用 Game View `ScreenCapture.CaptureScreenshotIntoRenderTexture`，缩至720宽，原始 `frames.tsv` 保存 realtime/frame/uiTime；可沿其已验证帧源，不要求用户保持前台。现有 `tools/home-structure/encode_video.py` 可按TSV编码；视频尺寸/时间精度明确记录，不冒称原生1080或以容器时长替代原始帧时钟。
- `.codex/skills/analyze-video/bin/ffmpeg.exe` 与 ffprobe 均存在。每段先按技能 quick/ui-motion `scan`，同批读聚合图及时间索引，再对疑点 `inspect`；只在明确证据缺口时取完整帧。不先逐帧导出整片。
- 原始CLI、状态、检查点、用户档、录像、聚合图及 observer DLL/PDB/RSP 放 `client/Library/GameCLI/HospitalSystem/acceptance/`；正式报告留 tools 下索引和哈希，不冒称 Library 已随Git交付。

## 冻结与独占门禁

主 Agent 移交当前候选 manifest（源码/Excel/正式导出/资源/metadata/包及必要工具哈希）、差异、真实入口、接口与迁移契约、自测原件、Unity 编译与 Console、合法输入和已知缺口后，R 重算候选清单。正式实跑必须独占同一 Unity，暂停导入/导表/资产生成/编译/开发Play。边界 observer 在 Library 离线编译，记录自身源码及目标程序集引用哈希，禁止用旧 DLL 推定兼容新候选。

每次开跑/换档/重启短检：目标工程与配置身份、manifest零漂移、实际实体输入与声明相同、页面/动画确实走帧、视口与后台设置有效、正常入口就绪、目标控件拥有最上层射线。工具无效输入、环境不走帧和产品失败分开记录。只有成功执行且满足判据的用例可改为 passed。

## 当前原档保护与精确恢复

1. 本轮首次运行前重新检查是否正在Play；如存在活会话先捕获live typed及完整native namespace，再正常Return让系统停用/持久化，不能粗Stop丢内存进度。保护源必须是**那一时刻最新用户档**，与自然检查点/夹具另目录。
2. 现场保存 Company=GameCLI/Product=Miniwow 对应全部注册表项名称、类型、原值，包括非业务key；typed三项同时捕获，保留两份独立副本、原始字节hash与规范化值hash、时间/SID/工程身份。两份逐字节相等；再次读native确认稳定。旧固定三key工具单独不足以保护完整namespace。
3. 每次测试前要求现场native仍与本轮保护一致；若用户有新进度立即重新保护，不用早先保护覆盖。运行器自身临时backup不是最终用户恢复源。
4. 结束先正常Return→业务全部停用/持久化→停止录像→恢复本轮typed及所有native原项→Save→Stop；停止后逐项核名称/类型/值与typed解码一致、双副本hash一致、activeBackup=false、Stopped/unpaused/无transition。测试新增key须按完整namespace范围移除，不能留夹具缓存。
5. 出错也保留失败Console/输入/候选/状态，按现有unstaged cleanup恢复。恢复后只做只读最终检查，不再Play改用户档。

## 合法输入与证据界限

最终候选分别保留主英雄首章真实医院修复/购买草药/制作/治疗→60105实际探索，以及真实拥有的非主英雄最小伤员→回城/等候/到院本人付费/恢复出院→再次探索。后者只允许健康及必要初始化的声明改动；本人钱包、库存、归属、地区、任务、收据和随机种子原样。高等级未来药材/容量/日期边界可以声明输入验消费者，不能称自然取得。

成长 NEXT-INPUTS 的医院2级自然药品检查点是候选合法来源之一，仍须核文件hash及药材/货币/归属来源。不得给英雄赠币、玩家代付、补药材或挑seed。三患者+第四等待要求真实身份、名额和服务行为，声明伤员不豁免药材制作/本人钱包验证。

缺陷集中登记，附候选、输入/操作/预期/实际、钱包/库存/健康/收入/服务ID/deadline/收据与录像区间，退开发。修复冻结新候选后按实际影响复验；有效旧证据有精确差异依据才复用，不拼不同版本的局部成功。功能、原过程/UI动态、代码规范分别签字，未验证项保持未验证。
