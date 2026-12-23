# F26 提交范围与回退

> 以下保留验收时的工作树状态。验收后已按授权在本地分组提交。Bundle 为 a2ad412c6，埋点为 c320b8666，类型名缓存为 fde489c84，Widget 与业务适配为 e2ee23219，配置加载为 79bd4f04f。未推送。 本次补交包括 audit22/widget-test 和 longframe22 复验依赖，保留本地的明细见各批次 .gitignore。git-files.csv 记录 F26 范围内提交前文件的工作树字节摘要，受换行转换影响。历史测试脚本末尾空行等格式整理前的副本在 raw/pre-submit-format.zip。

开工与收尾 HEAD 均为 e9e442fc9397fc50db72ae8515766b76b4a5ee0a。本批未暂存、提交或推送。工作树原有大量修改，清单只用于核对范围，不能按整个目录暂存。

## 建议纳入

[逐文件 Git 清单](git-files.csv) 使用 GameCLI 目录相对路径和现有文件 SHA-256。清单不列自身，提交时另含这份清单。运行 [delivery.py](delivery.py) 可在保留开工镜像与隔离构建的本机重新生成。复核清单新增项后再使用。

|类别|范围|
|---|---|
|B1|Miniwow 框架 8 个、业务调用 8 个，development 框架 8 个。产品调用依赖新 API，按功能组一起审。|
|B3|仅 Miniwow 的 Assets/Scripts/GamePlugin.cs，单独评审。|
|progress|audit22 中的 README、PHASE-2-FRAMEWORK 和 STATUS-16。已有未跟踪历史内容，提交前单独核对其归属。|
|tool、report、summary|本批工具、测试、场景、忽略规则、报告和精简结果。SQL 重放代码只在工具目录。三组构建的路径与摘要见[相对路径清单](../sql/build-hashes.csv)。|

源码按 [开工与逐版摘要](sources-F26.csv) 分离。opening 为开工工作树，F26 为现有源码，build_input 仅用于 Miniwow，维护端独立编译。开工状态中有 4 个重叠文件，分别为 Miniwow 和 development 的 UILoader.cs、UIResourceManager.cs。两端都应比对上级目录的 raw/mirror 中的开工版本与当前文件。可按下方 B1 补丁复核此次增量，单独审查 HEAD 到开工版本的先前修改。其余 21 个源码文件未出现在开工变更列表中。

既有 audit22/widget-test 的 Program.cs 与 widget-test.csproj 是离线用例依赖，当前未跟踪。复现时需保留或单独评审这些输入。既有 audit22/core、longframe22、第一阶段及原型资料继续按各自来源管理，不自动并入本批。工具沿用本机隔离路径，换机复现见[环境说明](../REPRODUCE.md)。

## 本机保留

- b23w、trim23、final23 的 raw，含开工镜像、补丁、核对输出和运行压缩包。保留原件及哈希索引。
- SQL 三份带机器绝对路径的 build 清单和 extra-jobs.txt，长测 context.csv 与本机保护快照，缓存、日志、图片、视频、二进制采样、压缩包、注册表、个人偏好及所有数据库。
- D:/mwb23w 与 C:/MWB23w 下的隔离工程、程序集、数据库、录像及备份均在 Git 范围外。不得为提交清理原始证据。

## 从 F26 直接回退

[delivery.py](delivery.py) 对下面三份补丁均执行了 git apply --no-index --reverse --check。只校验可应用性，未真正回退或测试回退后的运行状态。补丁均在本目录 raw，直接对应 F26 与开工快照。使用本组时无需再叠加 R24、G6 的补丁。

|本地补丁|运行目录|回退后复验|
|---|---|---|
|B1-project.patch|miniwow/client|编译、启动、英雄和布阵开关、共享及取消。原引用增长风险会回来。|
|B1-maintenance.patch|development/client|编译 Widget 及扩展，核对双端策略和原显示差异。|
|B3-project.patch|miniwow/client|首次启动和重启检查表完整性，同步解析长帧可能恢复。|

如另行决定执行回退，先核对当前摘要、保存新增修改并再次反向检查。仅在校验通过且确认回退范围后去掉 --check，回退后比对 opening。只撤 F26 时使用本目录 raw/project.patch 和 raw/maintenance.patch，会恢复 R24 取消时遗失引用的缺陷。B2、B4 无正式补丁，无需恢复存档。
