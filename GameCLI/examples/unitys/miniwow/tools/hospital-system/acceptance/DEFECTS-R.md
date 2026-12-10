# 医院独立验收缺陷与无效工具轮次

R `/root/hospital_acceptance_r`，2026-12-09。只有按新候选实际复验的条目才可关闭；开发者发现与R独立复现分别标明。所有原失败保留，不以清Console替代修复。

## 产品问题

|编号|候选/来源|问题与影响|对应矩阵/复验|状态|
|---|---|---|---|---|
|HOSPITAL-D01|early01，主Agent冻结后只读发现|`HospitalEntity.Request` 的 firstTreatment 对公开非主 true 输入未再限定主英雄；自然Advance调用虽限定，领域边界可绕过>80门槛|H07/H08：主首次例外、非主81且first=true拒绝、80正常|**已独立关闭**：candidate04领域40例含非主81+first=true拒绝及主首次例外，live不变；当前域源码与实际主/非主成功源相同。|
|HOSPITAL-D02|early01，主Agent只读发现|0秒付款后下一HomeTick前已Leaving，世界直接BeginRecovery可能漏付款收入浮字/入院表现；账本正确不能代签原过程|H20/H41：实际0秒到达/付款/入院/出院及单次收入反馈|**candidate04实际关闭**：201415首药真实0秒/+125付款/+5%恢复、唯一receipt，R2独立媒体确认。|
|HOSPITAL-D03|early01，主Agent提出待核疑点|Hospital卸载仅停clock/resetWork/关页，未付访问/旧世界路线可能仍保留；尚无R实际失败结论|H32/H35：真实未付访问卸载、名额/旧路线清理、旧owner迟到拒绝|**candidate06实际关闭**：205925已付独立卸载/重装与Stop/Play原deadline/身份守恒，210041真实未付GoingToWait卸载释放，旧owner通知在卸载/重接/重建Home三边界均拒绝；R2边界报告独立核。|
|HOSPITAL-D04|early01，主Agent只读发现|`ExploreEntity.Begin` 首次journey未排Hospital.IsVisiting；旧60104已领取且治疗Leaving时可能提前安装出口，出院Warp干扰路线|H33/H38：旧付费在途+60104有收据/首探索未开始，到世界Complete后才真实离村|**已独立关闭指定组合规则**：candidate04领域40例用原真实已领前置receipt+detached首journey/医院阶段，非Complete全拒绝、Complete才允许；实际主链世界完成后真实首探索成立。组合输入不是自然旧在途档，不冒称该组合自然复放。|
|HOSPITAL-D05|early01，主Agent只读发现|未来MapId升级条件15条DescriptionTextID=0，50/60等开页可能CommonText.Get0空引用；门禁仍应锁定|H19：正式源表/导出引用、50/60及200实际开页/条件文案、不可非法升级|**candidate06实际关闭**：211104/211134/211204真实50/60/200开页、原锁定文案及满级、升级拒绝/全档不变；R2高等级报告330源SHA/scan/inspect独立passed。|
|HOSPITAL-D06|early01，独立R2原作/目标只读对照|实际领取医院收入后未接原玩家+金额浮字；既有5coin不能替代原金额反馈|H36/H41：真实领取媒体+ledger、+金额原in及独立释放|**已实际关闭**：candidate02主自然真实医院50领取、玩家挂点+50原float可读/独立释放及收据拒重；candidate04相关源码/资源严格未变继承。|
|HOSPITAL-R01|early01，R第四run实际复现|1080×1920医院成品/材料两列表空白；绑定77101材料cell存在且active/interactable，中心(646,331.75)在frame353～603持续只命中PageBackground/PageBase，未命中按钮，不能合法制作。GameView截图亦显示两区无商品/材料|H04/H21/H42/H44：原料/药品实际可见、准确boundID与顶层raycast，真实制作后继续早期非主链|**early02首档1920已修复复验关闭**；R实际3批制作+R2独立scan/inspect通过，未来档/画幅仍另验|
|HOSPITAL-R02|candidate02，R真实level11容量run195944|四人实际治疗与清理均成功，但业务Console136错误：XRes.Load/SyncSprite不能加载HpItem_2/HpMaterial_2为Sprite，药品/药材图缺失；物理PNG/meta存在与源图SHA相等不证明运行可用。独立只读发现两份meta为textureType0/spriteMode0/alpha0，首档为8/1/1；因此实际Sprite加载为空。|H42/H46：正式2..6所有药品/材料Importer及实际多档开页/制药/详情/飞料、Console0；不得用fallback或静态SHA代加载|**candidate04加载层已实际关闭**：13真实XRes.LoadAsync<Sprite>回调全成功、十二cell实际图绑定及二至五药/六材目视无白块/Console0；第六药随后212257真实横拖/详情原生PNG与R2适配审查另核；不以字段代目视。|
|H-R2-P05|candidate04，独立R2实际自动媒体|世界持久等待Chat堆叠覆盖Hospital商品区；原Main/Bubble层随新Screen医院隐藏，目标PlayerInputCanvas上的世界层未随医院全屏覆盖隐藏。不是仅风格偏好，原图/分层过程不符。|H41/H42/H44：带真实等待者打开医院仍清晰显示商品/详情，回Main再显示原等待/支付/HP浮字；不删等待业务或暂停模拟来消泡|**candidate06原复现实际关闭**：205836保留真实Inn129/133 NoFood且Hospital空，MainChat→医院全区无Chat/三组alpha0→MainChat恢复/三组alpha1，等待业务未取消。C05仅Hospital组不足、204947前段Inn仍透页的失败保留；R2最初误归Hospital的更正也保留。|

