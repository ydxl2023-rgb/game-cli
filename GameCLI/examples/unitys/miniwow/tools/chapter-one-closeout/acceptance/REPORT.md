本轮独立验收结论为 **passed，可以签收首章本地闭环交付**。MW-024、MW-015、MW-017、MW-025 的本轮 required 项均通过，没有遗留 required failed / incomplete。机器结论、39项要求和逐项证据 SHA 见 [SUMMARY.json](SUMMARY.json)。

验收者 `/root/acceptance` 与实现者 `/root` 不同。目标为 `D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow/client`，projectId `p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3`，unityProjectId `83c29c9f-21c1-4597-9691-6707ca146fa7`。唯一签收候选是 [candidate-reward-repaired.json](../candidate-reward-repaired.json)：**5290文件，SHA256 `6e26125ab9d715c23b837dd32166f778008f05ea65cd7459ee5e01e7fa27d829`**。下面的通过证据均来自这一候选；早期候选的失败没有被改写为通过。

|任务|结论|本轮实际满足的要求|
|---|---|---|
|MW-024|passed|101001强队3胜、生命65/58/44；弱队1胜、0/0/44及真实重试；结算与手领400分离且只领一次；A/B/A完整重启；旧档兼容；加载失败、五种关闭点及生命条中断后Runtime/房间/相机释放、Home输入恢复；世界标记与四档尺寸。|
|MW-015|passed|同一新档自然开场至加伦招募，真实原生视频结束；取水、救援、招募等逐点完整Stop→Play恢复；跳过暂停、取消继续、真实prepare窗口跳过/返回与资源清理；保留原始CLI、状态和实录。|
|MW-017|passed|医院claimed60004、旅店/首图claimed60101条件可追溯；完成未领与已领边界、直接意图、可见/锁定四组合、未实现明确反馈；重登条件与经济一致。|
|MW-025|passed|同一全新档自然完成18项，首战与手领400，完整重启后chapter2/tracked60212；库存、英雄金币、收入、拥有者与收据对账；编译、规范检查、实际录像和计时过程中的中断恢复。|

完整新档的权威记录是 [final-fresh-01](final-fresh-01/scoped-result.json)。仅在Login安装一次新档起点，没有中途注入章节进度、快进计时或直接调用完成回调。全部18项Claimed，首战自然结束；领取60111之前金币18710，手领400之后19110，重复领取不增。最终库存与源表账本逐项相等，医院收入50、旅店收入17，首奖81001为3。[经济账本](final-fresh-01/natural-economy-audit.json)包含所有物品增减、来源表SHA与核对结果。

本档实际完整重启覆盖开场、两次携水、清障救援、初始英雄接收、完成未领取、实际Healing2、实际Explore Leaving、已付费吹哨、用餐、胜利未领奖和章界。吹哨中断前记录到pendingHorn60112、原生frame25/time1.0417；重进后由产品自行继续，没有再次扣哨。保留24段原始GPU录制及原生视频生命周期。章界最终快照取在HomeRuntimeReady早期，markers为null；该快照用于持久业务边界，不声称它证明全部异步UI已绑定。标记绑定/显示由下面的实际补测证明。

