# MW-065 医院交付记录

2026-12-10后续布局增量已完成：医院与旅店的不足整排居中及原间距按原作修正，独立10/10、30实际尺寸case通过，见[对齐交付](../consumable-alignment/DELIVERY.md)。本文candidate09及48项签字保留其原时点含义，不用旧hash替代本次布局候选；业务规则未改。

2026-12-09。**完整医院 MW-065 已交付并标为 done，最终 candidate09 独立验收48/48通过，必需缺陷0。** 功能R、原过程/UI与人工风格R2、规范R3三类签字齐全；62个闭合测试轮次均恢复本轮原档，主Agent最后只读复核通过。

[最终独立验收](acceptance/FINAL-ACCEPTANCE-R.md) · [48项矩阵](acceptance/MATRIX-R.md) · [原始证据索引](acceptance/FINAL-EVIDENCE-INDEX-R.json) · [缺陷闭环](DEFECTS.md)。最终验收机器报告SHA256为`6d358d9e3bfbd57ec7e04f29c8fd1a32acfe9cea95e538fca657e87ca4d990c6`。

本轮交付边界是完整医院，供后续区域探索复用；不包含狩猎、完整区域探索、墓地或批量章节。研究起点 HEAD 为 `2dff1db267cb2ac656acf1f73d04632cfff99708`，保留原工作区及旅店、集结、购装、税等已有成果，无 Git 提交、推送或发布。

## 实现和配置

- 医院1～200级、1050条原顺序商品、六档药材/药品、升级费用和条件、本人最终价、减时、容量3，最高级保留0秒服务。
- 逐英雄真实等待、预留、到达复核、本人付款和耗药、治疗截止、出院与后续行动；收入和领取沿现村庄聚合事务和收据。
- 手动即时1:1；自动每3秒一批，按原配方顺序逐种补至10，开关持久，关页继续，退出不追产。表现回调不二次提交经济。
- 原医院页面、Spine、药品/药材图、患者身份及计时、独立飞料、缺料物品泡及真实来源；医院三挂点、原行为泡与独立金币/健康反馈。
- 唯一健康仍为主英雄整数 `healthPercent` 和其他英雄 `recruit.health`，上限100；医院不恢复行动力，不复活死亡英雄，不新建钱包或库存。

原机制与必要差异见 [MECHANISMS.md](MECHANISMS.md)、[UI-MECHANISMS.md](UI-MECHANISMS.md)，事务、健康精度、动作、迁移和后继配置边界见 [RECOVERY-CONTRACT.md](RECOVERY-CONTRACT.md)。批准的差异包括六档恢复5/5/15/50/80/100、自动规则、现有即时制作和整数百分比适配；不将这些称为已还原的原服务端实现。

源Excel先于正式导出，入口为 `tools/town/export-scene-config.ps1`。完整校验见 [configuration/verify_export.py](configuration/verify_export.py)，正式原生制作入口为 `tools/hospital-ui/install-complete-ui.ps1` 和 `MiniwowHospitalWorldSetup` 的停止态请求队列。没有手写Unity YAML/meta。升级61428及未来MapId门禁仍读取既有唯一地区接口，未交付自然来源继续锁定。

制作入口先按医院Goods和配置GoldID选13个实际引用图，正式单Sprite导入、原生加载并记录PNG/GUID保留。共享物品表含34行，不得全表改写；有效修复资源范围仅医院二至六档10meta。PNG存在和SHA一致不能代替实际Sprite加载，candidate02容量轮曾因此失败；撤回中间轮、精确恢复无关设置及重新编译记录均保留在缺陷文档。

价格精确判据为实际Unity/Mono的原Mathf表达式。R在candidate02内独立核200级/1050条，全部与实际报价一致；Python逐步float32预览有7条半值差异，作为预览边界保留，不能代替Native实付期待，详见机制记录。

后续可以在现有机制内配置等级、原商品、价格、减时、容量、配方及资源；新增机制、任意战斗HP精度或死亡链需要另行研究与交付。高等级和未来药材的声明验收输入不能证明自然获得能力。

|能力|当前支持及配置边界|
|---|---|
|医院等级|60018的1～200级、1050条有序Goods、200组费用与21条件；原建造/升级时间0|
|药材和药品|77001～77006→77101～77106，逐配方1:1；来源Jump、原图、品质及Tier读取正式配置|
|服务效果|1～5档按5/15/50/80/100尾对齐；六档5/5/15/50/80/100；按实际缺口封顶100，不增加行动力|
|价格、减时、名额|原Native RoundToInt表达式；Time−CutSeconds保留0；当前200级PeopleNum均3，原第4真实等待；读取各级配置而非首级写死|
|生产|手动即时提交、原3秒进度/0.5秒独立飞料；自动配置目标10/批次3秒，在线单工作、原顺序、缺料暂停、退出不追产|
|已有英雄|原生世界绑定125/129/133/143/127/139/138，按实际拥有身份和本人钱包服务；新增英雄需沿既有Hero、模型和场景绑定接入|
|自然来源和升级门禁|首档有实际商人offer；其余档位未宣称自然药材来源已交付。11级仍依61428，后继MapId按唯一地区接口保持实际锁定；声明高等级不等于自然升级|
|保存|同一原村庄存档内服务、生产开关/工作、计数和收据；无新增PlayerPrefs业务键；旧主健康/已付deadline、全局旧crafts按契约迁移|

