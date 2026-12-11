# 医院缺陷与集中修复

2026-12-09。最终candidate09各产品缺陷均关闭，原过程/UI和规范已独立通过；H08“未建/功能未开放”的两条直接运行负例也已补齐，62个闭合轮次原档均独立核对恢复。整体签收与最终只读核验以FINAL-ACCEPTANCE-R及交付记录为准。下文保留早期失败、源码发现、工具无效和候选撤回，不覆盖原件。

|ID|发现/性质|实际缺口|修复与必要复验|当前状态|
|---|---|---|---|---|
|H-D01|UI开发者只读源码/接口|Request的firstTreatment参数未在实体收窄到主英雄，非主81～99可通过公开契约豁免|实体身份限制；真实60104例外与非主声明边界|独立关闭；MATRIX-R资格/首章/首次例外及明确差分继承|
|H-D02|世界开发者只读源码|0秒治疗若跨过Healing直接投影Leaving，遗漏本场付款收入浮字|沿已投影访问转换补原付款反馈，不重播旧付费档；0秒真实服务/重启/重复投影|独立关闭；零秒实付及C05正确Main反馈媒体，按业务未变继承|
|H-D03|主Agent源码疑点，待R独立验证|独立卸载只停时钟/工作/页面，未付访问和路线未释放|取消未付访问、旧路由先退；付费仍按原deadline；独立装卸实跑|独立关闭；MATRIX-R系统卸载、迟到owner、未付路由及已付原deadline实跑|
|H-D04|UI开发者只读源码|首次Explore.Begin未排医院Leaving，旧已领60104的在途治疗恢复可能与出院争同一Actor路线|复用Hospital.IsVisiting门禁；旧在途+首旅程未开始的实际出院→出口到达|独立关闭；MATRIX-R首章60105、非主再探索、付费恢复及动作仲裁|
|H-D05|UI/配置开发者源码+正式表|15条医院MapId条件DescriptionTextID=0，50/60～190页可能空引用|正式Excel复用已有原地区文案；保留门禁；50/60页/满级/负例|独立关闭；正式200级配置核验与真实50/60/200页及地区锁定媒体|
|H-D06|UI开发者规范审阅|OpenHospital入口未显式检查IsActive|沿现生命周期加活动检查，不新增代次；关/重开/迟到|独立关闭；R/R2关闭与迟到消费者、R3实际生命周期复核|
|H-D07|独立R2原方法核实|真实领取后没有原玩家gold浮字；ShowCollection无调用|真实领取成功后领域通知→Home表现；原飞币时点/收据/取消/重复不变|独立关闭；R2真实收入领取与玩家gold浮字、空/重复收据拒绝|
|H-D08|正式CodeVerify|局部查询链、receipt注释、行宽和WorldView方法声明顺序不符合当前规则|集中风格修正，当前code+architecture重跑及人工规范复核|独立关闭；C09 R3当前code/Hospital/architecture/额外Editor全部0error|

|H-D09|独立R真实指针/媒体|early01材料区域宽0，列表完全裁切，真实射线只有背景|同步SafeArea旧映射/移除重复region/归一小组件锚；early02真实材料3次扣发与完整非主链通过|独立关闭；C09全部实际材料/成品/Auto/Back射线与真实SafeArea复验|
|H-D10|独立R2原完整方法|原每成功回调独立0.5秒飞料，单production会截断另一成功批次|独立飞料句柄、共享3秒进度，无二次扣发；A/B真实同时成功与关闭清理|独立关闭；C04双活飞料/共享条/实际Unref7旧引用，C09表现业务未变继承|
|H-D11|独立R2原完整方法|缺料仅文字提示，遗漏原物品信息泡/真实来源guide|医院专属原CommonItemBubble子集、六原料原Jump/品质/阶、当前商人真实资格与未来档锁定|独立关闭；C06全部材料泡/真实锁源及先开页再Apply真安全区媒体，C09泡资产与业务未变|

