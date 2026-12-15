# 医院世界提示与固定战斗结算

本页记录首次交接前的实现、原件索引和验收条件。编译、原生保存、正式实跑及独立验收以集成方的原始回读为准。作者未操作 Unity。

## 可复核的负例

原件均在本机 `client/Library/GameCLI/MW078/c3-media/<目录>/full-frame-<毫秒>ms.png`。表内最后一列为 SHA256 前 16 位。

|目录|毫秒|画面|哈希前缀|
|---|---|---|---|
|041259-task-60756|000048538|补货气泡盖到体力区下缘|d3a7cf8e23274fc6|
|042832-0045-equip-125-110101|000019647|补货气泡遮挡顶部宝石和体力区|9380128caf68b30d|
|035405-task-60111|000041830|任务横幅覆盖集结成功标题上部|f224ba019e127f1d|
|035405-task-60111|000042039|离开前仍需检查完整标题|ac12cdc07daf7c8f|
|035405-task-60329|000048156|另一固定战斗复现标题遮挡|400940ef8000efbf|

同一旧批 `natural/20261215-041259/259-60756-before.json` 与 `natural/20261215-042832/046-0045-equip-125-110101-before.json` 记录医院 waitReason 3。旅店也使用相同文本，复验需交叉核对实际发言者与投影画布。

## 原作、项目对应关系与改动

原作方法位于 `research/code-study/managed/decompiled/HotUpdate/Zombie`，下列包位于 `extracted-resources/assets/data/ui/atlas`。用 `tools/opening/audit_original_ui.py` 的包解析逻辑核对节点。原件留在本机。

* `BuildingHeroStateHealingQueue` 和 `BuildingHeroStateRestQueue` 进入缺货时调用 `Say("该补货了！", -1f)`，中断、退出关闭。 `BuildingHero.CreateChatBubble` 把 Common/ChatCom 以 2.4 的纵向偏移挂入 GetBubbleLayer。MainPage 的子节点 1 BubbleLayer 先于节点 9 ResList 和 10 LeaderCom。主包 `main/main_fui.bytes` 的 SHA256 为 `af11117d9e7d9e92566ae7724989bba9e5c92fed569cbd751dd3026526c6cf5d`。核看 ChatCom 的 267×59 底板、尾部与 common_bg_13。
* Home 的 PlayerInputCanvas 顺序为 50，医院此前共用其投影。旅店已通过独立 Canvas 实现世界反馈层。复用 `MiniwowInnSystemSetup.ConfigureWorldLayer` 与保存回读检查，医院完整 Install 和定向修复均使用自有 Canvas，序号取自 WidgetLayer.background 0。包内 `IWidget.cs` 与 `UISystem.Start` 将主界面 center 映射为 1。输入父级、相机、世界锚点、气泡与金钱生命动画、预约和互斥规则保持原值。原生修改范围为 Home 场景的医院显示根与 canvas 引用。
* `TaskProxy.Tips` 按配置延迟显示一次 Common/TaskFinishTips，设为全屏、不可触摸、Top+498，播放原过渡后关闭。任务 60111、60329 均为条件 58 PassedBattleId。旧实现的 TaskSystem.OnProgress 已将真实完成交给 UITaskFinish，BattleSystem 另查 TutorialTaskID 并再次向结算页传递任务状态。现由任务系统在提交后统一派发。移除结算查询、透传和第二套播放逻辑，保留原有绑定节点并关闭显示，保留背景淡入、通关上报、奖励和操作按钮。一般任务沿用既有锚点与动画。
* `common/common_fui.bytes` SHA256 为 `0224d5e27c5834aa0f0c72c6d5aeb031e75a800137bfc93734bae16229838202`。TaskFinishTips 的 n0 从 y=41 起，高 253，中心缩放 0.55，实际底边 237.075。核看 common_bg_9_4。 `groupbattle/groupbattle_fui.bytes` SHA256 为 `eda99eeb4a59c3673af762d5a4c9825ff4d8ce3bed8aca379213a8c53847015a`。GroupBattleOverviewPage 的 n71 从 256 起，n111 从 280 起，MapName 从 353 起。
* 现有紧凑结算头高 450，顶部内边距 24。按宽度 1080/720 还原标题与卷轴的间距为 64.3875。旧卷轴底边 355.6125，结算印章顶边 316.25，重叠 39.3625。原生作者由实际 RectTransform 计算并保存 UITaskFinish.battleScrollOffset，预期 103.75。条件 58 的卷轴上下边预期为 43.1375 与 251.8625，低于安全顶边且高于底板起点 280.25。此为相对安全区的紧凑适配，保留三队卡片、底部奖励与按钮的布局，未宣称绝对坐标与原作一致。SafeAreaLayout 只映射锚点，TaskFinish.anim 保留原透明度与缩放轨，播放后清零偏移。该条件在登录重放中实际触发新的完成公告时也使用此间距。

开发参考的 `ShopVisualRepair.BuildOffers` 用 PrefabUtility 加载、保存并在 finally 卸载。此处使用同一原生路径，读取现有战斗资源，写入任务预制体的序列化偏移。场景走既有 Additive 打开、定向保存和重载。源码漂移检查曾报告 559 个变化，未刷新基线，依据本地实读方法与实际包重载实现。

## 唯一操作者的原生入口

