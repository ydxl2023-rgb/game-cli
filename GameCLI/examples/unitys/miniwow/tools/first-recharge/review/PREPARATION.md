# 首充礼包独立验收准备

2026-12-14，独立审查人 review。准备时 HEAD 为 `3b4ba6ef3d14dd3a8ef8c967d4b2bfcba9b71cc1`，含未提交历史改动。本页只记录对照基准与用例，不是候选签字或运行轮次。未启动 Editor 或改写原档。工单定义 SHA256 为 `021e9afd8a84300afface58fd1cac4d2b65bf60d2791cc2552b73cc35b2fb97c`。

## 实际输入

仅从 `client/Library/GameCLI/MW054/20261214-105718-late/` 只读取用完整历史专项档。已逐份解析任务键并复算下列 SHA256。三档在第十章，均无 61201，均含 village、chapterid、opening 三个原键。参见 [来源第 48 行](../../mainline-chapters-01-10/independent/r3-functional.md)和[原轮次](../../mainline-chapters-01-10/ROUNDS.md)。不启动该批脚本，不重验关卡，不认作连续新档成绩。

|文件|61194 progress/status|SHA256|
|---|---|---|
|0390-restart-60981-natural-preferences.json|1/1 待领|c662502481fddd75570a92efe6365ae17340a10148b768b6d9286cfc498216db|
|0402-claimed-61194-natural-preferences.json|1/2 已领|ea6e56a64ecb90d6d00630376bf438618deffa8127e5116989a5c717d979c5d8|
|0975-terminal-natural-preferences.json|1/2 全章已领|9f539c30778cb496936e23d2e4ad54b134128c2fe7eef98ea21346ea72f8f697|

## 原版静态证据与本地判据

路径基准为产品目录。反编译代码来自 `research/code-study/managed/decompiled/HotUpdate/`。原表来自 `research/config-study/tables/`。未找到独立原版首充实录。动态依据为原包动画和方法，待与候选原片对照。

- `Zombie/UIMainView.cs` 初始化 ActivityButtonListCom 和弹窗队列。OnShow 先刷新入口，再排签到、首充、魔法和礼包。启动跳转或剧情引导中不直接弹出。ActivityProxy.RequestInitData、OnActivityStatusUpdate 区分 show 的 Open/Close 与 open 的 Start/End，IsOpen 读 open。UIPopupQueueManager 在 ActivityStart 或主城展示时按玩家和 DateTime.Now.Day 入队，等待前页隐藏的 TriggerPopup。自动展示不调 RequestOpenSystem。tbactivity 的活动 2 说明“三日活动”不能推导服务器期限。tbactivitybase 1001 为活动基础 ID，和 tbpay 商品 1001 属不同空间。
- 用户批准离线以 tbfeatureunlock 1043 的 ChapterTask 61194 领取为开放点，保持未购、资格第 1 天、无期限、￥6。ShowPopup 为 true、UnlockGuideID 为 0。核任务奖励、功能提示、自动弹出互不串层。补领奖只允许原奖励 70001×10、81001×6 各一次，区分村庄自然并发收支。旧档已领奖进入也要识别。
- UIMainActivitiesCom.Refresh、AddActivityButton、BindRedDot 过滤开放、按 tbmainactivity 表序、同类新榜去重、推包后置、超过 8 项时外显 7 项和抽屉。商城 6 在首充 2 前，签到 4 在后。首充空 Icon、特效 e_ui_shouchong_icon_1、红点 118001。不能用固定索引代业务身份。ContinueRecharge 进入 ActivityCharge/ChargeActivityPage，与首充不同。
- UIMainView.OnClickTaskBtn → TaskProxy.GotoTaskGuide → GuideManager.GuideFinger。tbguidetask 1055005 组 1055，弱引导，不保存，目标 Main/MainPage/ActivityButtonListCom/Activities/0。UIUtils.GetChildCom 的零基索引经 ScrollToView 与 ItemIndexToChildIndex，核实际对象和顶层射线，非首充不得误命中。UIGuideFingerView.SetFinger 有 0.2 秒输入遮挡，外点取消。对应 [MW-076 原目标](../../task-dialogue-guide-foundation/matrix/deferred-targets.csv)。
- OpenActivity 原先在 ShowView 之前请求，TaskProxy.RequestOpenSystem 发整型 id。按本单和用户明确决定，仅手动或引导点击后正确页面完成初始化且实际呈现才允许提交。原表 tbtask 61201 条件 97 OpenSystem，OneParamCondition.Param1 是 int 4，目标 1，手领 70001×10。61431 同条件参数为 1。产品用生成枚举语义及 TaskEntity.Apply、Matches，任务激活、参数、饱和与存档都要核。未派时不得补派，自动弹出、错页、遮挡、加载中止、重复回调不计。
- ActivityProxy.RequestFirstRechargeInit 成功后通知 UIFirstChargeView。zfoocs/FirstRechargeInitResponse 含 int code、bool unlock、int day、dailyStatus、activePayItem、nextPayItem、long expirationTime。PayItemMeta.price 为 int 分。SetChargeTabs、SetDaysAndRedDot、SetTime、SetCharge6 决定未购界面。七日可切，2～7 同时有锁定外观。无可领取红点、无 GetBtn、无进阶 ChargeTabs、无计时。遮罩 BlurBG 关闭，Block 区不得透点主城，OnHide 销毁 Spine、停止计时并推进队列。点击价格不得请求支付、凭据或直接发放。

