# MW-026 第二章候选交接

## 当前候选04（布局关系修复后）

`candidate-review-04.json`，SHA256 `38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653`，5691文件。已交独立验收者`/root/chapter_two_acceptance_resume`；实现者不操作Unity及冻结文件。

R03：返回箭头按原比例保留底边距，footer按实际高度贴底。R04：两层可伸展背景使用原生纵向锚点，顶部跟随内容、底部跟随footer，保留1920基准关系，吸收额外高度。运行时业务代码无改动，原source资产与Calling时序不变；当前原生编译、Console、引用、Metadata证据在final04。

用户2026-12-03明确要求适配以锚点、伸缩关系和主要位置/交互正确为准，不逐分辨率逐像素细调。规则已记录在`research/ui-adaptation/ACCEPTANCE-RULES.md`，并同步产品Skill/制作流程/约定台账。独立验收按影响范围复用03已通过专项；1920/2400含safe作代表性画面和真实指针，中间2160/2340仅快速几何，不重复各尺寸完整业务。

04最终独立验收29/29通过：同一真正新档自然完成首章18+第二章5至60321，原影片实际播放与付费Stop/Play恢复、两章经济核账通过；没有缩减验收范围。用户保持Unity前台后原视频正常启动，未改产品或影片。首章相关事件兼容通过，原档恢复/Console/5691冻结终检通过，Unity已交回且Stop。当前报告在`acceptance/candidate04/REPORT.md`与`SUMMARY.json`，最终完整性在`final-integrity-after-fresh`，交付范围见DELIVERY.md。此前28/29快照保留，不改写历史。下方候选01～03交接保留为历史。

## 候选03历史交接（R02修复后）

`candidate-review-03.json`，SHA256 `05d055d34a5d68120a47c5768e72bdbafaa9120854fc53fe64e9fc4471276093`，5691文件。Unity已Stop、typed/native用户存档恢复一致；交独立复验者`/root/chapter_two_acceptance_resume`，实现者停止操作Unity/冻结文件。验收范围及B01未通过边界沿用下述02交接。

候选02因独立R02退回：原包两个Cylinder001分别为PathID `6061801242292332841`与`-6987001256673052433`，同名导出覆盖使爆光kuosan绑定错几何。既有collector新增显式`--mesh-identity-paths`，只有本轮六特效选用，旧调用保留原默认。两原网格分别导出、保留原字节和独立原生GUID；所有prefab原生重建，kuosan现在确切绑定负PathID。`verify_mesh_identity.py`核对两原OBJ SHA与实际资产，读取实际baokai prefab的kuosan.m_Mesh验证；结果在`client/Library/GameCLI/ChapterTwo/final03/mesh-identity.json`。未修改经济/任务/C#行为。

修复后正常完整Calling开发自测`runs/20261203-175123-calling-normal`通过，Console 0、用户原档恢复。当前编译/引用/Metadata与mesh证据在final03；C#同02未变，code-verification-final02及architecture-verification-final02可按源码哈希复用。01、02清单及独立R02原始证据均保留，不用历史通过覆盖当前候选。

## 候选02历史交接（2026-12-03 17:38）

`candidate-review-02.json`，SHA256 `432abef7db37e8c991df960f397e8a826e2415bd57f266a2bacd6b9e83649156`，5682文件。当前独立复验者`/root/chapter_two_acceptance_resume`。Unity已经Stop、用户typed与native原档恢复；实现者交还Unity及冻结文件，待缺陷退回后再修改。

相对01：恢复原Calling候选轮转、六原特效与灰度控制、原时序和跳过；首次special隐藏倍数/刷新；上部透3D世界，沿用可选facility事件、原镜头与HUD机制；任务实际进度/完成底图、原成本图标与按钮层级；Main Spine按原相机156PPU×1.5与目标100PPU换算到2.34；Calling独立使用原atlas补边BodyIcon，fill=None且保留0.7枢轴关系。品质背光在人物后，移动聚光在人物前。未增加抽取经济规则或MW-027。