|H-R3-01|独立R3当前检查器显式纳入Editor作者|MiniwowHospitalWorldSetup.cs的evidence多行初始化后与if之间缺空行，OX018 error；默认全项目style不含Editor|开发在R归还Unity租约后补空行，重新冻结；R3重跑两作者style及候选差异|candidate02已由R3独立关闭；CANDIDATE02-CODE-SIGNOFF-R3.md。原失败editor-author-style.json保留|
|H-R2-12|独立R2读实际目标关闭路径|非缓存UIHospital正常关闭由UISystem直接Unref→Destroy，不调用Deactive；原飞料/制作清理只挂Deactive，列表仅靠Destroy未逐cell解绑|Unref先清自有表现，倒序RemoveAt沿实际SyncScrollRect.Remove解绑三列表，再base.Unref；Deactive复用表现清理。真实关闭留引用核VM为空、列表0、库存不二次变化|candidate04由R实际双活flight/7旧引用及非空患者8旧引用闭合，R2独立关闭；CANDIDATE04-PRESENTATION-MEDIA-R2.md。不扩大框架|
|HOSPITAL-R02|独立R195944实跑Console及R2白块媒体|2～6档HpItem/HpMaterial仍以Default Texture导入，实际SyncSprite→XRes请求Sprite失败；PNG及GUID存在的静态检查不足|正式TextureImporter改Single Sprite，保原PNG/GUID；正式医院制作入口补13实际引用图的导入与原生加载报告，静态校验新增Sprite声明检查；全部高档XRes/UI/Console复验|candidate04实际13个XRes Sprite回调、正确路径/类型/Console0，由R2独立关闭加载缺陷；CANDIDATE04-XRES-RECHECK-R2.json。完整UI六药目视/适配等仍另验|
|H-R3-02|独立R3显式检查candidate04新增Editor方法|InstallItemIcons内importer声明与下一条多行JObject局部初始化前缺空行，OX018；默认全项目style不覆盖Editor|待R当前实际矩阵自然停点后开发补空行，冻结严格无语义delta候选，额外Editor style独立重跑；不因此机械重跑未变功能全链|candidate05由R3独立关闭；CANDIDATE05-CODE-SIGNOFF-R3.md。原失败保留|
|R2-P05|独立R2自动开关片完整帧及原Main Screen方法|持久世界等待Chat盖到医院商品/价格区；原Main BubbleLayer随Screen替换隐藏，医院患者另属院内Widget。原片实际为Inn NoFood等待，最初归医院过早，纠正记录保留|复用既有facilityPages边界统一隐藏三个既有世界反馈根，Tick/业务保留、患者Widget独立；公共Canvas内有stripped摇杆Prefab，不可误判为空而连同改交互|candidate06原Inn NoFood≥2且Hospital空的真实开关页由R2独立关闭；CANDIDATE06-MAIN-LAYER-MEDIA-R2.md。Inn等待持续、页内无黑Chat、关回恢复；C05失败/初始归属纠正保留|
|H-R2-14（alias H-R2-P06）|R2真inset原生PNG/实际region bounds，R独立确认|1920顶96/底64后商品区从322.16缩到218.48，原264行+50头区被Mask裁掉瓶底和价格；旧“先Apply再开页”未实际施加inset的工具轮不能签该项|沿原生VerticalLayoutGroup/LayoutElement，将前景RoomSection与固定976链同父；Room可缩、Products最小314/弹性.648；原装饰Room/三Spine/Mask/PageBase不动，患者/等待前景新floor，Task保Header相对125；全屏几何复现，safe不缩字体或原行|candidate07价格/图/库存由R/R2独立关闭，见CANDIDATE07-PRICE-ARROW-TASK-MEDIA-R2.md；另发现H-R2-15箭头及H-R2-16任务条遮挡，不代整页通过|

### H-R2-15：candidate07选择箭头裁剪（关联H-R2-14）

R的220442和220748轮已确认价格/库存/药图全部在真1920安全区内，非空患者Body/Countdown及合法TaskVisible组合也通过；但选中药品的原Arrow仍被列表Mask裁剪，不能签整项通过。R2复核原building包：n36为`common_icon_5_1`，原位置x54/y179、25×23，原按钮down态显示；`UIConsumableShopView.Refresh`选末药且显示详情。原列表overflow为Visible，箭头可延伸出176高cell。目标1.5倍下cell高264，完整箭头外延303；C07实际viewport264时箭头active但cull=true。此为真实原过程缺陷，非新增工具断言错误。

