# MW-070 补齐第1轮 / 英雄总第4轮独立终稿

**结论：failed，已正式结束。** 不再操作Unity、不续跑、不增加目录。唯一Unity lease已归还root。候选为 `candidate-total-04.json`，SHA256 `6eac1af6125321e38e0e6e937bc2dc498b9d49bcf5b01eb9451775cf3ec3dab6`，9339文件；四个Session均为此同一候选、同一第4轮工具续证，未中途修改产品。旧069三轮与报告未改。

最终机器结论见 [VERDICT-TOTAL04.json](VERDICT-TOTAL04.json)，55项逐项归类见 [REVIEWED-CASES-TOTAL04.json](REVIEWED-CASES-TOTAL04.json)，三类清单见 [DEFECTS-TOTAL04.json](DEFECTS-TOTAL04.json)，所有证据路径与SHA见 [EVIDENCE-INDEX-TOTAL04.json](EVIDENCE-INDEX-TOTAL04.json)。原始case-results、失败、Console和原MP4均保留；reviewed账本不回写原失败。R02/R04只读复核既有观察数据后功能passed，原断言错误仍留档。

## 功能结论

实际招募已走合法旧六人→新动态招募、三/二/一候选完整Calling、单/三倍费用、重复/新获结果、获得层级、稀有弃池取消/确认/今日不提醒、pending完整Stop/Play与ACK、页面可见到期换池。其功能通过部分保留；主招募页面仍有三项独立可见产品缺陷，不能据功能passed签UI通过。

自然129链实际到账13次，每次60，总780，level1/star1。12份E01循环新增note之外，真实补给准备阶段、循环baseline前已有1胜，native trace从EXP0起记录所有13条首次出现。其他自然部署英雄也获得经验并有达到2级者，不能代替目标129链。第14胜、129首次升级、升级属性、其后129真实新战斗→结算→回城→重启均**blocked/incomplete**，不判生产EXP计算失败。

检查点为最后134930目录的 `natural-129-thirteen-real-wins-preferences.json`，与最终真实Capture `fixture-preferences.json`逐字节相同，SHA256 `3fcce62a66e95b7dfdb354b105437a09b67fab8f30462594ae37f8d78877a652`。同目录 `NATURAL-13-PROVENANCE.json` SHA256 `90d5fa55b18ea9dcdfedc8ac3a684ad432daaaed550522656f8d168c57cf39dd`列全13收据、native trace首次出现行/frame/时间、输入来源及文件哈希。该档为临时验收自然链，最终用户原档另已精确恢复。

145明确隔离合法拥有/材料/个人钱包输入下，真实Actor13/原模型20045医院付费50、同visit重启、HP712→1425、派遣离场与返回Waiting均发生；医院恢复反馈实际越界，因此B03整体failed。145地图实际部署被MapRoster越界阻断，不能签真实战斗通过。132/152/153构造阶段真实生产FreezeLearnedSkills缺ModelSkill异常，非反射工具异常。157实际已生成冻结子skill/play报告，但正式HUD绑定越界、0房间，无原生157播放通过。

B05独立数值消费者144/144通过，涵盖原27语义、8速度及109闭包准则；23触发、8条件、7结束、2叠加、18原修正属性及其他实际基础消费者逐分支有隔离输入。非自然互斥/驱散、未导入Play原字段投影均明确隔离；不是所有类型笛卡尔组合、不是native播放。历史686仅字段相等行数，不是运行用例。

B07四份旧v2/v3/v4报告与实际旧类型Capture基线及新v5狩猎通过。早期raw缺省字段经过旧068/069 Capture本来会补齐；原raw差异保留，不宣称原raw全JSON字节相同。仅displayHeight/DisplayHeight的浮点允许严格float32位相等，rawExact=false仍记录。070新增nullable orderVersion/speed不注入旧报告。

B11旧六人投射物状态trace确有rooms3、finished=true、typed-before==after；独立媒体实际看到Login画面，因此只保留状态旁证，**不签该段原生视觉回归通过**。后续132新代表/audio生产缺配置受阻，多动画/Hide/Lightning/157切精灵、倍率/重放、不重抽、音频samples推进/停止清理仍未闭合。

## 产品缺陷：集中修改后再验

独立媒体完整终稿 [UI-DYNAMIC-TOTAL04.md](UI-DYNAMIC-TOTAL04.md)记录六项：UI04-01主招募模型过大互相重叠并遮标签；02换池按钮断行、原文应单行“换一批”；03开页/换池瞬间白矩形；04实际145 MapRoster.Show:142越界；05实际145 HomeHospitalWorldView.BeginRecovery:158越界；06实际157 BattleFightHud.BindParty:181越界。