完整第二章开发续玩`runs/20261203-170648-development`到60321通过；最终Calling正常/跳过/返回登录恢复为`runs/20261203-173426-calling-normal`、`173453-calling-skip`、`173507-calling-interrupt`，均保持扣一次、英雄139一次、pending结果不丢失。当前编译/Console/两页引用/Metadata原始证据在`client/Library/GameCLI/ChapterTwo/final02`；代码`code-verification-final02.json` passed、7项既有review；架构`architecture-verification-final02.json` passed、0 issue。开发自测不代替独立复验。

原资源研究`research/chapter-two-original/calling/README.md`，原bundle/依赖闭包、FGUI、12.205814678秒时序、相机5与234系数、BodyIcon atlas透明补边与偏移均有来源。未恢复的服务端概率和招募等级进度仍留空，未硬编码视频33.33%或0/10。结果页继续使用原已验图与实际碎片库存，不因Calling恢复而替换结果图。

独立必须复验H01/H02/E04/E05/H03、Home事件首章兼容与差异审计。原B01新档60112付费视频仍停第0帧，不能造完成或跳任务；正常重启、不同来源/输出、重编码均未解决。最新只读观察发现编辑器原生isApplicationActive=false，尽管Application.isFocused=true；**未取得前台对照，不能把它当已证实根因**。用户询问可否暂不处理，当前先完成第二章，B01保留incomplete，未获整体验收豁免。不能标MW-026 done或全部29项通过。

下方为候选01历史交接，冻结清单与旧证据保留，不作为02签收。

2026-12-03，当前为独立验收中，尚未完成签收。

候选：[candidate-review-01.json](candidate-review-01.json)，SHA256 `573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd`，5565份产品及制作输入文件。验收者为`/root/chapter_two_acceptance`，未参与产品实现。交接时Unity已Stop；开发方停止操作Unity和冻结文件，缺陷须退开发后重新冻结。

范围为医院真实收入领取、兄弟3032对话、原3029及type2哨子idle→sui、原表首次常规招募、101002有效集结、五项任务领奖及60321入口。原版哨子预制、Spine、Animator、粒子及招募门依赖已按同版manifest取得并校验；来源见[资源恢复记录](acceptance/resource-recovery-summary.json)。

常规首抽按原表81001×1、候选143/127/139、结果139执行。已拥有139、重复首抽及哨不足明确拒绝。未恢复的通用概率、重复英雄兑换、刷新、多倍、招募等级与升星规则不实施，可见未接操作提供反馈。首章本地已消耗83010，第二章没有客户端明确第二次扣除证据，保留原对话和动画且不伪造二次消费。

开发完整自测：`client/Library/GameCLI/ChapterTwo/runs/20261203-130652-development`。该自然首章尾档续玩从19110金币、真实待收50、81001×3，结束21200金币、待收0、81001×3、常规次数1；增量为经营收入50+五任务奖励2040，哨子任务奖+1与首抽-1相抵。这只是该存档的实测账目，不把50定义成固定医院奖励。

实际101002集结换位沿用原UI头像和换位按钮，同attempt，三路125/129/133变为125/133/129，行动次数3→2，战斗输入null、战斗房间0；通关集合仍仅101001。最后到chapter3/task60321，未点击第三章任务，不执行MW-027。

运行及Stop后Console均0 error，typed指纹与原生存档恢复一致。当前保护入口是`client/Library/GameCLI/ChapterTwo/active-protection.json`，archive SHA256 `f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c`。不得用旧ChapterOne active record覆盖当前账号。

编译、Console、源表导出、UGUI/Metadata、4张相关预制引用、全项目代码与架构检查的原始结果位于`client/Library/GameCLI/ChapterTwo`。代码passed/0 error，7项review均为已有人工边界：配置加载失败、Actor/Home输入、HomeScene必需引用、Task奖励接收方、“万”单位归属和非活动预处理分支。静态检查不代替业务和画面验收。

独立验收必须按[29项矩阵](acceptance/PLAN.md)执行新档首章→第二章、旧档续玩、重复/不足/异常/中断、集结身份与取消、实际5/15碎片、4高度/安全区及生命周期。当前候选不因开发自测而标done。全部required通过后才回填MW-026；MW-027保持planned；禁止提交、推送和发布。