## 候选与验收证据

|范围|当前证据与状态|
|---|---|
|early01|早期集成，实际材料列表裁切失败；保留失败和工具无效轮次，不签完整通过|
|early02|合法材料真实制作、声明非主伤员129完整治疗并再次探索子链通过；仅是早期证据，不代最终主/非主链|
|candidate01|早期冻结，后由后续候选替代；`client/Library/GameCLI/HospitalSystem/candidate01/manifest.json`，6819文件，SHA256 `cd9bd3062cec9c1cbdbdaf03c088451ad39b270076d04c18c7e53330d1fafafa`；阶段功能、媒体和代码审阅原件保留，不签最终完整通过|
|candidate02|阶段候选；`client/Library/GameCLI/HospitalSystem/candidate02/manifest.json`，6819文件，SHA256 `ec3b0798d6e91e381a51b5ea86ed28732165fbd74c04537eb894bcc678f13cbb`；只修Editor空行和UIHospital实际Unref清理路径，资产/配置/业务未变；真实主/非主链等按后续严格差分继承|
|candidate03|制作中间轮撤回，未交接/未接受/未Play，不作为通过证据；共享表宽导入与旧程序集问题已保留和恢复|
|candidate04|修复多档资源的阶段候选，后由candidate05替代；`client/Library/GameCLI/HospitalSystem/candidate04/manifest.json`，6820文件，SHA256 `0aceecca72ea4a1dce683c7ef7376dff51f9b9faa1cc82354d73c67b82d01549`；严格15路径delta：10医院图标meta、作者及4制作/验证文件。相对candidate02业务C#/Excel/PNG/Prefab/Scene/包/政策依赖不变，独立验收继续|
|candidate05|阶段候选；`client/Library/GameCLI/HospitalSystem/candidate05/manifest.json`，6820文件，SHA256 `0fbd496122bd06187465ee7dbf2fc31ee587c16a117a5060b7d5a48e4002f6d3`。相对candidate04严格7路径：医院世界显示边界/原生CanvasGroup和Editor空行；规范已独立签，原Inn世界气泡透页仍失败，后由candidate06替代|
|candidate06|阶段候选；`client/Library/GameCLI/HospitalSystem/candidate06/manifest.json`，6820文件，SHA256 `2f9364eef9cef7a978b19e10f417ef105e1676c488091f57e5e2fc89ccfd9b42`。三反馈根层级已独立关闭，核心/生命周期及材料等均留据；真实1920安全区价格裁剪失败，后由candidate07修复|
|candidate07|阶段候选；`client/Library/GameCLI/HospitalSystem/candidate07/manifest.json`，6820文件，SHA256 `84050d88e3a3852ec332ff77545a17197e851785661495d6a1535b05e8bf0042`。相对06仅医院作者/布局JSON/主Prefab三路径，全部runtime、VM、Excel、PNG、cell、bubble、Scene、包与政策不变。价格和患者Mask已修，原选择箭头裁剪与任务条遮挡倒计时当时失败，后由09集中关闭；不把此阶段签成整页通过|
|candidate08|原生修复制作阶段，未交接/未被R接受/未Play。原生dry首次文案测量错误已保留；修后dry/write成功，冻结后独立Editor规范发现两格式error。保留manifest `a656e6ac9d988d4e95cdeaca3bfd8a3a6f56642bc5a3e223081a66933f3f3fff`及失败，后由09替代|
|candidate09|最终签收候选；`client/Library/GameCLI/HospitalSystem/candidate09/manifest.json`，6820文件，SHA256 `d7355a07b9f2b59d9dfcbb8354e0818e98364c4e61c66a44ab20af783b538d81`。相对07严格作者/主Prefab/患者UI三路径；Entity/System/VM/Excel/素材/cells/bubble/Scene/包与6项政策不变。303商品外延、患者避任务floor168.275、原字号七等待纵滚、同患者四站尺寸往返和当前3+1 UI均独立通过；未变经济按精确差分继承|
|完整功能|独立R的 [最终报告](acceptance/FINAL-ACCEPTANCE-R.md) / [MATRIX-R.md](acceptance/MATRIX-R.md) passed，48/48；最终逐项核证另补未建/功能未开放直接Execute负例，原失败和工具无效轮保留|
|原过程/UI动态|独立R2 [最终签署](acceptance/media-r2/FINAL-UI-SIGNOFF-R2.md) passed；C09八段实际审片，原始帧不修改，衍生视频垂直校正单独记录，原风格/实际人工阅读及采样边界明确|
|规范/架构/配置|[candidate09独立规范签署](acceptance/code-r3/CANDIDATE09-CODE-SIGNOFF-R3.md) passed；独立6820+6哈希零差，当前全项目237/Hospital16/architecture288及额外Editor2均0error、全部报告sourceSHA相符。真实主Prefab/31Metadata/新滚动区和05/06 Scene逐record差分含stripped摇杆核对保留；不代功能/UI签字|
|缺陷闭环|[DEFECTS.md](DEFECTS.md) 及独立R缺陷；开发修复不代独立签字|

