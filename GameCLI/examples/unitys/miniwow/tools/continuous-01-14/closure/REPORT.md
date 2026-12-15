# 第 1～14 章界面与功能分支专项

2026-12-15，北京时间。工作区起点 7aed7866，限定两次集中交接，均已使用。未开放第 15 章，未改正式章节数组、引导条件、价格、掉落、时钟或付费权益。继续沿用原有的纯自然 47/96 和辅助流程 96/96 两种统计。以下均为合法历史副本中的独立验收，未对自然档回滚、赠送、拼接或累计进度。工具旧计数和其他工单额度不变。

## 验证方法

[轮次](../ROUNDS.md) 记录交接哈希。[实跑索引](../results/closure-runs.csv) 保留来源、末断点、操作数、时长、异常、恢复和 MP4 SHA256。每行对应 client/Library/GameCLI/Continuous/ 下的 mode/run 目录。原片和敏感文件只在本机。原始记录见 source.json、actual-input.json、transactions.jsonl、actions.jsonl、native.jsonl、timing.jsonl、unity.jsonl、recordings-*/video-index.json、final-console.json、protection.json 与 restoration.json。按原片 PTS 复核，单次保护会话内连续录制。未将不同用户档接成一段。脚本从本产品 tools/continuous-01-14 目录以 python -B -X utf8 运行，对应 [第一轮](review_round.py) 或 [第二轮](review_final.py)，参数依次为版本、冻结清单 SHA256 和场景名。入口会实际操作唯一 Unity，禁止并发，不要用已提交的领取动作重试。

冻结前漂移检查 stale 559，未刷新基线。原作方法、资源与现有框架差异见 [主城及地图](world/REVIEW.md)、[活动与真实收据](activity/README.md) 和 [装备](equipment/README.md)。各子文档是交接前记录，实测以本页为准。编译 closeB、closeD 均通过，编译后 Console 各为 0。代码、架构检查各自通过。首轮运行时异常按原样保留。最后版本核心清单 12885 文件，SHA256 8f93a79decf6c6d578b01a8829d2ad3bdc1dca3a37cd4d2956e9cd38d3bd9494。

## 第一轮 closeB

- daily 094307。三项 80001、80005、80006 实领 60 钻与 30 分。14.024～15.967 秒奖励层空白，关闭走错回调，首箱点击未发奖。Console 中 GrowthPopupBackdrop.Capture 抛出 1 条原生父组件缺失异常。工具如实判失败。第二轮由 MiniwowDailyTaskSetup 增量补根 Canvas 和 GraphicRaycaster，预览各 0、应用后各 1、只读回查各 1。同步生成入口，无重建每日行和主城。
- sign 094526。首日 70008 实增 1000，收据 1 状态 2，17.7～36.6 秒图标和标题完整。探测关闭中心命中 InspectClick，未派发，不能签关窗。第二轮仅调整专项脚本选取背景空白，保留原命中规则和旧失败。
- trialview 094709。1080×2400 模拟上 96 下 64 像素安全区。21.9～23.9 秒旅店、36.7～39.7 秒招募、43.78 秒地图。44.2～49.73 秒关卡列表经过 2400、2340、2160、1920 四种高度，8～12 行、关闭键及新标完整。旅店收款 +34 使每日第三项可领，未在本场领取。直接进试炼领 90001 得 83001×2、70008×100、81001×10，61423 从未完成到达成，未领主线奖励。57.58～59.07 秒公告压标题上沿，改为等活动页关闭再播。原有飞包经过下一行约 0.3 秒，仍保留此动效。
- trade 094917。防具取消前后账目相同，重入后付款。143 私金 500036 → 499851 → 499666，旧装 28、31 回架，换上 15、20。两次到柜帧 1169、2309，提交帧 1198、2339，释放帧 1313、2443。饰品交易首按后按钮消失，第二击未命中。两店收款各两次同帧派发，帧 1445、2603，各入账一次，村庄金币 115931 → 116116 → 116301。柜台轨迹在 trade-60016-counter.jsonl 和 trade-60003-counter.jsonl。53.675 秒成交金额压进入标记，第二轮将金额根节点错开，保留子动画。交易专用输入由 native.jsonl 和逐帧日志单独核查，通用统计 no-actions 不充当通过。
- 另核原作 Zombie/UIShopRecommendCom.OnClickDealRequest 只打开买家的交易页，UIEquipmentDetailCom.OnClickDealBtn 通知 JumpToDealEquipment 后由 UIEquipmentShopView 切换选人页。第二轮移除两条隐式交易请求，仅由具体装备行提交预约。制造推荐保留原配方确认。

## 第二轮 closeD

