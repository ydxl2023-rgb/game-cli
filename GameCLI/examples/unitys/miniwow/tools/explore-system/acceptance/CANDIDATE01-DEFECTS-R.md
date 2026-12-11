# candidate01 独立失败与退回

R，2026-12-10。候选 8073 files，manifest SHA `2424ee87717b67ed0985573a4ce257e7fc533c2a50ad6f45abb8f5633b1255b5`。未修改产品。完整61项及三类签字仍未通过。

## D01 / P1：事件详情实际位于1080×1920视口外

同候选合法输入，真实点击Map后，事件场景、身体、怪物及烟团主体不可见。不是用业务状态推测：独立原生窗口截图与GPU PNG均重现。1920高视口下，详情根screen y=1758..2400，Models y=1921.5..2290.5，英雄rect y=1934.25..2046.75，绝大部分在视口上方。截图顶边露出错误详情碎片；P1 raw视频因采集问题上下方向不同而显示在下边。该方向差异不改变主体实际不可见的产品缺陷。

原始诊断目录 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-133242-party-explore-early`：

- `actual-editor-native-window.png`：独立原生窗口，文字方向正常，详情主体不可见。
- `actual-map-native-screenshot.png`：1080×1920独立GPU PNG，文字方向正常，顶部仅详情碎片。
- `actual-detail-geometry.json`：frame、视口、全部详情Rect的anchor/pivot/scale/rotation/screen corners，全camera/canvas。详情局部/世界rotation均0；主体lossyScale为1.125，画布scaleFactor1。
- `scoped-map-end-actual-state`、`explore-poll-observations.jsonl`、原操作JSON及原帧manifest保留。实际详情camera为独立ExploreDetailCamera，RT720×428、orthographicSize3.5666666，不因对象存在而签实际可见。

输入为本次R P1实际循环检查点，SHA `c23347a28a62476485262b7f2f16201bfb84851512dfcca5aeebeb6e63687898`，未声明/改写任何游戏字段。源码定位仅供开发排查，不由R实现修复。必须修后新候选重新核1920/2400、安全区、中间高度和尺寸往返，全部四事件身体/怪物/烟团/血条/反馈及详情选人。

## T01：录像采集方向异常，不能归产品文字倒置

P1 `20261210-132546-party-explore-early` 的004医院段和022地图段原JPEG已存在局部文字/人物上下倒置，编码未用vflip。最小诊断的独立原生窗口和GPU PNG同页文字/头像正常，因此不能把倒置判为探索shader或产品Text缺陷。该批视频必须保留为采集异常原件，不能据此签完整原过程/UI。下一轮需复用并修正现有采集路径，实际对齐独立窗口/PNG后重新采集；不能改产品掩盖采集故障。

独立视觉辅助原报告/scan→inspect/full frames位于 `client/Library/GameCLI/ExploreSystem/acceptance/visual-r01`；其可见疑点由R使用独立截图与几何交叉确认。

## T02：脱离规则反射重载选择错误

P1在真实主125及非主133/139/127完成事件/耗能→返回→本人17餐→新dispatch后，health组82判定通过且live/typed/native同帧未变；随后fight-inputs因工具按方法名+参数个数Single匹配BlacksmithEntity两种CaptureAttributes而失败。原失败、Console、状态、完整恢复保留。已仅修R工具为匹配实例/static和实际参数类型，新外部DLL单独归档；尚未执行新工具的剩余组，不把工具故障归为产品失败。

## 已执行范围与恢复

P1输入SHA `7e683de0c376780b946f78f3349568f73fa3a4b03abb8d6d5c8c3277dbf138b0`；三次药品真实顶层射线制作，无新食物或游戏字段注入。实际循环/收据在 `actual-early-loop-observations-not-final-signoff.json`，仍需逐事务审计及修后同候选完整复验，不能拼旧版成功。

两次R run均正常finally：native7 exact、activeBackup=false、Stopped/unpaused/无转换；唯一恢复源20261210-025628Z保护，canonical `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。本次独立全项目code/architecture正式检查在.NET10进程内沿既有DOTNET_ROLL_FORWARD=Major运行，273/327源SHA全部相符、passed；默认缺net8启动无效轮保留，不更改规则或安装环境。