历史规范缺陷：**H-R3-02**，candidate04 Editor作者 `MiniwowHospitalSystemSetup.cs` importer声明与后续多行JObject之间缺分组空行，独立R3 OX018。它不影响已通过的业务/资源实际运行；candidate05窄修后C06独立R3规范/code/architecture与精确delta已重核passed，当前无开放规范缺陷。

## 工具无效轮次

|原件|实际失败|分类与处理|恢复|
|---|---|---|---|
|`client/Library/GameCLI/HospitalSystem/acceptance/observer-early01-r01/compile.json`|旧observer引用HomeVillageRuntime.ReportProgress/HomeSafeArea及已加battleOccupied参数的购装方法；外部reader调用内部static钱包重载不可见|外部测试兼容性，未运行Unity；在Library快照按现VillageTaskObservations/ViewportSafeArea适配，排除未用旧fixture，改公共本人钱包读取；历史源不改|未进入Play，无业务改动|
|`observer-early01-r03/compile.json`|外部编译参数未含PhysicsModule，直接Collider类型不可解析|只读反射结果按Component读取其Transform，保留当前product类型，r04编译通过|未运行Unity|
|`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185406-party-hospital-early/`|旧Party.Navigation只查居民npcSelections，而医院使用独立hospitalCollider；到首次导航前即拒绝|工具目标定位不适用医院；按实际HomeScene.CalculateHospitalRoute补只读医院分支，没有传送/伪造到达|正常Return/持久化→本轮104522Z源恢复，native7逐值一致、无activeBackup、Stopped/unpaused|
|`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185544-party-hospital-early/`|新reader误用玩家配置ID查询actor实例，得到null，在首次导航读数时拒绝|工具身份错误；改用实际HomeScene.GetPlayerId，r05编译通过；不是医院导航失败|正常Return/持久化→本轮104522Z源恢复，native7逐值一致、无activeBackup、Stopped/unpaused|
|`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185704-party-hospital-early/`|真实步行到院成功，工具误等HospitalClick，实际入口名为EnterClick且顶层射线拥有|按钮名假设错误；按原生page读数及当前VM确认EnterClick后修外部Python；没有重复发业务|正常Return/持久化→本轮104522Z源恢复，native7逐值一致、无activeBackup、Stopped/unpaused|
|`20261209-194130-party-hospital-boundary/`|Python逐步强制float32报价预览与Native Mono原Mathf式7个半值边界±1|工具期待精度；candidate02 195022按原表输入+实际Unity原Mathf式1050行0差异；两值均保留，不改产品来匹配Python|110704Z native7/typed3/双副本/Stopped/backup=false/零漂移独立audit通过|
|`20261209-194308-party-hospital-main/`|首个付款float出现后，R World反射将新property当field；7条均observer.OnSample栈|外部观察器错误，改GetProperty，194455与195103完整主链重跑通过；不删原失败|同上|
|`20261209-195611-party-hospital-boundary/`|真实制作4批后、声明伤员前，CLI不支持int[]参数形状，返回Unsupported JSON value at position1|外部工具参数契约，改scalar CSV→受限原owned IDs解析，同帧最小健康提交；未制造伤员或改业务经济|同上|
|`20261209-195739-party-hospital-boundary/`|真实3+1及四人完成后，R旧预期只比较医院余额，漏了真实关开期间领取387|工具断言漏分账；实际四人付516=医院余额129+唯一collection387，玩家恰+387。守恒式修后195944实际完整经济及清理通过；该后轮同时发现R02真实图加载失败，不能归工具|同上|

