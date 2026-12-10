# Windows Editor 原视频后台启动处理

2026-12-04。对象为当前Miniwow工程的Unity 2022.3.61f1、Windows/DX11 Editor。原视频和游戏播放/付费/完成逻辑未修改。

## 实测结论

- 项目文件中`Run In Background`为关闭，但既有`MiniwowHomeProbe.SetResolution`已将当前运行的`Application.runInBackground`设为true。后台重现时游戏时钟仍走，`UIRecruit`原生视频却paused、frame0；不能只勾一个开关就声称问题解决。
- 按Unity 2022.3源码设置`Preferences > General > Interaction Mode > No Throttling`，后台视频仍不推进；测试后恢复了原偏好，没有留下全局高CPU设置。
- 原生前台/后台对照确认：后台初始化可暂停在首帧；自动激活Unity后真实解码开始，再切回原窗口，视频继续在后台推进并自然完成。实际系统前台和`InternalEditorUtility.isApplicationActive`均作过对照，不以`Application.isFocused`代替。
- 正式工具回归通过：一次自动激活约0.200秒后恢复原窗口，后台帧19→35→50→65→81→96及157→172；原影片自然结束，60112实际Claimed并到60113，未重复扣83010。用户原档恢复一致，Console0，Editor回到停止状态。

本结果是当前Editor环境的已验证处理，不声称修改了Unity原生解码器，也不外推Android/其他Unity版本的后台政策。用户无需手动切前台或一直守着Unity。

## 自动处理如何工作

`video_startup.py`接入现有`tools/chapter-one-closeout/session.py`，后续复用该Session的首章/第二章及派生验收工具自动获得能力：

1. 原有业务状态观察发现已付费待播放的哨子影片时读取实际`ObserveMovies`；直接读取`ObserveMovies`的调用也走同一入口。
2. 只处理已知`UIRecruit`原片的启动阶段（活动、启用、有原clip、暂停或播放中且时间不超过1秒），且Editor实际不在系统前台。它也可对尚未卡住的启动阶段提前完成一次激活，防止偶发原生暂停。
3. 通过UnityCLI ping返回的项目Editor进程ID定位唯一可见主窗口；短暂激活，读取真实VideoPlayer帧，确认playing、frame>0、time>0即恢复原窗口。每个播放器实例只尝试一次，不周期性抢焦点。
4. 已经超过启动阶段的影片、用户主动暂停Editor、其他播放器和前台Editor均不触发。若用户在短暂期间切到别的窗口，保留该窗口，不再把焦点拉回。
5. 自动激活或解码恢复失败时在数秒内给出具体环境错误并保留原始记录，不继续空等180秒。记录文件为当前Session证据目录中的`video-startup-guard.jsonl`。

实现仅使用Windows窗口切换和只读原生播放器观察，不调用VideoPlayer.Play/Seek，不发送影片完成事件，不隐藏跳过，不修改任务、资源或付费状态。回归夹具的安装和用户备份/恢复继续由原有保护事务负责。原先computer-use的`@oai/sky`在本机仍无法加载，本次窗口处理使用已实际验证的Windows系统接口，不再依赖用户手动配合。

## 开发开始前验证

S0需要覆盖这段视频时，先使用一份来源可追溯、已付费待播放60112的隔离检查点进行短验证，不必重跑完整首章。命令在miniwow根目录执行：

```powershell
python tools/editor-background/verify.py --fixture <已付费待播检查点的绝对路径>
```

本机本次使用`tools/chapter-two/acceptance/fresh-05-skip-confirm/fixture-preferences-before-restore.json`。它是本地忽略的历史真实付费检查点，不随Git提供，不可据此宣称新档自然首章验收通过。其他机器须取得有效检查点，不能用编造业务数据冒充原流程证据。

工具先捕获当前用户原生备份，再进Play、安装检查点、走真实页面播放。验证自动窗口恢复、至少三次后台帧推进、自然完成、任务收据和未重复扣费；finally恢复当前用户并核对原生哈希。结果写到`client/Library/GameCLI/EditorBackground/<时间>-verify/`，失败也保留证据。

新工具若不继承现有Session，须复用`VideoStartupGuard.observe(session, actualMovieSummary)`及其所需的`cli`、`output`接口，或统一使用Session。不能只复制旧的等待循环然后再次要求用户切前台。验收报告须注明发生过工具层的短暂自动激活，不能写成“从初始化到结束始终后台”。

