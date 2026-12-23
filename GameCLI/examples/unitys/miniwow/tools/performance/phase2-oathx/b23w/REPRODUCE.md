# 复验、保护与回退

当前 F26 的完整回退和提交范围见 [Git 清单](final23/GIT.md)。下文命令、补丁与源码摘要对应 G6。

[现场保护](PROTECTION.md) · [改动前后摘要](sources.csv) · [测量索引](measurements.csv)

## 环境与证据

本批使用 pwsh 7、Python 3.13、pandas、numpy、psutil、Unity 2022.3.61f1、.NET SDK 10。运行目录是 examples/unitys/miniwow。脚本中的 D:/mwb23w、C:/MWB23w、D:/mwperf22/py、Unity 和 Bee 路径均是本机记录。其他机器先替换为独立路径，使用新的公司目录、空证据目录和当时的保护快照。禁止在正式工程复用克隆构建步骤。脚本拒绝已存在的构建或测试目录，重启场景只复用本批隔离库并先保留 previous。不要清理旧目录来绕过保护。

1. protect.py 保存两端开工输入，复核历史清单。clone.py、setup.py、AuditBuild.cs 和 build.ps1 只在副本准备发行 Player 及 Bee 参数。A1 是本批开工快照，对应上一阶段最终实现。没有连接在用 Editor，没有开启 Profiler。raw 中的构建清单指明源文件和实际程序集。隔离路径下的测试探针与产品源码分开。
2. widget_tests.py 和 widget_pages.py 编译两端真实框架代码做离线验证，结合 [独立运行复核](review-ui-config.md)。配置及 SQL 另见各自 README。
3. revision.py 依次构建 A6 V6 A2 A3 B6 W1 M6 M2，实际输出为 Y6 普通、YV 录像、Y2 资源、Y3 生命周期、YL 升级、YW 同步配置、YD 分配和 YN 同步配置分配。YW 与 Y6 使用相同 Widget 源码，编译路径和程序集哈希不同。YN 与 YD 也只在业务输入 GamePlugin 上有差异。TA 是原始版本的录像对照。T、Z 为补丁演进，Z 补上登录判空，Y 再改布阵一行空行。raw/T-base 和 raw/Z-base 为当时的补丁和工具。paired-builds.json 仅还原早期 pre、post、diag、after 队列的实际路由，实际身份以每轮 launch.json 为准。
4. 在本机设置 PYTHONPATH 包含上述 Python 库与本目录。串行运行 run.py 的 tag,mode,case,scenario 参数，先核对 safety.py 的当前双备份和检测结果。suite.py 和 supplement.py 记录分组、检查点和步骤。suite.py 对组间失败继续收集，验收要另查退出、异常、verified.json、动作及有效样本数。复算用 pairs.py、refs.py、check_service.py、reclaim.py。性能配对在看耗时前用脚本核对条件，普通和诊断分别统计。未配样本、触发异常的旧包和失败影像保留在隔离目录。
5. 长测由 long/build.py 在隔离副本重编选定方法，使用 Y6 产品变更和原始发行参数。long/record.py cal cross 与 long/record.py town town 依次运行。只有开关校准通过且二进制指纹未变才允许长测。long/analyze.py 解码，trend.py town 生成分钟和事务摘要。使用线程时间与 QPC 对齐。线程状态是离散样本，帧内主线程 CPU 受 Windows 计时粒度限制，等待标记不等于全部非 CPU 时间。
6. archive_runs.py 仅对已结束的实测目录归档。读取白名单日志、录像、二进制与时间序列，核对压缩内外 SHA-256。测量索引中的相对文件位于 raw/runs/标签.zip 内。原始数据库、偏好、检查点正文、SQL 输入等留在受保护的本机隔离目录。不要上传 raw 或本机目录。

## 独立回退

从两端各自 client 目录操作。先按 sources.csv 核对对应 candidate SHA-256，保留当前额外修改。以绝对路径指定本批 raw 下补丁。先执行 git apply --no-index --reverse --check，再在确认回退时去掉 --check。本批只验证，不执行回退。若有后续差异，按 opening 与 candidate 手工三方合并，禁止整树恢复。

|项|补丁和边界|复验|
|---|---|---|
|B1 产品|B1-project.patch 一起还原 Miniwow 的框架和依赖新 API 的产品调用|编译，验证登录、英雄、布阵、共享加载和清理。原引用增长风险会回来|
|B1 维护端|B1-maintenance.patch 仅涉及 development 的八个文件|两端同时撤销才保持策略一致，复查各端差异|
|B3|B3-project.patch 仅还原 GamePlugin|恢复同步加载，重跑首次启动与重启，约 1.8 秒阻塞可能复现|
|B2、B4|没有生产补丁|不运行隔离原型即可。无需改包版本或恢复数据库|

delta.py 已验证本机反向补丁。丢失本机补丁时，可按清单从本次提交前的工作快照重建。开工现场含未提交修改，不能直接用 HEAD 代替。

## Git 范围

- 应提交 sources.csv 所列 25 个源码文件的本批差异、audit22 中 README、PHASE-2-FRAMEWORK、STATUS-16 的增量、本批可维护脚本和探针源码、场景表、验证规则、文档与精简摘要。先按开工快照分离用户原有差异。不要批量暂存工作区。
- raw、编译输出、原始日志、录像、截图、二进制时间序列、大型诊断上下文、备份、注册表、个人偏好、机器路径快照及任何数据库均不提交。原始资料和审批所需的本地回退补丁由本机单独保留。没有提交或推送。

补录的 rapidY 和 rapidA 分别用 FY、FA。使用 player.build 的 dense=True 选项，复用摄取 Player 后缓冲的代码。从第 4 秒至第 58 步前连续采样，每个实际渲染帧一张，编码名义速率 60，按 pts.tsv 和动作日志复算游戏时序。两版分别为 4,778、4,979 个连续游戏帧。截屏和编码干扰帧时，均只作功能与画面证据。重登后两轮第 56 步 Home 均通过。

最后执行 preview.py 生成 G6 和 FG，run.py 参数为 rapidG,FG,chapter-113,rapid。G6 只改首次绑定可见性，未运行新一轮长测。protect.py end 及 safety.py confirmed 作为 verify_delivery.py 的最后输入，raw/Y-base 保留原始 Y6 补丁。对 G6 回退使用 raw 根目录补丁。
