# 第一章开场任务栏与手指

本次针对 R1 发现的开场输入和提示差异。运行、编译、正式验收及存档保护由整批唯一操作者记录。此处只记录改动和离线证据。

## 原作与产品

- 原 HotUpdate/Zombie 下 UIMainView.OnClickTaskBtn、AddTaskCustomClick 和 TaskProxy.GotoTaskGuide 共同决定点击行为。research/config-study/tables/tbtask.json 中 60001 至 60004 的 JumpType 均为 0。GuideStoryController.Story1_3 在首次携水后追加 OnClickTask1，在灭火完成回调中移除。任务栏仅提示摇杆，触发 MoveTo 的入口是原建筑操作气泡。
- GuideStoryController.Story1_2 中井口不可点，玩家摇杆进入原范围取水。Story2_1 才允许点击井口，目标为 GetWaterPoint2。Story3_1、Story3_2 与招募都使用世界操作气泡。UIHomeOpening 现有 ResourceClick、RescueClick、ClearClick、RecruitClick 和对应投影沿用。HomeSystem.OnOpeningClaim 去掉任务栏对 Rescue 的调用，OnHomeShortcut 按现有 VillageTask.Action 排除首招代办，保留后续村庄任务分派。未新增任务号分支、存档键或完成观察。
- GuideStoryController 第 224、287、504、691 行与 UIFakeGuideFingerView.OnShow / OnAction / OnHide 对应两种提示。UIHome 在第一次取水与携水时点任务栏显示拖动指示，在 3043 结束与医院灭火完成后显示任务栏点击指示。点击救火立即收起拖动提示。以阶段变化和明确重指驱动，普通刷新不重播，重新进场按持久阶段恢复提示。手指是透明输入层，0.5 秒只限制收起，实际按钮始终可用。
- 本地已确认固定摇杆见 tools/player/README.md。制作工具从 UIActorJoystick/Stick 读取实际锚点和偏移，沿用 SafeAreaLayout。任务栏从原 TaskCom 的 398×86 布局按 (207,44) 设置 Pivot，见 tools/home-ui/COMPONENTS.md。Unity 输入沿用真实 HomeManualMovementStarted 收起拖动提示，点击提示观察鼠标和触摸按下。原 FairyGUI 监听 GRoot 全局滑动，当前只有被场景接受的摇杆拖动触发移动事件，遮挡 UI 上的空滑不触发。模拟 Button 的调用本身也不产生硬件按下，阶段切换仍会收起手指。
- 框架参考 development 的 UIHome.Bind、目标包 UIWidget.Send<TRequest>(Button) 和 UISystem.TryGetWidget<T>(out T)。意图沿用已有绑定，系统处理行为，UIHome 持有序列化展示。未改共享手指、TaskGuideMask、框架和动效模板。development 漂移检查返回 stale，未改基线。

## 原生制作与离线核对

在产品目录编译刷新后由唯一操作者执行 `pwsh.exe -NoProfile -File tools/mainline-chapters-01-10/opening/install.ps1`。通过正式动画导入、控制器与状态命令创建 GuideDrag，经 MiniwowOpeningGuideSetup.Install 原生嵌套两份 UITaskGuideFinger，只有拖动实例覆盖控制器。原生记录写入 native.jsonl。重新导入会重新绑定原生引用。

tools/task-guide/original-animation.json 与本地 guide_fui.bytes 的 SHA256 对应 f562fd772ecbe3b9e859f6d707666de172defedcbc2f6cb271c80211cb0404cb。沿用原三层图和 dian。build_drag.py 沿用 tools/task-guide/build-animation.py 的 240 Hz 采样、关键时刻、坐标转换、贝塞尔曲线及 Unity 导入格式。补齐 BattleSettlementEntrance.Ease 对应的 17 号指数缓动。离线生成 15 条曲线，拖动循环长 1.75 秒。指尖节点位置依次为起始 (26.28,-15)、0.25 至 0.625 秒 (7.28,2)、1.25 秒 (-74.72,-109)，结束回到起点。采样结果仍需运行验证。

## 复验要点

1. 3042 后首取水不可点击，任务栏隐藏，原摇杆位置循环提示。保留超过 0.5 秒后拖动、真实摇杆偏移、位置变化、进入碰撞范围、水飞入和携水 10 的画面。
2. 携水点任务栏，验证仅重播拖动提示，角色不自行移动，未扣水。点交易行世界气泡完成移动及灭火。3043 后保留至少一个点击循环，再手动领奖。
3. 第二次点井口、旅店、医院世界气泡，核 10、5、0，医院灭火后检查任务栏指示和手领。第三段分别点清理和救人，核 3 秒和 1 秒计时。首招用世界招募按钮和真实确认。记录各按钮实际射线与任务收据。
4. 核待领取重进和开场结束后无残留，检查普通刷新不重播和不同纵横比及安全区定位。