停止 Play，等待编译和导入结束，关闭 Home，确认无待处理请求。使用 pwsh 7，在 `client` 下执行以下单次请求函数。唯一的队列为 `Library/GameCLI/HospitalSystem/world-setup.request`。一次只投一份，先两项预检，再两项保存，再两项预检回读。每步逐项核对返回原文。示例等待上限 60 秒，重试 0 次，超时先查队列与原始 Console，保留现场。

```powershell
function Invoke-MiniwowPresentationAuthor {
    param([ValidateSet('world-layer','result-header')][string]$Operation, [bool]$DryRun)
    $queue = 'Library/GameCLI/HospitalSystem/world-setup.request'
    $key = [guid]::NewGuid().ToString('N')
    $result = "Library/GameCLI/Presentation/$key-$Operation.json"
    New-Item -ItemType Directory -Force -Path (Split-Path $queue) | Out-Null
    if (Test-Path -LiteralPath $queue) { throw 'Pending author request' }
    @{operation=$Operation; dryRun=$DryRun; resultPath=$result} | ConvertTo-Json |
        Set-Content -LiteralPath "$queue.$key" -Encoding utf8NoBOM
    Move-Item -LiteralPath "$queue.$key" -Destination $queue
    $timer = [Diagnostics.Stopwatch]::StartNew()
    while (!(Test-Path -LiteralPath $result)) {
        if ($timer.Elapsed.TotalSeconds -ge 60) { throw "Inspect pending result $result" }
        Start-Sleep -Milliseconds 250
    }
    $raw = Get-Content -LiteralPath $result -Raw
    $raw
    if (!(ConvertFrom-Json $raw).ok) { throw "Inspect author result $result" }
}
Invoke-MiniwowPresentationAuthor 'world-layer' $true
Invoke-MiniwowPresentationAuthor 'result-header' $true
```

保存阶段同一参数改为 `$false`，回读再传 `$true`。检查医院 owner、父画布、英雄列表、模板、几何、GUID、投影引用与排序，检查任务预制体 GUID 和 persistedOffset。只允许对应的原生差异。禁止编辑 YAML。

## 原生回读结果

已只读核对唯一操作者产出的 `client/Library/GameCLI/Continuous/world-layer-{before,save,reload}.json` 和 `result-header-{before,save,reload}.json`，六份均返回 ok。医院投影从父画布 587668657 改由 1024284040 持有，有效顺序从 50 变为 0，重载后为 ScreenSpaceOverlay 且覆盖排序。父画布顺序仍为 50。场景 GUID 保持 e16c68617223c404ca3f8004f6872337。UITaskFinish 的 GUID 为 ba8c7fa74a6cbb246bfbad20c8518191，偏移由 0 变为 103.75，重载与计算一致。原生序列化同时补齐 SafeAreaLayout 默认值 includeBottomInset 为 0、fullScreenRegions 为空数组。未改任务配置或结算页其他元素。本项仅覆盖保存和重载。

## 隔离历史复验

在本目录执行 `python -B header.py 60111 --observer productANew` 和 `python -B header.py 60329 --observer productANew` 已通过离线核查。使用实际候选重新构建的观察器标签，标签须与冻结 T1 源码校验一致。唯一操作者在各自命令追加 `--execute` 才会启动保护、录制与实跑。每案输入动作总时限为 360 秒，自动重试 0 次。只读结算等待上限 150 秒，指针等待默认 20 秒。保留完成过渡及随后静态画面至少 3.5 秒，返回城镇后任务停在已完成、未领取。运行产物留在本机独立的 `Library/GameCLI/Continuous/header-<任务号>` 目录。

两个输入均从 `tools/mainline-chapters-11-14/results/checkpoints.csv` 首行快照逐个验证上游链接与 SHA256，均为主角 125。原件相对 `client/Library/GameCLI/MW078/natural/` 路径如下。

|任务|原件|SHA256|已领数|关卡|
|---|---|---|---|---|
|60111|20261215-033419/interrupted-natural-preferences.json|fd7f233efeb9c6ee1d745e917d6274d63d8d7a0aaa20ad255394f14808d9e2b0|17|101001|
|60329|20261215-035405/60327-claimed-natural-preferences.json|4585f8e36851d7b619887d7c76ea7e619e09344a16efbdeac345aa8b9ae2185f|26|101002|

使用上批同段 battle-result 和 before 的独立数据测试胜利、关卡、唯一回执、任务未领取与授予物品核算，两个历史样本均通过。旧片中两个出口实际命中 UIFight 的 finalReturnButton。原有正式断点保持独立，专项派生档不能作为正式接续输入。脚本的账本只签本次观察条件，影片与经济来源仍需独立审核。

## 需要独立重验

1. 医院缺药与旅店缺货单独、同时出现，移动镜头使反馈经过顶部资源区。检查资源可读、气泡互斥、恢复后消失、交易末字、收款与恢复飘字、摇杆、模态遮罩和奖励层 141。覆盖安全区与不同纵横比。
2. 合法前段复验 60111 和 60329，从结算出现录至卷轴退出后再操作。逐帧核完整标题、关卡名、对勾动画、一次公告、三队、奖励、继续按钮和下一次非战斗公告复位。复核后续固定关卡、失败、重启和已完成重复进入无额外公告。每项按业务回执核账。
3. 旧片仅作为负例或未受影响的独立观察。受影响的医院投影、固定战斗公告和相邻结算显示均需新证据。缺少动态或原生回读时保持未验。