精简结果见[verification-summary.json](verification-summary.json)；原始诊断与存档留在Library且不提交。后续多人编队/101002计划的S0使用此项作为环境预检，业务33项仍按原计划独立验收。

## Game View区域录屏

FFmpeg窗口区域录制的实测命令和窗口布局变化后的重新定位方法，统一见[开发流程第6节](../development-tasks/DEVELOPMENT-WORKFLOW.md)。不要固定复用历史坐标。固定分辨率必须贴合实际游戏画面、不留两侧灰边；动态尺寸切换允许留边以保证完整画面。录制方法不改变已通过证据的复用规则。

### 共享验收入口已接入（2026-12-10）

`tools/chapter-one-closeout/acceptance/run_battle.py` 的 `begin_recording` / `end_recording` 默认复用本目录 `window_recording.py`，由既有 PartySession 及后续医院、成长、区域探索等派生运行器继承。已启动的 Python 进程继续使用它加载的源码版本；新启动才使用本次接入，不打断正在运行的验收。

只录游戏区。通过 UnityCLI ping 的实际 Editor PID 定位唯一主窗口及其可见 `UnityEditor.GameView` 子窗口，再调用现有Editor辅助类的只读 `MiniwowHomeProbe.GameViewGeometry`，读取Unity实际 `targetInParent`、`viewInParent`、渲染尺寸与 `pixelsPerPoint`，映射到原生客户区，传给 gdigrab 的 HWND/客户区偏移输入。不再按固定22+24像素估计目标，也不加8像素侧边余量。定位不读取画面颜色或截图辨认内容；纯黑、暗色、灰度页面及淡入淡出都能开始录制。无可见停靠Game View、目标已被手工放大裁切等几何异常明确报错，不回退整窗、桌面或旧JPG。浮动Game View、其它Unity版本/DPI尚无运行验证。允许采集黑屏不代表全黑录像可以充当业务通过证据，审片判据仍按开发流程执行。

24fps目标采集、CRF18、不缩放游戏像素，奇数边长只pad为偶数。窗口显示尺寸不等于原生1080逻辑分辨率。原始gdigrab采集PTS写入 `capture-timestamps.tsv`，解码后的PTS写入 `video-timestamps.tsv`；保留输入墙钟原点、请求停止与实际结束时刻，不把不匀速样本按固定24fps重排。完整解码、时间戳与帧数核对通过后才写闭合manifest，`acceptanceStatus=not-evaluated`。不生成普通JPG或源帧ZIP，不自动删除任何旧资料。

监视器不再因主窗口客户区尺寸变化直接停录：同一主窗口内，原游戏采集范围仍在客户区内，且Game View面板位置、尺寸和DPI保持有效时继续；只更换Game View原生子窗口句柄也不改变采集坐标。首次异常记录后，约0.2秒再次复核；连续两次无法确认原采集范围有效，才结束当前段。目标主窗口句柄变化、采集范围越界、持续最小化、Game View视口或DPI变化均需停段并重新定位，本轮不自动续录。此机制不保证最小化后仍渲染。

每段保留 `geometry-events.jsonl`，只在变化或异常时记录时间、原因及前后主窗口/面板矩形、句柄、DPI和固定采集范围，不逐帧写日志。瞬时异常后恢复时继续录制，并在capture、摘要和审片索引中传递 `geometryReviewRequired=true`：对应不确定时间段必须审片，不自动宣称其画面有效。确认停段的两次观察还写入 `capture.json` 的 `geometryFailure`。旧失败批次未保存的变化后状态不能靠本轮修复补造，历史原件保持原样。

最小修复的隔离验证在 `client/Library/GameCLI/WindowRecording/geometry-minimal-fix-20261210-01/verification.json`：16项通过，包含10项真实监视循环的状态注入检查，以及真实原生窗口扩大、游戏子窗口不变时FFmpeg继续录制和范围越界时复核停段；解码、PTS、黑屏/灰度及遮挡检查继续通过。只操作隔离原生测试窗口，未进入Unity Play或重跑MW-066业务验收。

### 固定尺寸无灰边与动态尺寸切换

