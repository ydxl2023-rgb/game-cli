# 七张已结单的八条直接依赖

基于 PostgreSQL 87 单开工快照和原定义，箭头指向前置单。保留各下游历史签收和轮次。下列路径相对产品根。只按每条实际覆盖复用，前置结论另按原单签署。

|边|历史成立范围及证据|前置独立检查|
|---|---|---|
|009→005|tools/opening/README.md、tools/opening/interruption-evidence.json 及 tools/chapter-one-closeout/acceptance/SUMMARY.json 的 opening。自然结束、跳过确认与取消、退出释放和旧档不重播|本批携水返回登录及完整进程重进，另见 foundation/check.log 的失败恢复和迁移|
|015→014|tools/chapter-one-closeout/DELIVERY.md 的 015、025 自然新档和中断链，覆盖真实收英雄及后续消费|历史无法证明本次改过的关闭时点。单独核领取前后、3045 重启与身份|
|017→016|同上 017，医院受 60004 控制，旅店和首图按 60101 判断，直接请求与重登核门槛|重验 60018 修复，开放与支付分别取证|
|018→016|tools/opening/FIVE-TASKS.md 的 60102，30 金换 77001 一份，另领 50 份。tools/shop-market-system/acceptance/FUNCTION02.md 的 011、020～028 核累计与实物、跨重启|前置只要求建筑可修和账本稳定，另测不足|
|020→014|tools/hospital-system/acceptance/OLD-MW019-MW020-INDEPENDENT-R.md 合法旧档 125 本人，50 金加 1 剂，4 秒 20→100，出院探索，60018 和事件参数 4 见原签字|历史只证明下游识别同一英雄，首招重新验证|
|022→016|tools/inn-system/acceptance/FINAL03-ACCEPTANCE-R.json 和 tools/recruit/ACCEPTANCE.md，60107～60110 实际修 60017、购鱼、制餐 77111、进食并重进|与医院共用建筑集合，不能代证 60018 单扣|
|023→003|research/config-study/FIRST-BATTLE.md 原 tbbattle 101001、推荐 370、三路胜二，首战输入/结果/表现契约，025 手领 60111 的 400|章节位置与引导终止由 003 源表复算|
|023→002|同一契约区分本地生命、攻击、编排、发奖和原包数据，未知服务端公式未作还原声明|新建档 19000 金、70049×1、无首英雄见 foundation/check.log。初值不从战斗结果倒推|

## 参考和实施边界

development MasterSystem.OnLoginSucceed 与 pending 延后激活，产品由常驻 Master 接收 HomeReady 和 ReturnToLogin。XPluginManager.cs 中 XPluginUtility.FireEvent 为即时派发，PostEvent 排队；UIWidget.Send(IUIRequest) 复用既有请求通道。原 GuideStoryController.HandleNotification 的 NewHeroPageClose 请求 60004，Story5 才播放 3045。产品由配置的 Recruit 动作和 RequiredTaskID 判定，归属、任务收据、演出确认分别保存。新增 2 张原始血条贴图及 2 个材质引用，均归既有 Home 包，未增加分包和启动系统。源码索引 stale，未更新基线。