R产品失败原件：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185839-party-hospital-early/`，真实EnterClick同帧前后与Recipe首/末读数在unity.jsonl；`mandatory-restoration-native-window.png`保留空列表；`003-lawful-herb-to-medicine-real-pointers-raw-source.json`指向已完成GameView原始帧和TSV。未注入伤员、未制作、未收费。该轮不是工具无效，不能在产品修复后改写为工具失败。正常恢复仍精确，候选6793文件零漂移；R2另审片。

原生首次保护脚本的已停止Editor typed调用拒绝由主Agent保留于HospitalSystem/104509Z诊断目录；它没有Play/改档。有效本轮恢复源为104522Z-current-user-protected及mirror，R已独立核archive/native/typed双副本字节与SHA一致。

## 后续工具原件与纠正（当前未隐藏项）

|原件|独立分类/最小纠正|
|---|---|
|201610 presentation|两个真实飞料和清理已发生；工具把合法被动铜矿+1当医院重复发物。仅核医院12物品/币并另列被动变化，201754有效复验。|
|202646 poor_income|原138健康100已真实Departing，再声明health50时Away，不能成为本地NoGold。改用允许的健康50在Play前输入；不改seed/钱/归属。|
|203152 / 204637 poor_income|旧Battle反射字段分别迁到实际gathering/fightHud/outcomeView及BattleLaneEffects；外部Library副本只读桥接真实组件，不填默认。204947合法完整真实收益链通过。|
|203413 poor_income|旧随机副本预览要求全部库存静止，碰合法鱼+1；仅核真实号角/战斗receipt，单列原被动库存/探索差异，不改产品。|
|212707 rules46|MAP同刻顺序在患者降库存9后重检合法创建下一未来3秒work，工具误要求全部JSON静止。改断言经济/健康/deadline不变，212822 46/46；后续再加beginFrame/endFrame只读证明。|
|212257 adaptation / 212522 source_bubbles 中safe=true标签|R2精核发现Apply在新page/bubble OnEnable前，被实际Screen全safe重置；全物理尺寸操作有效，模拟inset覆盖无效。保留原件，不把旧safe标签签通过；213359医院及213656泡改成先创建再Apply，并核实际anchors/bounds/safeRect。|
|213241 safe_adaptation|外部SafeAreaGeometry直接JSON序列化Unity Rect/Vector2触发normalized循环，实际未测试inset。仅外部reader改数值array，213359有效passed。|
|213501 safe_bubbles|实际inset/夹取已过；原mask中心(540,960)命中当前泡Panel，旧工具只等mask中心。使用真实mask角(.02,.95)且top-raycast确认，213656实际关闭通过。非产品关闭失效。|

candidate03曾因作者缺using被集成方撤回，R未接收/Play，不能把CLI编译请求成功误作实际程序集新源；原失败由R2 CANDIDATE03-WITHDRAWN-STATIC保留。所有实际失败轮仍正常退回并恢复本轮110704Z原档，汇总独立逐值恢复审计另页。

## 历史价格裁剪 H-R2-14 (alias H-R2-P06)，C07已修

candidate06真实安全区补验213359，先开页后Apply top96/bottom64。原生1080×1920 `039-actual-inset-hospital-1920.png` 显示所有商品瓶底/价格行被列表mask下缘裁掉；R2先独立发现，R随后独立看原PNG确认。实际ProductPanel y684..902.48仅218.48高，固定商品cell高度不够。2400同inset正常。该项是真产品几何缺陷，不能归720采样裁剪/工具失败，也不能凭成功详情点击签完整UI。

已退开发，最后213808正常退回/本轮110704Z逐值双备份恢复，C01后49闭合run含失败均audit true。R正式交还Unity，不再操作直至新候选精确delta/独占租约。功能经济/生命周期及旧019/020范围证据保留，不把它们代签H44或整个MW065。

## C07后续与C09实际复验

- H-R2-14原价格/瓶底裁剪：C07真实修复，原039失败保留；C09所有Icon/Price/Stock/Currency/Arrow对actual303高viewport测量和实际pointer均通过。
- H-R2-15原选中Arrow被裁：C07 220442/220748 active且cull=true，n36原179+23=202，原list overflow Visible、down页gear必须显示；实际viewport264不足完整外延303。不是新增断言偏好。C09 viewport303/owner353保原箭头位置，selected最高药Arrow active/cull=false、全bounds在viewport，R2 CANDIDATE09-ARROW-TASK独立媒体已关闭。
- H-R2-16 Task条遮患者计时：C07 220748原生076真实125仍治疗而Countdown整条被ClaimClick黄条遮住（原运行跨帧bounds仅辅助，不伪称同帧）；R独立看PNG后退开发。C09实际任务原60103Completed未领取、真实新治疗125，低左自然抽样[.006756544,.149348021]及3视口全Body/Countdown/Progress对Mask/Task同帧严格非叠交，R2独立复验关闭。Waiting右侧新原生Scroll保font25；当前7合法拥有hero仅health50输入，实际7人免费NoMedicine、7行203/viewport92，1920/2400真纵拖到底0；Task+单125 Waiting另实测。该后半媒体最终签另页，不靠作者dry证明。
- 新跨尺寸锚点修复：原绝对anchoredPosition按大floor一次随机在小floor可能超界，是源码推导风险，未宣称旧候选实跑失败。C09保两次原随机/相对分布，把位置记为原生归一anchor点，不新增时钟/业务或并行布局控制器。同cell−1424090/anchor[.9425906,.948756456]实际2400full6s→1920safe5s→2400full2s→1920full1s，floor103.094→59.186→103.094→78.712，每站身体/进度/倒计时与Task和mask严格可见，未关页/未重绑。当前3+1实际normalized y排序及3张Body资源加载也通过。
- C08曾因Editor作者两格式错误撤回，未交R/未接受/未Play；C09仅格式/患者归一锚点继续。原C08记录保留，不用请求返回代编译完成。
- 绿色医院/黑黄条归属澄清：原ShopScene.npcName Initialize98/Refresh224设Cfg.Name，原craftBar成功491–499共享3秒；不是世界P05/非原残留。Root与R2原组件/方法核明，无额外产品修改或Play。

截至C09所有实际功能/几何scope执行结束：C01后59闭合run含失败的最新保护逐值恢复全部独立passed，当前Stopped/unpaused/无activeBackup、6820文件及6policy零漂移。当前无新增已知产品缺陷，Waiting/3+1/最终samecell来回媒体及最终R2机器签收口前仍不整体done。

## 最终收口

C09 H14/H15/H16、当前Waiting真滚动/Task/同cell往返/3+1全部经R2最终机器签passed。H08新增两明确实际Execute门禁负例补齐旧矩阵误并入46条的表述。225952仅外部Fresh对旧可缺省dispatches盲Remove而NRE，未进入Execute；230318/230346相同原源以条件清理后实际拒绝、原typed/native/live同帧全等。当前62闭合run含失败均精确恢复，所有原件保留，0开放必需产品缺陷。
