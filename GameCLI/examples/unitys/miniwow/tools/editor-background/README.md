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

FFmpeg窗口区域录制的实测命令、适当放宽边界，以及分辨率/缩放/窗口布局变化后的重新定位和分段方法，统一见[开发流程第6节](../development-tasks/DEVELOPMENT-WORKFLOW.md)。不要固定复用历史坐标；允许少量外围留边，优先保证长短屏、HUD和按钮完整。录制方法不改变已通过证据的复用规则。