- dailywindow 095528，来源为 094709 的 00004。每日三项 30 分、60 钻，30 分首箱 70047 和 83008 各加 5，积分仍为 30。20.794 秒标题及两件奖励可见，底部背板仍透出另一行关闭提示。26.264 秒已领勾可见，第二箱预览内容完整但尖角挡住 60 分数字。已领、未达两种预览前后 00003、00004 的完整存档 SHA256 均为 605c87c35d522f8322b49d207138a056ea893e00da44361771d1241d98674939。UIDailyTask 的 CloseClick 是全屏背景，中心命中 Viewport，探测未派发。原场按异常收录，未进入交易。
- entry 095722，来源为 094917 的 00006。重启后防具 15、饰品 20 均在英雄 143，店余均为 0。未重复交易。此分支独立实领试炼 90001，章奖仍未领。护甲店推荐打开交易页，取消后在货架点 16 再点交易只进英雄页，未选买家或实际成交。前后 3 次检查预约列表、私金、库存、营业额和村庄金币不变。
  录像 18.233 秒试炼标题和进度可见，19.900 秒回主城才出现公告，22.364 秒消失。35.794 秒推荐选购，37.927 秒取消，39.744 秒详情，39.938 秒转英雄列表。未覆盖另一个弹窗在公告播到一半时突然打开。
- signwindow 095913。在同一历史原件的独立隔离副本核实首日领取一次、到账 1000 钻，关闭奖励窗及签到页，主线领奖收据不变。两个场次不累加。
  19.475 秒可见 1000 钻，背景仍是旧余额截图。21.600～25.300 秒首格勾和倒计时正常，25.400 秒回城展开公告，25.938 秒文字及绿勾完整，27.800 秒退场。余额 1340 → 2340 → 2340，61421 达成未领章奖。
- resume 100054。095528 最新末档 00004 双镜像还原和原件父链验证通过后，重启核对每日任务、首箱、奖励余额、装备与私金。重新打开每日，从底部空白退出。无重领、无再次预览。随后执行原定 16 号防具交易。续跑命令记录见下方，不修改冻结版本。

  14.700～15.261 秒已领勾保留，16.900 秒回城。独立比对显示载入、退出、取消和来源的每日、道具、主线回执、铁匠账本和私金全等。第 1140 帧待付，1353 帧提交一次，143 旧防具 28 回架，换上 16，私金 500036 → 499851，店余 0 → 185 → 0，玩家金币 115965 → 116150。38.584 秒金额与蓝色入口间距约 24 像素，属性三行完整，39.427 秒飘字消失。此场核防具，首轮饰品叠字使用相同投影代码，未重新拍饰品成交。左上活动区有蓝绿图案叠合，尚未确定是动态特效还是底图穿透。

八场各自一条连续原片，共 887.033 秒，30 个断点。原片、索引和时间戳校验无媒体错误或缺失事件。每场各一次启动状态令牌异常和一次空响应，均在用户档加载前恢复。逐场核两套镜像哈希、原生命名空间和类型值，八场均恢复。Unity 停止且未暂停，Console 0，活动备份和录制进程均无。实跑异常仍见索引。

## 结论边界

- 第一池配置只有 30 和 60 两箱。当前第一池能由真实玩法提供的上限为 40，60 只验未达标预览。第二池才有 90，未跨日或伪造进度。未验证阶段奖励、全部签到日、真实跨期、活动在跟踪任务之前领取的完整动态。历史收据离线重放不代替实跑。
- 医院零库存开关、旅店重新补足、拥挤地图事件互遮、主城高密度同排话泡、全部锁定态和每个页面在每种比例下的布局未穷尽。招募本轮只验长屏入口，不扩大原门、勾、立绘及双按钮的验收范围。交易强退、失去演员、等待时死亡和各种引导交叉未穷尽。已付款重启与未付款中断分列。
- 本专项按功能证据验收，未做新旧工具同路径测速，不给提速倍数。13 张[工单](TICKETS.md)仅追加进展并回读，保留原依赖。数据库 78 条、7 条 blocked，check 和 ready 均成功。未提交、推送或发布。开发与验收分离，世界画面由装备实现者交叉检查，每日和活动由世界实现者及装备实现者核查，交易由活动实现者独立核查，单一 Unity 操作者。

<details>
<summary>100054 的现场调用记录，仅用于审计</summary>

```powershell
$env:UNITYCLI_REQUEST_TIMEOUT_SECONDS='20'
@'
import sys
sys.path.insert(0,'closure')
from review_final import *
manifest=ROOT/'closeD.json'
assert __debug__ and digest(manifest)=='0a7664ec93cfc88067ce5b58faae7ecbd6e886a535630bc03d5ffd3fc3c195ce' and read(manifest)==reviewed('closeD')
SAMPLES['resume']=('closure-dailywindow/20261215-095528-60c77824/checkpoints/00004.json',
                   '605c87c35d522f8322b49d207138a056ea893e00da44361771d1241d98674939')
src,h=original('resume')
d=src.parents[1]
assert guard(read(d/'source.json'),read(d/'actual-input.json')['path'])==str(original('dailywindow')[0])
assert lines(d/'transactions.jsonl')[-2]['sha256']==h
class Remaining(Cases):
    def exercise(self):
        _,before=roundtrip(read(src))
        _,loaded=self.previous
        assert all(before[k]==loaded[k] for k in ('daily','receipts','blacksmith','heroGoldById'))
        assert all(balance(before,i)==balance(loaded,i) for i in (70047,83008,70008,20005))
        with self.segment('daily-reopen'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            time.sleep(2)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            _,closed=self.mark('daily-exit')
            assert all(loaded[k]==closed[k] for k in ('daily','items','receipts'))
        with self.segment('sale-caption'):
            Trade.trade(self,(60016,'armor',16,110111,28))
execute(Remaining,'closure-resume','closeDNew',src,h)
'@|python -B -X utf8 -
```

</details>