|独立执行/审计|结论|证据与范围|
|---|---|---|
|60106奖励修复复验|passed|[reward-claim-independent-01](reward-claim-independent-01/scoped-result.json)：实际TaskClick领取，83010仅+1；原生图标big_whistle与“残破的狮鹫哨+1”正确，Console0。此轮是明确保留的完成未领检查点；完整自然领取另在fresh18中通过。|
|开放条件与直接意图|passed|[features](final-suite-01/features/scoped-result.json)：三个领取边界、医院/旅店/地图直接请求、unsupported condition拒绝、四种显示/锁定组合及完整重登。|
|开场边界|passed|[opening](final-suite-01/opening/scoped-result.json)：真实视频帧、Skip暂停/Cancel继续及实际音频播放状态；[prepare-skip](final-suite-01/opening/prepare-skip-result.json)、[prepare-return](final-suite-01/opening/prepare-return-result.json)均实际命中并passed；旧全领章迁移/重启无重复发奖。播放器销毁、借用画面引用解除。音频为API观测，未作听觉音质判断。|
|当前强/弱、奖励与重试|passed|[strong-weak](final-suite-01/strong-weak/scoped-result.json)：19000保持到真实手领19400，重复领取/重登不增；弱队未通关及真实重试。|
|所有权与资源失败|passed|[contracts](final-suite-01/contracts/scoped-result.json)：缺员、重复实例、未拥有、治疗者拒绝且无进度/奖励增量；部署快照不可变；真实无成功回调失败后的清理与正常重试。注入错误另存，正常重试Console0。|
|换位与原集合变更|passed|[swapped1](final-suite-02/swapped1/scoped-result.json)：89/71/100初血、模型129/125/133及实际实例身份贯穿；完整战报仅允许正式结算rewardCount变化，其余字段完全相等。|
|双效果/双目标与治疗|passed|[multi1](final-suite-02/multi1/scoped-result.json)、[multi2](final-suite-02/multi2/scoped-result.json)：当前resolver输出的明确合成衍生输入；两目标伤害后单体治疗，效果组、顺序和实际稳定生命正确。长动作实际1×3.2273s、2×1.6214s，治疗不触发受伤动画。两速率完整输入除场次ID外完全一致。|
|五种关闭与重进|passed|[boundaries](final-suite-02/boundaries/scoped-result.json)：clear/jump/exit/hidden/birth实际边界，分别捕获24/25/12/19/13个旧tween，关闭后全部停止；旧房全部closed，新房身份不同，迟到通知未覆盖新owner。|
|生命条过渡关闭|passed|[health](final-suite-02/health/scoped-result.json)：实际死亡淡出、实际Boss血条过渡内关闭；17/12个旧原生tween关闭后全部停止，真实新场可用。|
|加载退出/模型失败|passed|[loading](final-suite-02/loading/scoped-result.json)、[model](final-suite-02/model/scoped-result.json)：实际UI loading中退出立即再入；实际错误模型绑定清理并正常重试。旧回调不替换新场，正常Console0。|
|A/B/A与实际重启|passed|[aba](final-suite-03/aba/scoped-result.json)：实际A、B结算，迟到A拒绝；完整Stop→Play后仍B、两收据、19000与首奖3；再次迟到A拒绝，真实手领后19400，重复领取不增，章界60212。|
|当前1×/2×原生呈现|passed|[current1](final-suite-03/current1/scoped-result.json)、[current2](final-suite-03/current2/scoped-result.json)：完整战报一致，逐动作、逐效果、源房间曲线、实际速度、大小血条与原生动画审计通过。|
|旧format3四组合|passed|[强1×](historical-strong-absent-1x-independent/scoped-result.json)、[强2×](final-compat-01/historical2/scoped-result.json)、[弱1×](final-compat-01/historicalweak1/scoped-result.json)、[弱2×](final-compat-01/historicalweak2/scoped-result.json)：全部可选字段缺失；RAM模型/波次字段改动，再移除live play/model/rule配置，实际回放正确。弱队15/40/100对应max100，强/弱各两速率完整战报分别完全相等。使用已领旧档，无再次首奖。|
|旧flat存档|passed|[legacy](final-suite-04/legacy/scoped-result.json)：首次初始化仅settlementLevel0→配置起始1和明确DTO默认值；原经济、收据、旧51动作原有字段保持；第二次构造原村庄/任务字节完全不变；真实Login、重复领取、完整重启仍19400。|
|八组尺寸及安全区|passed|[final-suite-05](final-suite-05/commands-completed.json)：1080×1920/2160/2340/2400，各全屏及模拟top96/bottom64；真实地图、选关、集结、出发、三房、结算和回城。关键按钮边界/命中、camera/texture归属通过。首帧布局后部分用例用真实按钮切2×，独立完整1×/2×另有逐帧审计。|
|原始画面复核|passed|[32图/来源与状态审计](final-viewports-audit/marker-and-source-audit.json)、[视觉观察](final-viewports-audit/visual-review.json)：32张独立当前原生PNG尺寸均为目标尺寸，四张聚合图已阅读；三卡、奖励和返回按钮完整。另看最新fresh18实际65.48s战斗的5张聚合图，见[观察记录](final-fresh-01/battle-review-video/visual-observations.json)。|
|世界标记实际数据|passed|八尺寸中地图全隐藏、集结input=false时标题/人数0保留、收入0隐藏、回城恢复，所有Graphic不拦截点击；fresh18中收入50可见。[真实治疗补测](real-treatment-independent-01/scoped-result.json)在Healing2经CloseClick回镇实际看到人数1及收入50；中断前仍Healing2，完整重启后无二次材料/英雄金币扣除。|
|异步后到入口覆盖|passed|[late-entry-independent-02](late-entry-independent-02/actual-render-boundary-audit.json)：实际Map先开、entry后bind；pre-LateUpdate的1个active样本已带cover flag，158个WaitForEndOfFrame的bound/map样本全部隐藏，原始同帧GPU无标记穿透。没有伪造加载/视频延迟或移动游戏时钟。|
|正式制作与绑定|passed（限定范围）|[marker-only](final-suite-05/marker-authoring/scoped-result.json)实际dry-run/apply/apply后全部5290哈希不变；[完整医院制作原文复核](developer-authoring-evidence/review.json)确认开发实跑13/23字段及五个导航绑定保留。完整重建是开发执行证据，reviewer未声称独立全量重建或辅助节点ID重复字节稳定。|