开发据此将商品区最小值从314（50+264）扩展至353（50+303），保留原图、坐标、比例和水平遮罩，固定前景链相应为1015。新候选须重新核真安全区完整箭头、商品与患者/任务边界；C07已有经济/业务证据不因布局重跑全链。C07失败原件及已通过子项均保留。

### H-R2-16：真实任务条遮挡患者倒计时

R在220748的`076-actual-inset-hospital-2400.png`离线复核发现，合法TaskVisible=true且患者125仍治疗时，Countdown矩形x53～209/y1591.27～1628.77完全落在任务条x33～500.925/y1551.27～1640.52内，Body底部也相交26像素。此前诊断exit0只核RoomSection mask，没有核任务条遮挡，不能代此项UI通过。原记录保留；在C08原生制作与冻结前集中修患者前景分配，并以真实任务可见、非空患者及多视口重新核可读性。

### H-D12：多英雄等待文字与任务/患者分区

开发集中核同区所有反馈时发现WaitingStatus原矩形x35～1045/y8～100与任务条x33～500.925/y35.75～125相交。其实际`RefreshPatients`按每名Waiting英雄用换行聚合，92高不能据最长单行宽度宣称完整显示全部文字。拟用同一作者原生生成右侧固定区域、纵向ScrollRect/RectMask2D及现Text content/ContentSizeFitter PreferredSize；保原25号正式字体、VM和全部原反馈，不新增runtime业务。原生制作报告须实测正式名字/理由的Unity TextGenerator高度，独立回归须验证真实多等待者及纵拖，不以静态TTF估算或单行样本自签。

### H-D13：同一患者实例跨尺寸的绝对随机位置

R提出保持同一活跃cell从2400切到1920真安全区，开发随即核实际`UIHospitalPatient.Bind`：原先将anchor固定0，只在Bind时按父宽高取一次绝对随机位置，父随机带缩小后不会随动。大屏高Y约103对短屏带高约59存在越界可能；这是源码推导，不伪称已发生一次实跑失败。

最小修复是在Bind仍只取两次原float Random.Range，但保存为归一同点anchor，anchoredPosition为0；朝向按anchor.x、原Y排序按anchor.y，因同父单调等价。没有重新绑定/重新抽随机值、适配Update或业务修改。原`UIConsumableShopView.AddHero`完整随机X/Y、右半翻转和Y排序语义沿用；归一锚点是本UGUI响应式画布的必要差异。同cell真resize和所有患者可读性仍须最终独立实跑。

### candidate08制作及规范阶段记录

C08正式native dry最初因作者的字体测量把CommonText.Context全当语言key而失败，TEXT_HOSPITAL_WAIT_HERO实为直接格式串。未写Prefab（仍C07 SHA4773a567...4305cba）；失败源码/报告保留在`candidate08-native-dry-failure01`。按真实CommonText.Get的int.TryParse语言ID/否则原Context规则修正后，native dry/write成功，真实Unity字体25号测七条高度203/单行最大宽450；含inactive、Outline/Shadow的native患者最低-41.775，所需floor168.275。

C08冻结后R3发现根修测量lambda的121列及赋值后缺空行两规范错误，已仅格式修复，不覆盖旧manifest。C08未交接、未被R接受、未Play，不签完成。最终另冻C09，并加入上述同cell归一位置窄修；原生资产不因纯格式重复制作，按实际源/资产差异和当前编译复核。

### C09最终独立关闭

H-R2-15和H-R2-16由[C09箭头/任务原片复核](acceptance/media-r2/CANDIDATE09-ARROW-TASK-MEDIA-R2.md)关闭：完整Arrow实际未cull，真实低左患者与任务条分离，六组实际视口完整。H-D12/H-D13由[C09等待/同实例往返/容量媒体](acceptance/media-r2/CANDIDATE09-WAITING-RESIZE-CAPACITY-MEDIA-R2.md)关闭：真实七等待者两种安全区各六次纵拖到末条，wholeSaved不变；同一实例/anchor四站2400full→1920safe→2400full→1920full保持，倒计时6/5/2/1秒自然推进；三Body/倒计时/Y排序与第四免费Full实际可见。

[R2最终签署](acceptance/media-r2/FINAL-UI-SIGNOFF-R2.md)及[R3最终规范签署](acceptance/code-r3/CANDIDATE09-CODE-SIGNOFF-R3.md)均passed，原生候选6820文件/6政策依赖零漂移，必需UI缺陷为空。三患者短片不代旧四人全完成经济，后者按未变Entity沿完整原链明确继承。早期失败、工具无效和采样边界均保留，不将旧局部成功拼成整套重跑。