默认 `start_capture(cli, folder)`、`record_command(cli, output, label)` 和共享 `begin_recording(label)` 按开录时的实际游戏矩形贴边，适用于一段内分辨率不变的录制。只补齐编码必需的偶数边长，右侧/底部最多1像素黑色pad，不是Game View灰色区域。读取实时矩形沿用UnityCLI的Play Mode调用约束；不能在停止状态猜测游戏矩形来代替实际游戏验证。被动工具检查遇到停止状态跳过Unity实录，原生窗口夹具照常验证，不自动进入Play。

用例明确在单段内做尺寸往返时，统一传入 `resolution_changes=True`（上述三个入口及 `start_detached_capture` 均支持）。该段按9:16最宽竖屏画布保留完整游戏，切到长屏时允许两侧灰边；即使从2400开录再切1920也不会沿用窄裁剪。不是每段默认放宽，也不要求因逻辑尺寸切换拆段。静态采集的分辨率若将改变，调用方应在开录时声明，不把切换用例当作固定尺寸录制。

`MiniwowHomeProbe.SetResolution` 已从直接写 `selectedSizeIndex` 改为Unity正常的 `SizeSelectionCallback`，沿用Unity刷新缩放与目标尺寸的机制，解决原先长屏上下裁剪。只读矩形观察与尺寸切换修复均不修改游戏业务。机制参考：[Unity GameView源码](https://github.com/Unity-Technologies/UnityCsReference/blob/2022.3/Editor/Mono/GameView/GameView.cs)，实际2022.3.61f1运行已核对。

本轮固定尺寸实录在 `client/Library/GameCLI/WindowRecording/20261210-152233-fixed-edges`：1920、2400、返回1920三段后台实录完成，完整解码与逐帧PTS核对通过，原档恢复一致、Console零错误。2400固定长屏实录为299×665游戏矩形，未见两侧灰带；动态2400→1920→2400→1920使用显式切换选项另录，允许灰边并保留完整上下。边缘细查另发现首轮1920右侧多取1列灰像素，已修正为分别取整原点与尺寸，首轮短屏不作为最终贴边通过证据。

取整修复后的实际短屏复核在 `20261210-152907-passive-edge-rounding`，被动录制当前正在运行的1920游戏，不操作Play或用户存档。该时窗口布局已由当前使用者改变，工具重新读取实际矩形得到470×836，未复用旧坐标。两侧边缘不存在连续灰色栏（抽样灰色像素占比0.24%/0%，用于此次已知画面的事后检查，不用于定位），91帧完整解码、PTS误差0；`analysis`有聚合图和时间索引。隔离黑屏/灰度夹具5项与跨进程/编码适配4项分别在 `20261210-152324-verification`、`20261210-152436-verification` 通过。历史灰边及失败样片保留原样。

共享 `encode_recording.py` 识别 `captureKind=window-video` 后校验源哈希并完整解码，在同盘建立 `review.mp4` 硬链接：不再次编码、不vflip、不复制视频数据。旧JPG manifest仍走原编码路径。医院/商品对齐的TSV编码适配入口也已识别这种新类型；历史冻结脚本与索引保持原样。若确有原像素/Unity帧时钟测量需求，在该次运行进程显式设置 `MINIWOW_RECORDING_BACKEND=jpg`，不能把旧JPG专用工具直接套在视频manifest上。

工具验证入口（不操作Unity业务、Play或用户存档）：

```powershell
python -B tools/editor-background/verify_window_recording.py
```

首次接入验证位于 `client/Library/GameCLI/WindowRecording/20261210-140912-verification/verification.json`：5项通过，覆盖隔离GDI动画遮挡/两档竖屏、窗口尺寸变化、实际Unity静态页面、完整解码、PTS、硬链接和无JPG序列；旧39帧JPG编码复现及伪造哈希拒绝也有保留记录。该版本漏测黑屏定位，用户随后指出其像素判据会拒绝正常黑屏，现已删除该内容判据，首次记录不作为修复版黑屏通过的证据。早先全Editor范围样片及失败轮仅作调试记录，不是只录游戏区验证的依据。

黑屏修复回归位于 `client/Library/GameCLI/WindowRecording/20261210-142120-verification/verification.json`：6项通过。在真实原生子窗口夹具中，GameView内容完全黑屏时调用正式定位方法成功并开录，随后灰度渐变不改变定位结果；绿色工具栏和品红外围面板没有混入视频。原有遮挡/两档竖屏、尺寸变化、解码/PTS、硬链接及无整窗回退检查通过。实际Unity只做被动录制，范围仍为客户区内 `[810,76,389,661]`，输出390×662，与首次游戏区裁剪相同，采集与解码逐帧PTS误差0，无JPG序列；Play前后均false。`black-analysis` / `unity-analysis` 保存两段scan聚合图与时间索引，已目视核对。此黑屏/渐变用例为隔离原生窗口夹具，不冒充修改实际Unity画面、GPU动态战斗或业务验收。

### 专项与分命令入口统一

9个非冻结录制入口统一复用本目录的 `start_capture` / `finish_capture` 或 `record_command`，不再直接默认调用JPG采集器：

- `tools/home-structure/review.py`、`tools/battle-structure/review.py`、`tools/naming-cleanup/review.py` 的 `record <label>` / `record-end`。开始命令派生本次录制专用的隐藏Python进程，命令返回后继续直录；结束命令通过本次目录旁的停止标记请求正常封装、解码及PTS校验。它不是常驻服务或定时清理任务，沿用240秒录制上限。先结束前一段再开始下一段；重复结束直接返回原manifest。
- `tools/first-battle/fidelity/` 下 `presentation-source/run_health.py`、`room-flow-source/run_boundaries.py`、`speed-author-source/run_speed.py`、`battle-text-source/run_boundaries.py`、`actor-layout-source/run_entrance.py`、`actor-layout-source/run_birth_boundary.py`。只调整录制/停止、媒体摘要及新批次目录；业务操作、原生截图、状态观察、存档恢复和保护检查沿用原代码。新批次加时间后缀，避免覆盖已有证据。它们仍是各自原机制范围的专项工具，后端统一不代表其历史测试输入适用于当前候选，本轮未执行这些业务流程。

新摘要标明 `captureKind=window-video`、`frameCountKind=encoded-video`、实际视频尺寸/时长/哈希及源manifest，不再写原帧ZIP哈希或把显示尺寸说成原生1080。`source.txt`仍指向本次采集目录，但新类型的时间索引是 `capture-timestamps.tsv` / `video-timestamps.tsv`，不能当作旧逐张JPG的 `frames.tsv` 使用。

Home/Battle的 `encode_video.py` 默认只索引新直录，复用同盘视频硬链接，在媒体目录生成带时间后缀的新 `MEDIA-INDEX-*.json`，不重新编码旧批次或改写原媒体索引。原JPG输入必须显式 `--legacy-jpg`，结果写到全新 `legacy-jpg-*` 子目录。`exact/encode_capture.py` 识别新manifest后复用视频，不vflip、不再次编码；重复索引复用已有硬链接，遇到其它内容的同名输出报错，不覆盖。

`first-battle/fidelity/acceptance` 下134份历史Python脚本以及历史报告/媒体保持原样，不作为新录制入口批量迁移。新专项脚本应调用上述公共接口，不从冻结批次拷贝JPG/ZIP管线。仍需逐张像素研究的用例明确选择既有JPG专项能力，不能静默回退或伪造视频manifest中的图片可用性。

分命令和编码适配验证：`python -B tools/editor-background/verify_window_recording.py --entries-only`。本轮结果在 `client/Library/GameCLI/WindowRecording/20261210-144940-verification/verification.json`，覆盖独立进程开始/停止、重复结束、重复索引、硬链接、旧索引保持、无JPG/ZIP和Home/Battle/exact三个实际编码脚本的隔离执行。共享入口原有6项回归在 `20261210-144817-verification/verification.json`通过。历史134份脚本哈希对照记录保存在 `20261210-144417-entry-unification`。

存储处理按用户最新决定：不自动删除、不定时删除，不做容量检测或提示。查看占用、清理存量只在用户明确请求时处理；本次未清理任何资料。

多人战斗的帧推进预检通过现有 `PartyReviewObserver.Snapshot.frame` 读取实际 `Time.frameCount`，不通过UnityCLI调用会被过滤的属性getter，也不把视频帧数当作Unity帧时钟。提交前执行生产预检代码片段的4项隔离检查，覆盖直录帧推进、Unity帧冻结拒绝、视频样本不足拒绝及旧JPG时间索引兼容；这不是重跑历史业务验收。