逐帧结果保存在每个回放目录的`ordered-playback-audit.json`、`independent-source-room-flow.json`、`independent-per-frame-speed.json`、`independent-native-health-comparison.json`、`hit-source-comparison.json`及`actual-caster-track-audit.json`。当前/换位/多效果/历史常规回放每组56个动作；旧弱队每组44个动作，实际行动者动画均对应冻结Clip。八种实际模型的原始/目标二进制字节一致；实际发生非致命命中的模型按其真实覆盖报告，槽位最大误差约5.96e-8，没有把源数据存在扩大为所有模型均出现了非致命命中。

原生Boss提示的旧observer10在移动后的挂点上采样0条，未计作通过。修正外部观察器读取实际序列化挂点后，当前1×/2×分别实际采到216/9次、3672/153个槽位；旧强缺字段1×/2×228/219次，旧弱1×/2×162/149次，原始二进制在实际float32时间点的pose、缩放与独立UI速度均通过。强队每组三次零时间birth；旧弱报告只有两个Boss交战，按输入与冻结模型数据要求两次，未错误要求三次。全部比较器来源、输出适配及SHA保存在各回放的`offline-auditor-sources`。

|保留的失败/不完整尝试|最终解释及复核|
|---|---|
|早期候选A01/A02|[CURRENT-DEFECTS.md](CURRENT-DEFECTS.md)保留导航60021/60004丢失与83010显示越界的真实产品失败。当前同档自然18项及奖励定向原生显示已复验通过。|
|suite01/swapped1|把正式提交rewardCount0→3误作不可变字段错误；随后大JSON导出超过CLI默认5s。保留原文；复用现有CLI timeout环境变量60s与实际提交契约后重跑通过。|
|suite02/legacy|旧“首次构造必逐字节不变”断言未包含既有settlementLevel初始化契约。第一次false及逐字段diff保留；明确允许的首次初始化与二次不变已分别严格实测。|
|suite03/1920safe|外部模拟器遗漏UIFight实际safe Rect重载。复用现有native preview调用路径后通过，未手移控件或改预制。|
|suite04/1920full|gathering读到瞬时938×307，未据此判布局。原文保留；补实际GameView尺寸信息/生效等待，全部目标原生截图已通过。没有声称找到该瞬间的根因。|
|late-entry01|Editor.update早于LateUpdate的旧active断言失败；同帧GPU及实际绘制后补采样澄清，无可见产品泄漏。UISystem实际先注册再回调，未保留“回调未注册”的猜测。|
|final-verification01|把13个Metadata字段与26个引用比较。原生validator同时统计targets和components，无缺失或问题；复用已经完成的compile/32资产检查，只完成剩余检查。|

最终[原生核验](final-verification-02/scoped-result.json)通过：官方`compile --wait`完成；32个预制递归检查无缺失脚本/序列化引用；医院入口13字段/26引用、医院23/46、开场38/76、战斗3/6、选关25/54均无Metadata问题；Console error0。官方代码检查129个手写文件、0error/7review，架构175源/11系统、0issue，当前源SHA再次对应。[静态证据](final-static-source-match.json)与[七项人工审查边界](STATIC-REVIEW.md)保留；源码漂移检查仍stale，没有刷新基线，也没有把索引当完整源码阅读。

当前用户保护使用真正的`GameCLI/Miniwow`命名空间。三键归档/镜像SHA256为`ebcf493b53daae801f8412944e06aa8e6b2eb882fa86150820f5398a1d22d965`。[最终独立保护审计](final-integrity-audit.json)核对本候选**48个已结束保护用例**（包括保留的失败）：安装夹具前缓存与原生匹配；结束后typed fingerprint、原生键存在性/类型/字节与原归档一致；所有5290冻结文件无变化，双Play标志false。最终只读核验后的[原生归档核验](final-verification-02/native-after.json)、[冻结核验](final-verification-02/frozen-after.json)及[停止状态](final-verification-02/stopped.json)也一致。此结论保护本轮当前用户，历史49841原账号仍未找回。

本轮范围限于首章本地产品、101001及到第二章60212的持久边界。完整原作服务器、全部VFX/shader/外部引擎内部实现、整片视频像素同一性、Android实体设备和历史账号恢复为`not-applicable`，未写成通过。旧format3缺失的编舞由既有CapturePlayback在明确旧版边界从当前配置导入；缺失分类使用已序列化legacy模型绑定、生命上限使用现有回退规则，不冒称恢复历史服务器字段。MW-026及第二章业务未执行。

**Unity执行权现交回 `/root`。** 编辑器PID66324未关闭；最后官方原生截图请求成功，Play与isPlayingOrWillChangePlaymode均false。验收者未更改交付Assets/config内容，后续不再发Unity请求；未更新任务数据库或主目标状态，由root根据本报告执行收尾。
