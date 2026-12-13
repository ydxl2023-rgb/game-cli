# 隔离战斗播放工具差异复核

角色为原实现者只读诊断，不签独立验收。本次未操作Unity，未修改产品、预制、资源、Excel或验收工具；只追加此说明。原总第5轮及重启诊断证据保留，不以对象ready覆盖原片结果。

## 已核事实

144432批次的 `0317-B08-animation-particle-arrays-opened-and-actually-visible.json` 与 `user-requested-editor-restart/opened.json` 均报告UIFight active/top、3个RawImage有texture且未cull；重启诊断六秒后frame185→549仍如此。Login sibling0、Fight sibling1，二者祖先都为dialog ScreenSpaceOverlay、sortingOrder2。`UISystem.NotifyOpenWidget`先SetTopWidget/Active再调用回调；`SetTopWidget`只调整当前栈和末尾兄弟顺序。已有读回不支持“普通同Canvas兄弟排序相反”的假设。

当前Viewport仅检查UIFight祖先CanvasGroup/Canvas及房间surface，不检查该屏内部的过渡覆层、其Graphic rendererAlpha或遮挡。因而 `visible=true` 只是对象必要条件，不能作为真实GameView可见的充分证据。实际原片仍Login，原native trace不能替代它。没有额外MovieScalar证据，不据此断言登录视频越层、ActiveScene或相机错误。

## 确认的工具路径缺口

|实际读取的方法／资源|生产／旧成功工具的机制|本次冻结工具的差异|
|---|---|---|
|`BattlePassageView.Assemble` 117–119；whole-r03 `BattleReviewDeclaredStage.Initialize/OwnedPassageTransitions/InitializePassagePresentation`|生产先关闭本屏loading、iris、entryLoadingFade，再初始化camp/HUD；旧独立工具明确跳过camp时，先验证三个引用都归属其精确UIFight/passage，再执行同样三节点初始化，保留before/after逐Graphic证据。|冻结的CompletionPlaybackDriver.OnOpened直接初始化HUD/rooms并Begin，漏掉这段等价初始化。原UIBattlePassage.prefab的ReturnLoading默认active；UIFight.Begin/EnterBattle不会关闭它。|
|`UIFight.Begin`、`BattlePassageView.EnterBattle/RevealLoadedBattle`|打开fightContents、隐藏camp/iris，再走原entryLoadingFade一秒线性显露；不承担Assemble前置职责。|不能用调用Begin补偿漏掉的Assemble前置条件，SetTopWidget也不会关闭屏内覆层。|
|whole-r03 `BattleReviewDeclaredStage.Update`；`FightRuntime.OnReadyUpdate`；`UIFight.ShowResult`|真实lane.Tick之外，UpdateRoom推进各房间HUD；完成后只调用一次原ShowResult，再逐帧TickOutcome。独立工具使用冻结report，不提交收益。|冻结CompletionPlaybackDriver.Update只有lane.Tick，无UpdateRoom、ShowResult和TickOutcome，原结果／表现消费者没有完整执行。|
|`UISystem.CreateWidget/NotifyOpenWidget/SetTopWidget`、UILogin/UIFight的Config、当前opened读回|统一dialog层原生加载、绑定与末尾兄弟顺序；正常FightRuntime经Assemble进入。|未发现需要另造Canvas、改sortingOrder/alpha或换ActiveScene的源码依据。|

## 最小工具修复与验证边界

Root可精确复用旧成功工具的三引用身份检查和初始化，仅对本工具已声明跳过camp的独立屏执行；沿原UpdateRoom→一次ShowResult→TickOutcome补齐展示消费。遮挡读回应追加这三个真实节点及其Graphic/rendererAlpha/active、所属UIFight/passage，不能只测screen祖先。继续原start_capture/finish_capture、window-video实际GameView；不隐藏Login冒充正常流程、不强改alpha/order、不改录制或Shader。

本次只证明上述源码路径差异及Viewport判据缺口，未运行修复后的工具，不宣称三节点中哪一个已经由当帧对象证据唯一解释了Login像素。修复后仍须同一冻结输入、实际原片和native action/资源记录共同证明可见播放及清理；结果与奖励仍保持隔离。

实际读取的旧成功工具：`client/Library/GameCLI/BattleSystem/acceptance/whole-r03/observer-actual-whole-r03/BattleReviewDeclaredStage.cs`。本次冻结工具：144432批次 `independent-tool-sources/CompletionPlaybackDriver.cs`；当前root独占工具文件另行修复。本记录不修改原轮次、失败结论或旧证据。
