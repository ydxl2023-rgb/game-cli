# 自然链交接

本目录处理同一自然存档的剩余 51 项和第 10→11 章界。起点取自本机忽略目录 `client/Library/GameCLI/MW054/natural-r2`。只读重算及执行门禁见 [resume.py](resume.py)。新档原件不进入 Git。

|运行|候选 SHA-256|检查点 SHA-256|实际范围|
|---|---|---|---|
|20261214-104119|94eeeab841fa00eda5ce5911aef88824216eb1e600523f7a462262881aeb1d4f|2eb9b38b176d3f9a102d41c50fa6c64ec5b91f9105b40937085489f26669e42d|60001 至 60102，共 6 项|
|20261214-105502|32508690441ae705b69d7cb1f3c266efa92dc8988e49ded22d3559629fdae14a|8f1c205b54ac96dfc8fc4211b80a1261b50daf6c84170e3f35fcb9d664e1be9a|接续 60103 至 60113，共 6 项|

两次的 interrupted 文件与各自末次领取完整偏好文件逐字节相等。R3 共 4478 字节，任务和收据与两份 claims.jsonl 的十二条记录一致。手领 8、自动 4，前四项无奖励，另外 8 项各一张收据。余额 18860，持有 125 和 129。60114 进度为 0，未记录对白游标、133 或领取。首次载入后核对每项已领、收据多重集、追踪、余额和已有英雄。新系统正常产生的时间字段单独保留在 resumed 证据。

## 故障与处理

R3 的 066 发出 TaskClick，067 仍见 UIHomeRecruitEntry 的 SecondClick 和 HornClick，068 观察器 Pointer 返回 null，069 的 DialogueVisible 已显示 3030001 的逐字前缀。Chapter076Observer.Pointer 每次重查屏内中心、顶层射线和处理器，返回 null 表示该次未派发。HomeSystem.OnVillageAction 的任务引导 1000003 通过 RecruitSystem.OnPresentation 导航至 60004，到达后 OnOpen 直接选步骤，演员未就位时在 OnActorArrived 接续。UIHomeRecruitEntry.LateUpdate 在失去交互时关闭气泡。这里不需要第二次 HornClick。

续跑按 RecruitStep.Kind=Receive 读取 tbconversation 的完整原句并核 ContinueClick 射线。UIRecruit.OnContinueClick 在显字期间只补全文字，因此等到完整句并避开起始输入限制后只派发一次。RecruitSystem.OnContinue 最后才执行 ExecuteRecruit 与 ReportProgress。只读等待自动领、经济收据、完成步骤和真实英雄同时出现，任何空返回均不补发。其他已导航至居民的任务也不重发世界入口。抽到新英雄时先等 UIHeroReward，就绪时记录 UIRecruitCall 绑定及关闭射线，关闭英雄页后再等原结果页。第七章起复用 HeroActions.acknowledge 的同一顺序。

MW-074 生效后，税金入口调用 IdleProduction.Receive。两段均按 ReceiveButton 的同帧快照核新增 collectionReceipts、同键可选 idle.receipts、金增量及税金守恒。先关闭 UIHomeTaxReward，再关闭 UIHomeTax。Late.play 核尽前 63 项及第十一章未领奖后退出，原 10→0 配置仍按旧边界核验。第十一章起需将此边界保存物继续交给对应后段工具。

## 唯一操作者命令

从产品根在最终 Unity 编译完成后运行。下列命令仅构建外部观察器并做离线检查。正式运行另传同一冻结清单的 --manifest、--sha256 和 --execute。

```pwsh
$label = 'joint' + (Get-Date -Format yyyyMMddHHmmss)
python -X utf8 -B tools/mainline-chapters-01-10/route/prepare_route.py $label
python -X utf8 -B tools/mainline-chapters-11-14/route/resume.py --observer $label
```

后续中断只有经人工核过的本链最新检查点可以另传 --resume，不从历史档或更早的随机状态回滚。若出现 Operator 路径，沿用旧 control.py 的 180 秒现场限定按钮接管。已确认阻断或无法安全决定时选择 stop。运行目录为 `client/Library/GameCLI/MW078/natural/<UTC>`。lineage、unity.jsonl、claims.jsonl、序号 JSON、窗口原片、manifest、PTS、restoration、final-editor、final-console 需合并审阅。继承 MW075 Review.video 和 cleanup，重用双镜像校验、真实窗口录制及 finally 恢复。离线检查不签署玩家行为、媒体或恢复。