|日|tbfirstrecharge.Reward，按显示顺序|
|---|---|
|1|30153×1、70008×60、81001×5、83008×5|
|2|190004×10、81001×5、83008×5|
|3|630408×1、81001×5、83008×5|
|4|70008×400、81001×5、83008×5|
|5|190004×10、190009×80、190003×200|
|6|70021×30、81001×5、83008×5|
|7|55006×1、59001×10、59002×1000|

原 IdValue 两字段 int。2～7 日 ExtReward 31145×20 未购不显示。tbpay 1001 Reward 为空，1002～1005 不属于未购七日奖。tbglobal.FirstChargeHighLevelRewards 与上述交集只有 30153，核扫光的切页清理。UICommonItem.OnClick 将 30153 与 InfoBtn 引向 CommonShowHeroBubble，毁灭先知 153 法师，三项上限 1928、1119、6834。满星 24 显示 1530401、1530302、1530303，UICommonSkill.OnClick 继续 SkillDetailCom。630408 法师圣印按 Common_Tier 显示 4 阶，走 UIStatuePreviewView → UIStatueDetailCom.Refresh(CfgTotem) 只读，禁止强化、分解和更换。55006 显示 6 星蛋。其余普通说明核真实拥有数量和原描述。

## 布局及动态基准

用既有 `tools/first-battle/fidelity/exact/decode_ui.py` 只读解主包 Main、Activity、Common。原包 `extracted-resources/assets/data/ui/atlas/activity/activity_fui.bytes` SHA256 为 `d963b8f9b829adea96da0b20e0eadbee7e8f9752d24f323b3cea6308a52ee4c5`。原始画布 720×1560，主城 ActivityButtonListCom 起点 (21,278)，ActivityButton 84×84，effect (42,42)。FirstChargePage 为 ui://g8lmuvcnhyvh1g，Effect 中心 (360,780)，InfoBtn (106,544) 44×47，Tabs (99,908) 531×48，CommonRewards (97,991) 529×118，ChargeBtn (191,1200) 336×104。CommonShowHeroBubble 501×544，CommonItemBubble 496×400。

UIView.OnShow 播放 in，17 条动画事件。n0、n1 淡入约 0.458 秒，n46 约 0.375 秒，Effect 缩放从 0.167 至 0.417 秒，ChargeBtn 淡入和缩放在 0.25 至 0.5 秒，HeroName 和 InfoBtn 在 0.292 至 0.5 秒完成。UIUtils.ShowSpine 两参数重载沿用预制默认动画。原 `e_ui_shouchong_1` 和 `e_ui_shouchong_icon_1` 的 skel.bytes SHA256 分别为 `5c320267db48b452819e92fbae701fd8b73feff53adc0f2f37308fe3f62b24ac` 和 `d23ff16d663ca83a64ed3af34ac00fd0c15eef494c7841dd8f7fa401e058a66f`。

## 整批检查顺序

1. 交接前由开发侧完成完整工具预检。冻结后独立核查原始清单、制作和正式导表记录、编译及控制台、verify code 和 architecture。源码漂移检查为 stale，未刷新。原 development HomeSystem.Refresh 采用查询 Widget 后 Invalidate。目标 UISystem.LoadAsyncWidget 按 loadingMap 所有权取消迟到回调，NotifyOpenWidget 在 Active 后调用完成委托，不能证明已渲染。核 Widget.Metadata、Bind、同步图片、复用、关闭时解绑和 UI 请求隔离。数组 CloseWidget 回调不保证退出动画已结束。
2. 复用 `tools/shop-market-system/acceptance/runner.py` 的 Review、protect_current_user、verify_original 和现有 RestoreUser，仅以新目录执行本单。每次先保护最新用户全档及整个原生命名空间。MiniwowFirstBattleProbe.Restore 只写回三个键，新增独立键必须先确认覆盖。异常、取消和正常路径都先封片，再回登录、释放、还原、停止，逐值与哈希核双镜像、无活动备份、录制进程、播放或暂停。
3. 待领输入核未开放和实际领取，原始输入不写回。验证首次自动、关闭、手动重开、快速重入、七日往返、说明及二级预览、遮罩返回、未支付和完整 Stop → Play。已领输入独立核旧档和重启。1920、2400、安全区实点，2160、2340 复核几何。留实际射线、前后读数、CLI、start_capture/finish_capture 原片与 PTS、异常清理、版本及耗时。跨域切换移至封片后。
4. 无合法 61201 的实际输入。待 MW-078 合法开放并自然派发后联验弱引导、取消、打开前后 0→1、再次打开防重、真实重启及手领。另核错参 1 无变化。若仅能隔离检查，不签本单 done，不改动 MW-054 或 MW-076 的轮次。功能失败、工具失败、业务未验、证据缺失分列。