最终逐项核证发现旧H08文字误将“未建/feature未开放”列进46条detached规则已执行范围，已纠正并实际补证。230318在合法未建源的真实前置Claimed/IsAvailable=true下执行Heal=false、候选全等；230346先以真实Claimed给未付正控制，再仅对隔离且已初始化的TaskCollection保留未领取输入，实际IsAvailable=false/Execute=false、候选全等。两例均同帧比较live Village、typed3和完整native7完全不变，不改live任务或制造正收据。

首225952是工具无效：旧档ExploreSave.dispatches合法缺省null，外部Fresh helper在进入Execute前盲Remove抛错。原失败及完整工具异常栈保留，外部清理改条件访问后同源通过；没有产品修复、没有伪造集合或任务。该失败轮及两个成功轮均正常停止并独立原档恢复，最终共62个闭合轮次；静态、无访问与直接Execute负例不再混签。

## candidate03制作中间轮撤回

此轮未正式交接，R未接受或运行Play，不能作为通过证据。第一次作者dry-run把字典data当数组，报JProperty错误，未写资源；保留`item-icons-authoring/candidate03/native-dry-run.json`。修正后首次遍历了共享物品表34行，超过医院实际13引用，且新增HashSet缺少using使后续编译失败，旧Editor程序集仍能响应请求。count13和当前程序集覆盖断言阻止了交付；R2独立记录见`media-r2/CANDIDATE03-WITHDRAWN-STATIC-R2.json`。编译请求返回不能代替Console与实际DLL覆盖证明。

宽导入改动22份meta后，先保存错误副本，再将Git原始blob与Windows checkout换行逐份计算SHA，仅接受与本轮candidate02实际冻结字节完全相同的原件，再字节精确恢复。没有生成或手工改写YAML/meta字段，也没有动玩家存档。原件在`client/Library/GameCLI/HospitalSystem/item-icons-authoring/candidate03-scope-recovery-retry/byte-exact-recovery.json`及两个备份目录。恢复后使用已证明覆盖当前源码的新程序集，只按正式医院Goods引用与配置GoldID导入13图，不改原有压缩选择。最终scope-audit证明资源delta严格只有医院2～6档10meta，无关文件逐字节零差异。

最终有效candidate04的原生dry/write与scope-audit位于`item-icons-authoring/candidate04-final`；`candidate04-final-author-compile.json`、`candidate04-final-author-console.json`、`candidate04-assembly-coverage.json`共同核当前编译/Console0。新增验证器在修复前以77002非Sprite明确失败，原件`configuration/pre-sprite-import-regression-failure.json`；修复后`configuration/candidate04-source-sprite-validation.json`通过。Native Sprite加载不是完整Player/Bundle构建或实际页面的替代，后两者按本轮实际验收范围标注。

## 其他保留的开发与工具记录

前两次编译的VList非泛型枚举误用和历史探针事件引用已修，第三次原生编译/Console0，原件在`client/Library/GameCLI/HospitalSystem/compile-first*`、`compile-second*`、`compile-third*`。编译发起响应不等于编译通过，使用配套Console和实际程序集/Play证明。

源表schema保存使无关SmallIconPath两处空字符串正规化为null，保留初始失败，已用本轮源备份仅修G33/G35并逐值证明其余不动。原件在`configuration/20261209-104600Z`。CommonText的旧dimension只影响stream读取范围，实际801行/新9文本均存在；官方导出与非stream类型读取已核，不重复插入。

独立早期工具适配失败（医院独立入口/实际EnterClick、外部observer旧名称）由R保留原件并每次精确恢复，不能算产品通过或凭此否定产品。

原来源描述已独立纠正：当前tbitem的六药材Jump.Desc实际为“商人”（不是先前口头“集市”），Id1022001一致；正式源表复用TEXT_AUCTION_NPC30226，不改原资料。来源仍经已交付商人/市场，未来材料没有实际offer则保持不可跳转。原空SmallIconPath在新增后续列后由现e2cs展开为内部空字符串，源表原值未变；完整校验逐项列出该导出归一化，不把其误报为物资/源表变更。
