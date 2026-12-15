# Q06 为什么出现九句同文

本地 W 的 00001–00004 四个断点，逐一解码 home.homeentity.village。hospital.visits 按英雄 ID 索引，四次都是 9 项，均 phase=1、waitReason=3。HospitalEntity 枚举分别是 Waiting、NoMedicine。automatic=false、workProductId=0。进场时已经存在，没有观察到本次走动新增九条或同一个人反复发言。不是用原料不足推断的，CheckService 检查已开放药品成品库存，没有一项正库存才返回 NoMedicine。

## 原作调用链

相对 research/code-study/managed/decompiled/HotUpdate/Zombie。

1. BuildingHeroAI.Healing 排入 GotoHealing。BuildingHeroStateGotoHealing.Check 判断生命值比例 ≤80% 或 60104 例外。在 OnEnter 及到达时分别检查 Group，非负可直接转 Healing，否则走 HealingWaitPoint 加 Random.insideUnitCircle × 2 的地面偏移，到达转 HealingQueue。
2. BuildingHeroStateHealingQueue.OnEnter 先判解锁和满员，再查库存与价格。缺药才 Say("该补货了！",-1f)。有货但没钱说另一句，满足服务条件转治疗。OnExit、OnBreak 均 DisableChatCom。BuildingHero.Say 924 起按每人已有 chatCom 显示，负时长不按普通两秒收起。
3. BuildingHero.CreateChatBubble 751 为每人挂 Common/ChatCom 于 tipsPoint 上方 2.4。UIChatCom.SetContent 写文字，UIMountCom.OnUpdate 每帧把 root.position 加 offsetPos 经 UIUtils.GetUIPos 直接投影。上述路径未见全屏避让、同文去重或固定发言人数上限。不能断言原作同状态必有九人，仍需同条件核 Group、派遣和 AI 队列。

## 产品差异和处理结论

HomeScene.CalculateHospitalPatientRoute 同样用半径 2。HospitalEntity.Advance 对已有英雄逐人 Request，沿用 80% 和首次治疗例外，以本地出征、服务、存活和现有就诊状态过滤，持久化等待，未证明等同原作 Group 分支。HomeHospitalRuntime 确认到达后恢复待诊显示。

第二轮 HomeEquipmentPurchaseView.PlaceFeedback 从屏内寻找可容纳整个气泡的位置，无解时 LeastCovered 选重合较少的位置。它把本应围绕医院的气泡分散到了其他角色和建筑旁边。W 51.33–56.35 及 S 45.25 附近见 accept-t2.md。修复目标应先核 Group 与排队资格，再恢复本人挂点投影并核实原组件的尺寸与层次。不以截断人数、合并或改写等待时间掩盖。已达到两轮上限，没有追加实施。

D 的离屏反证见 accept-e2.md。29.083 九句同屏，36.253、37.380、38.502 时等待者已出画，仍分别有九、九、八句，39.213 尚两句，39.843 才消失。PlaceFeedback 以宽面板与屏幕相交作为参加排布的条件，未以本人挂点在屏内为前提，边缘阶段将残余面板拉回屏内。原作直接投影无此步骤。
