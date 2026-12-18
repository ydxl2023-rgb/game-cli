# 证据定位

本机根为产品 client/Library/GameCLI。目录受项目忽略规则保护。仅交付脱敏索引，账号、完整命名空间、实际偏好文件和原片不随文档发布。

|相对目录|如何复核|
|---|---|
|DFIX|drift.json 原始漂移报告。check.json、list.json、ready.json、MW-*.json 为 14 条实时定义与依赖、证据，未写库。apply.log 为 Excel 服务摘要。export.log 记录旧关上界失败，export2.log 成功，export3.log 为地区文案修复。|
|FixedBattles|bindings.json、bounds.json、effects-source.json、effects-imports.json、shader-audit.json，chapter-plan.json 和 CommonText*、BattleEntry*、FightTables* 子目录保留原生计划、校验、回读。DFIX 下 fixed-battles-plan.json 和 fixed-battles-apply.json 为最终比例回读。animation-events.json、verify-assets.log、reproduce-assets.log 对应原始动作、依赖和复现。|
|DFIX|compile*.json、console*.json、ui-*.json 对应不同集成节点。metadata-conflict.json 为首个 UI 生成尝试的同名节点冲突，boss-items-plan.json、boss-items-apply.json 为新列表原生预制和元数据。check-*-all.json、check-*-architecture.json、symbols*.json 为正式命令和按条件编译复核。review-*.txt 为独立复核。|
|Continuous/DFIX-轮次/会话|source.json 锁输入与观察程序集。actions.jsonl、native.jsonl、unity.jsonl、waits.jsonl 为 UI 射线、原操作、CLI、等待。*-boss-list、*-gather、*-playing、*-fixed-settlement 为列表、集结、场景和结算。transactions.jsonl 的 parent 与 sha256 按时间链接 checkpoints。visible 发生在点返回之前，settled 为已回城。|
|同会话 recordings-000001|timeline.jsonl 记录事件。每片 clip-00000N 下的 window-video/capture.mp4、video-timestamps.tsv、clock.json、validation.json、ffmpeg.log、sealed.json（片目录）用于逐帧对照。独立审片见 [MEDIA](MEDIA.md)。|
|同会话 restoration.json|exactTyped、exactNamespace、backupActive、recordingPids、editor、errors 与 final-editor.json、final-console.json 交叉核验。测试原档、保护路径与派生偏好仅留本机。|

[会话](sessions.csv) 记录输入哈希、耗时、恢复凭据摘要。[原片](clips.csv) 列片号、PTS 索引哈希、画面尺寸和封片状态。[逐战](results.csv) 每行一场，钱包依次为 70047、70008、83101。时间字段为片号 / 零基帧 / 秒，对齐 CLI 记录时间的最近实际 PTS，不等同于动画首帧。[逐路](lanes.csv) 的 waves 为冻结战报实际遭遇，monsterCasts 为敌方原身份与播放 ID，不从资源存在推断出手。

R1 第三片 ffmpeg 正常退出，但原 showinfo 第 288→289 个零基采样从 12.014069 秒回退到 10.721699 秒。原片完整解码 4334 帧，4364 个源采样。保留原文件，按 MW056 历史方式单独生成 recovered.json 和原片 PTS。源第 320 项起与视频第 290 帧起逐值相等。10.7～12.1 秒不签时序，整片不签无断点连续性。未调整系统时间、伪造帧或更换 start_capture / finish_capture。

在产品根执行 python -B -X utf8 tools/fixed-battle-expansion/area06-106009-106016/index_sessions.py 可重算上述四份运行索引。共 5 次会话、18 片、14 场已结算、42 路，包含工具预检和 R1，不能累加当成正式首通。只取 R2 的 8 行计算首通，R3 两行单列复战。DFIX/ReviewPreview-R3.txt、review-replay-R3.txt、review-consumers-R3.txt、check3.log、symbols3.log 分别对应实际程序集预览、复战收据、消费者、规范检查及条件分支。R3 的 boss-*.png 与 preview-*.png 位于会话根。
