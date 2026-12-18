# 本地证据索引

相对 miniwow。原始存档、完整日志与 MP4 留本机，不随交付复制。按编号前缀定位 JSON，文件夹时间为 UTC。

|client/Library/GameCLI/Continuous 下目录|核对项|
|---|---|
|MW051-Tool1/20261218-014217-8f1a682b|actions.jsonl 选择超时，failure、restoration|
|MW051-Tool2/20261218-014339-069ee143|006 Int64，016–019 制造、帧与账本，重启检查点|
|MW051-R1/20261218-014649-be9d4171|008 工具失败，017–027 单件，040–056 几何和取消，057–066 防具，073 恢复。before/after-110001.png、before/after-110011.png 和 geometry-*.png|
|MW051-R2/20261218-014957-c8d3dac9|purchase.png，016 购买，027 制造，029 帧，034–040 重启|

各目录下 unity.jsonl、actions.jsonl、native.jsonl、transactions.jsonl 为命令、受控输入与业务检查点。restoration.json、final-editor.json、final-console.json 核双镜像、退出与 Console。recordings-000001/clip-00000N/window-video 下 capture.mp4 和 video-timestamps.tsv 对应同片，上一层 sealed.json 和 manifest.json 核哈希、解码和来源。R1 片 1 单件、片 2 防具、片 3 重进，R2 片 1 购买和制造。逐片局部 PTS 见 REVIEW.md。

client/Library/GameCLI/MW051 下 compile.json、console.json、standards/{checks,code,architecture,editor,naming}.json、symbols.json 为检查结果。未改 Editor 文件中 OX007、OX018 两项历史错误保留。架构默认九个条件分支诊断，用 ../mainline-chapters-27-40/symbols.mjs 同一逻辑重定向到本单，普通、UNITY_EDITOR 和 DEVELOPMENT_BUILD 均零问题。round1/result.log、legacy.log、receipts.json、build.json 为隔离测试产物。工作目录 miniwow，python -X utf8 tools/forge-task-verification/audit.py 复算表。run.ps1 用独立输出标签，复用 ../equipment-system/isolated/task 的源码、Mono 和配置装载。live.py、purchase.py 为冻结当轮脚本，已用目录禁止再执行。观察器由 tools/manor-resource-system/build.py MW051A 生成，缓存标签 MW051ANew。