最终报告已分别签署合法首章主英雄治疗→60105实际探索/领取，以及声明最小健康输入的非主英雄完整消费→再次探索链。容量3+1、六档、自动、重启/卸载、等待唤醒、收入和竞争等均按完整矩阵逐项通过；最终证据索引含1154项，原始媒体各专题另存逐文件hash。

输入性质已分别留据：主英雄链沿合法首招历史检查点继续，真实修复医院、购买首档草药、制作、本人支付、治疗、领取60103/60104并真实探索/领取60105；没有声称本轮从零开场。非主129沿实际已拥有英雄及原钱包/库存，仅声明健康50的最小伤员输入，实际耗药/本人付50、收入50、恢复50到100、出院、原旅店休息并再次Departing；没有声称自然狩猎受伤。原件分别为195103医院主链、195257非主链，最终候选按明确业务/配置未变与显示边界复验继承，见独立矩阵。

其他声明输入仅用于未来等级/原料、健康或机制边界，不伪造拥有英雄、本人钱、成品、任务领取、交易收据或派遣seed。NoGold专项用138原18本人币，经实际采集/随机战斗净得51、交税后真实付50，玩家币不代付；自动原顺序59批的3秒工作、退出无追产、付费卸载/重启保持deadline等各有独立实际记录。六种同帧提交次序的反射分层证明只签实体串行事务守恒，不冒称三个世界行为自然同帧。

本次验收平台为实际Unity Editor/Mono、原生AssetDatabase/UGUI及本机真实Game View。Player、真机和Bundle构建未执行，不属于上述加载与数值签字；当前整数百分比也不能无损代表未来任意战斗原始HP。

## 用户原档和任务收口

本轮保护的是当时最新完整Unity原生命名空间7值及typed业务3键，双备份和哈希与测试检查点分开。保护源为 `client/Library/GameCLI/HospitalSystem/20261209-110704Z-current-user-protected/protection.json` 及镜像，native规范化SHA256 `6349b6d1dc7514ccb55e3eaeac48f5bf1fdeb947cfde99bbf6c83ee25ee6f6ea`。62个闭合轮次均先正常退出持久化，再恢复此保护并逐名称/类型/值及双副本hash核对，包含失败和工具无效轮。

最终独立恢复报告为`client/Library/GameCLI/HospitalSystem/acceptance/candidate09-independent-final-state-r02.json`（SHA256 `6209e66dbb7c47a4fc44487712b840a9ba139d5e0ee1210c5a878e84018e9c38`）。主Agent在租约归还后直接只读Registry、typed解码、三组备份镜像、6820文件及6政策并查询Editor status，全部通过：`client/Library/GameCLI/HospitalSystem/acceptance/final-root-readonly-audit.json`（SHA256 `a4d5d9f25c076294a102dd571e5fcb438db4418c958d5d0cbd1163f48557caf2`）。当前Stopped、未暂停/无Play转换、无activeBackup或pending请求；最后没有重新Play。

MW-065在上述所有必需项、三签和最后只读复核通过后，使用[完成守卫](complete-task.mjs)校验当前definition `5430f333aeea1173d0d52aefefef82d4a159096ac7fdfcf48a14fa3f27c3f066`并以单工单事务标done，保留原历史和completion_evidence。前后状态/报告SHA留在`client/Library/GameCLI/HospitalSystem/task065-closeout.json`，不在该事务修改旧工单。

MW-019的制作三条判据、MW-020的60104及60105三条判据已分别按各自原定义和独立证据收口为done，保留旧历史；见[历史工单独立报告](acceptance/OLD-MW019-MW020-INDEPENDENT-R.md)，实际逐工单事务记录为`client/Library/GameCLI/HospitalSystem/historical-task-closeout.json`。它们不代MW-065签字，也不代表完整区域探索已交付。最终定义check65项的missing/changed/dangling均为空，原件`client/Library/GameCLI/HospitalSystem/taskdb-final-definition-check.json`。MW-064/旧022、MW-032/033复用已有完成成果。

三个工单的最终数据库读取分别保存为`client/Library/GameCLI/HospitalSystem/task019-final-readback.json`、`task020-final-readback.json`、`task065-final-readback.json`，状态均done且definition SHA未变。收口只更新文档和开发任务数据库，最终冻结源未变，HEAD仍为本轮起点。

医院完整交付后本轮结束；没有开始狩猎、完整区域探索、墓地或批量章节，也没有Git提交、推送、发布、真实支付或原作线上服务调用。
