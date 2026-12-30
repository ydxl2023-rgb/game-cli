# 支线窗口联验

以产品目录为工作目录，仅正式 Unity 操作者运行。先完成双镜像、原生命名空间和隔离存档验证。在对应隔离 Editor 已经进入主城且顶层弹窗关闭后执行。mode 对应 client/Library/GameCLI/Side81/isolated-closeout-<mode>。本脚本不切档、不生成或补给存档、不自行开关 Play。

- 运行 `& ./tools/side81/play/build.ps1` 生成业务指针。沿用 MiniwowPointerProbe 的首射线、活动绑定、手指可见、按压及释放验证，增加英雄模型 ID 和装备槽身份。原版本的入口和市场商品键原样复用。
- `python -B tools/side81/play/business.py gate cancel --close` 从主城打开金币店，选当前村庄首个适用版本，确认窗取消，核对库存、订单、余额及支线。传 `--offer` 可选定实际可见的商品。余额不足时将 cancel 换成 short，会先检查库存货币确实不足。
- `python -B tools/side81/play/business.py gate wrong --offer 403 --close` 打开集市页，核对实际付款、收货和错误商店不计入指定来源。先核实该档实际库存。免费商品按产品规则无确认窗。
- `python -B tools/side81/play/business.py gate shop --guide --close` 要求当前支线栏追踪指定商店任务。点击 SideTaskClick 后逐个命中原表对应的手指目标。十连与强化可使用相同的 --guide，移除 --guide 即走普通业务入口。无目标或点击未命中时停止并保留当段。
- `python -B tools/side81/play/business.py gate claim --task 150006 --close` 要求目标已达成且正在追踪，领取后核对任务及奖励收据和余额变化。其他支线使用对应实际任务编号。
- `python -B tools/side81/play/business.py gate relic --guide --pending` 记录首抽十连的提交、逐笔结果和待展示状态。需要保留待展示状态时不传 --close。完整重启登录后 `python -B tools/side81/play/business.py gate resume --close` 重新进入，真实点击分层结果页并复核累计未变化。
- `python -B tools/side81/play/business.py gear enhance --hero <实际英雄ID> --guide` 使用英雄列表当前引导槽上的真实英雄。物品必须已穿戴、有下一等级且材料足够。缺料实测将 enhance 换成 lack 并移除 --guide。普通路径默认武器，--slot 2 为防具，--slot 3 为饰品。

复用 joint5357/orders/play.py 的实际射线请求与 window_run.Run 直录。实例输出为 client/Library/GameCLI/Side81/<时间-随机后缀>/，包括原始命令及命中、MP4 与 manifest、前后账本及可用的缓存快照。成功的单次核账只覆盖本次动作。原片审查、超时未命中、完整重启及正式验收单独记录。
