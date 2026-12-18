# 本机证据定位

R3 见 [音效说明](AUDIO.md)、[追加会话](audio-sessions.csv)、[原片 PTS](audio-pts.csv) 和 [复算脚本](audio_evidence.py)。以下记录 R1、R2。

产品根下 client/Library/GameCLI 为本机证据根，原片、CLI 原件及私有测试档均在忽略目录。索引不包含账号、原始档或凭据。

|位置|核对内容|
|---|---|
|MW073/check.txt、list.txt、ready.txt、三位编号.json|执行前数据库检查、列表、依赖及 17 张工单回读，073.json 保留原始 planned 状态。|
|MW073/drift.json、reading.txt|源码漂移报告与文档定位摘录。摘录不作为完整源码评审证明。|
|MW073/room-source.json、bounds.json、bindings.json、ratios.json、timeline.json、auxiliary.json|原场景节点、Spine 测量、模型、预览、施法目录、辅助资源。正式引用见 [scenes](scenes.csv)、[resources](resources.csv)、[monsters](monsters.csv)、[skills](skills.csv)。|
|MW073/plan.json、apply.json、native-scales.json、dependencies.json、sample.json|原生 Editor 请求结果。23 个房间各两次 PrefabUtility 加载卸载，637 条动画按 60 步采样，见 [动画清单](animations.csv)。没有从此推出实际出手、音频、镜头或 GPU 表现。|
|MW073/FightModel1ib95fyw、ExploreRandomEventbwl57vx5|工作簿副本、原生 ExcelService 逐值 dry-run、set 与回读。heights.log、events.log 记录文件更新前后 SHA256。export1.log 为高度，export2.log 为旧门禁拒绝，export3.log 为修正后最终导出。|
|MW073/compile4.json、console4.json、style.json、naming.json、architecture.json、symbols.json|编译等待、控制台、正式代码与架构分析和三组符号复核。all.json 是早期未排除生成代码的探索性分析，不作为正式口径。|
|Continuous/MW073Pre、MW073R1、MW073R2|见 [会话](sessions.csv) 的完整相对目录和输入哈希。source.json 锁定真实检查点与观察器。actions.jsonl、native.jsonl、unity.jsonl、transactions.jsonl 对应操作、指针、CLI 与检查点父链。最终状态在 restoration.json、final-editor.json、final-console.json。|

[原片索引](clips.csv) 含 MP4 与 video-timestamps.tsv 的 SHA256、录制像素、逻辑分辨率和帧数。[节点索引](pts.csv) 来自 recordings-000001/video-index.json 的业务区间，秒数为片内 PTS，包含窗口余量，不代表命中首帧。封片凭证在每片目录 sealed.json。start_capture / finish_capture 沿用项目既有窗口录制。复算运行 python -B -X utf8 tools/random-dungeon-resource-rollout/evidence.py。静态 CSV 中 runtime 一列表示静态工具不提供实战结论，交叉阅读本索引和 [独立评审](REVIEW.md)。

R1 原始测试脚本留在 MW073/R1-candidate.py。按各轮 JSON 指定的文件集逐项重算 SHA256。冻结后补充的审片、证据索引和说明不属于候选输入。