独立源码/序列化资产复核还确认七处必要并行目录缺新身份：MapRoster.modelIds、Gathering/Outcome/Hud.portraitKeys、Hospital/Inn.heroIds、EquipmentPurchase.resultHeroIds。MapRoster/Hospital/Hud有真实生产复现；其余为明确源码/资产缺口，不冒称均已自然运行。装备消费者index<0会warning后return，缺原获得反馈。ExploreEventDetail及Deployment相应145身份已存在，不列错。

六个隔离本尊代表132/152/153/155/158/161缺正式Model/ModelSkill，实际前三者构造已复现。五个必要原普攻Play2005202/2005302/2005502/2005802/2006102及155/161原普攻Projectile引用未闭合；132复用原30012，145/157已完整。修复必须本尊资源与原字段，不能改别人的模型/图片冒名。隔离代表不因此开放业务资格或自然拥有。

## 工具失败与证据缺口

模块导入、typed envelope、作者控件后缀/Horn owner、Domain Reload采集guard、Unity值结构循环序列化、CLI long数字绑定、旧pending/Quality断言、原Capture归一化基线、hospital NPC寻址和cold-Login前置的工具问题均保留原失败；有效修正只补同候选证据，无产品改动。最末E01制作按钮拒绝是未满足实际就绪谓词，见 [CLEAR-READY-TOTAL05.md](CLEAR-READY-TOTAL05.md)，不能凭一次pointer误判产品冷却bug。

收口指令到达时B11/B12已排队，仍重复触及已知生产阻断。我已向root明确承认该调度缺陷。第5轮需集中修依赖计划、执行前检查blocked，禁止无穷工具续证。早期Session仅记录Python源哈希而未完整复制；后续保存14/15份真实工具快照，不能事后重建冒称早期原快照。

首升链与受阻native消费者是缺证主体；href链接实字形、非链接、滚动遮挡、内外层返回、获得/预览/确认层级、尺寸/安全区往返的L02–L06代表已被独立媒体签可见过程通过，不等于全英雄全词条。没有音轨不能签听感，实际AudioSource/Clip/hash/调度/samples及清理旁证仍须对应未受阻原生代表补齐。

## 规范独立复核

已按规则实读原经验/招募/概率/Calling/Result/技能说明/链接命中/多动画/投射物/Lightning等原方法及目标框架重载；源机制与产品差异记录于SOURCE-READS及准备文件，原FUI Hero/Common实际解码25个相关组件、controller/gear/transition，见ORIGINAL-UI-READS。不是仅看资源清单或摘要签字。

Q03全项目337文件静态0error、10review及architecture0；这些只代表检查器范围。独立人工逐条复核9处null/异常分支与GamePlugin预处理：ReadConfigFiles缺资源false；Actor无效spawn拒绝；BattleEntry无选择Locked；MapCell null false；Explore消费无效Invalid；Home actors null false；Task receiver缺失MissingRewardReceiver；HomeScene必需引用缺失false；UIHero技能map缺省false。GamePlugin Editor本地配置分支有明确编译条件，player本地路径明确unsupported错误并返回false，bundle路径为正式主路径。新增描述Text保留原嵌套color与glyph bounds，href语义未替换。

编码/源机制重点复核完成；资源资格放行后七消费者目录及代表正式配置未闭合，实际生产异常破坏整链，故**交付规范整体验收failed**。不宣称人工逐行审完全部337文件，不以静态0error替代动态签收。

## 收尾与唯一最终轮

最终Session为 `20261213-134930-party-hero-completion-batch`，正常结束UTC2026-12-13T06:05:51.0796377Z。fresh `20261213-054907Z-current-user-protected/protection.json`的typed及完整7值namespace双镜像精确恢复；Stopped/unpaused，无active backup，候选9339项changed=[]。Console含本轮产品错误，保留原文，**不是Console0**。每次实际Session均独立fresh保护；初始保护及所有续证保护原文不覆盖。

第5轮影响建议见 [TOTAL05-IMPACT-PROPOSAL.json](TOTAL05-IMPACT-PROPOSAL.json)：31项失败/受影响，24项仅在相关源/配置/UI输入无变化时复用。root以新冻结候选diff最终确定范围；Q07必跑。第5轮从exact真实13胜typed检查点继续合法第14胜，保留材料、既有paid visit/deadline和dispatch，不注入经验、不挑seed、不重做13胜。首轮已结束，本报告不授权额外Play或预验。
