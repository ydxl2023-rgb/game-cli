# 新手六人招募修复独立验收

2026-12-07，R独立验收。候选01：6373文件，manifest SHA256 `2ee0bdac9b8227e07c1e21219cf4eca28e311955f645ba1e7de29202d6c28e4f`。R未参与产品实现，未修改产品代码/Excel/资产、任务数据库或执行Git提交/推送/发布。

**本批已批准的新手六人招募修复独立验收通过，overallAccepted=true；无未处理确认产品缺陷。** 业务、事务、原UI/动态媒体、完整重启、清理及最新用户档恢复分别有证据。各单项runner的`productAcceptancePassed=false`表示其声明范围，不是自动签收全产品。本结论不扩大为新档连续六章或完整服务器招募系统；最终总表见RUN-INDEX.json。

用户原档已完整恢复，仍在5-2、五名英雄、5个哨子；测试副本没有代替用户操作。该候选下用户下一次正常消耗1哨子将取得缺少的127，组成125/129/133/139/143/127六人。拥有六人不等于装备或部署六人：测试中部署仍5人、60540保持Active2/6，未自动装备或完成任务。

## 本次真实短链

唯一输入来自本轮最新停止档`RecruitStarterFix/20261207-135844-recruit-current-user-protected`，完整native七项，捕获时用户已Stopped，没有为采typed而启动Play。R从此生产native字符串精确解码派生测试输入，保存在Library验收区，tools仅留来源路径/哈希。未使用此前live观察、EquipmentPurchase档或1321/0857/184623作为恢复源；没有改任务、加哨子、补资源、选seed或重置随机结果。

运行：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261207-142515-party-recruit-starter-current-old-save`。原玩家停在铁匠附近，R沿现有Navigation/NavMesh角点用真实HomeScene摇杆指针走至60004，读取Horn实际射线后单次点击原气泡。没有PlaceAtResident、Warp、改position或伪造到达。

| 阶段 | 实际结果 | 独立核对 |
| --- | --- | --- |
| 抽前原页面 | count3、五人、哨子5；127为100.00%，143/139文字为空且各原勾背景/图标active | 原143/127/139卡顺序，实际First/Second/ThirdProbability、Image路径、active与Entity fraction对应 |
| 第一次真实Draw | 新127，0碎片，count4、哨子4；原灯光自然播放到127结果 | receipt `101f8003cb1e4c69bd993929aab249e8`；未确认前完整落盘，不靠动画回调发奖 |
| 保持结果完整Stop/Play | 未确认127原样恢复 | 前后**整份生产HomeVillage JSON**逐值相同，items/recruit/stream/receipt均不变，没有再次Draw或扣费 |
| 原结果确认 | 清本次pending展示字段；六人归属保留 | 原确认指针只ack精确receipt；三卡33.33%，三组零态勾关闭，无自动部署127 |
| 齐后一次真实Draw | 实际随机仍为127，按原规则+10片，count5、哨子3，英雄人数仍6 | receipt `5458a33e692844f185e59d90cf36b6c3`；未选结果或重启挑结果；自然原动画/结果及确认完成 |
| 原页面关闭/正常Return | 招募页退役，原Play立即Console error0；用户档恢复 | Runtime0/Login→typed/cache恢复→Stopped→完整native七项逐值相等、无活动backup |

`independent-whole-village-ledger-audit.json`逐份重算六个原始生产快照。第一笔仅改变recruit、items的哨子−1及原Commit按既有InitialGold500000初始化127个人钱包；该原配置、钱包机制和所有旧英雄余额均未改。第二笔仅改变recruit、哨子−1与31127碎片+10。两次确认仅清五个pending字段，其他整份村庄字段完全不变；税、铁匠、装备、玩家金币和旧收据均未因本修复改动。没有新增钱包或经济规则。

## 分离事务与精确复用

首轮运行`20261207-141844-party-recruit-starter-current-old-save`在真实抽取前执行7组有意义的实际`RecruitEntity.Call/GetCallProbability`分离候选；live archive前后相同。该轮随后入口工具失败，所以只保留其已闭合事务证据，不能把整轮当真实链通过。第二轮按同候选与同外部观察器精确复用该JSON，不重复执行。

| 分离输入 | 实际结果与判定 |
| --- | --- |
| seed0、初始125/129/133、count0 | 三次139→143→127，每次新英雄、无碎片，齐后重复仍10片 |
| seed4294967295、同初始输入 | 三次139→127→143，证明未硬编码后两名先后；齐后仍原重复规则 |
| count3、count19，各有125/129/133/139/143 | 下一次均127/100%，新英雄/0片，累计递增；不以三次门槛放回已拥有者 |
| 哨子不足、long.MaxValue累计 | 明确拒绝，整份候选JSON不变，随机流/收据不推进 |
| 旧rule1、空receipt的已提交pending139 | JSON完整往返原值保留，pending时新请求拒绝且无变化；不因本次新池重算结果 |

每次还核对同transaction、pending期间新transaction、确认夹具清展示后的旧transaction均拒绝；只读概率不修改候选/随机流。分离任务经实际Dispatch/TaskEntity.Restore构造，未注册第二生产实体、未Save/Commit，finally调用原TaskCollection.Destroy释放子任务。

上述两组seed只用于**声明分离边界**，不是生产随机流选择。真实142515使用135844原用户随机状态，不设置seed。首三次矩阵不是自然新档六章；本次没有重跑六章、历史33项或购装/资金专项。

只有首普通招募自动部署的13行HomeVillage机制与equipment04逐字节相同；本次实际补127后deployment仍完全相等，未扩成后续新英雄自动上阵。旧rule1兼容的新增证据是分离JSON/拒绝与未变化的生产ack源码审读；真实完整重启用的是本次新rule2结果，不冒称另跑了旧rule1界面。

## 原作依据与批准差异

原`tbglobal.HeroCallFirst`为Pool[143,127,139]、DrawHero139。`HeroProxy.UpdateCallPool`只把服务器ack.callPool权重归一、round到basis points；`RequestCallHero`的结果和下一池同样来自服务器。`UIHeroCallMainView.Refresh`逐卡传概率，`UICallHeroSpine.probability`正数显示F2%、零切call控制器1。原call1展示common_bg_4/common_icon_4_0，旧扁平导出丢失的六个图节点本轮按原坐标补回。

客户端证据不能证明服务端后两名固定顺序。本次采用用户明确纠正的本地规则：首139保留，三候选未齐前只在实际未拥有者中按原20权重抽取，齐后恢复20/20/20与原重复10片。没有新候选、保底次数、哨子价格、赠送、退款或商城扩展。新结果记录ruleVersion2，已提交旧结果保持原值。

Entity与UI共享GetAvailableCallRules；Widget只格式化同一fraction并切原零态标记，没有第二抽样规则。沿现HomeVillage唯一Snapshot/Commit、稳定transaction/精确ack和原RecruitCallingView生命周期；没有新存档、loader、取消代次或轮询器。

## 源码、配置、原生制作与覆盖限制

相对equipment04只有7个正式文件变化，无增删：RecruitEntity、RecruitSystem、UIRecruitCall、VMRecruitCall、MiniwowRecruitTransactionProbe、原MiniwowChapterSetup、UIRecruitCall.prefab。源Excel及RecruitHero/Step/Result正式导出、成本/名单/权重、HomeVillage、初始钱包、首抽部署、税金与战报机制均精确未变。故本次不导表、不重复以前未受影响能力。旧Probe只纠正“齐后重复”的分离输入为三名均拥有；历史原始证据不重写。

R从HEAD取得的旧UIRecruitCall.prefab原字节SHA与equipment04清单相同。旧371个Unity对象全保留，新401个；三个原概率Text仅改语义名，其RectTransform、Text、CanvasRenderer（含字体/尺寸/位置）逐字节相等，见STATIC-PREFAB-DELTA.json。原prefab GUID仍`cec31944fb0cd3946bdc3e6a16d25972`。原生制作输出32/32 VM绑定成功，使用原MiniwowChapterSetup.Poll请求路径；没有手写YAML或生成绑定代码。

M原始Code172份、Architecture221份/11系统、Unity最终编译及交接前Console0分别复核并索引。runtime代码静态检查不完整覆盖Editor/反射分支，手工方法review另列SOURCE-REVIEW-FINAL.json；不能称全量Inspector目视。development漂移仍stale559/196，未刷新基线，不把库存当全文审阅。

本轮真UI覆盖1080×1920的“仅缺127/齐后三人池”，初始139与两未取得50%的概率由真实分离API及同一绑定/格式源码支持，未另安装初期档截图。没有机械新跑全尺寸矩阵、六章或Player构建；旧字体/几何与全局Canvas资源精确复用，不把旧截图改称本轮每尺寸实跑。

## 独立动态媒体

未参与实现的R-media复核3段录像，均先scan并读取全片聚合图/文本索引，再对2处必要区间inspect。原raw-manifest逐帧SHA核对、真实frames.tsv时间戳VFR编码、仅vflip供观看；原捕获字节保留。首次片约13.04秒/232帧、pending确认约2.60秒/45帧、齐后重复约13.68秒/246帧；编码源均720×1280，不能从视频冒称1080像素测量。

可见过程包括逐卡灯光→中心金光/光柱→127原结果；重启后的结果确认→木门过渡→三卡页面；重复片也自然播放原动画/结果、确认后返回页面，没有直接略过表现。首片timeline#01字样太小，只升级取0秒1帧解决明确读字缺口，100.00%与两原勾均完整可见。勾的位置为原卡顶部居中，不改称右上；原生1080宽`actual-complete-starter-pool.png`三项33.33%完整且无勾。

媒体范围内未发现新增确认视觉缺陷。实际归属、扣费、收据/随机流与精确重启不重抽依R生产JSON/账本，不从压缩图推断。媒体没有Inspector或额外全尺寸操作；原生PNG补足文字清晰度，但不把视频缩略图当原生测量。路径、scan/inspect/frame原因及原始SHA见media-review/REPORT.md、INDEX.json。

## 原始工具失败与最新原档恢复

- 141844旧通用helper直接点击画幅外Horn，30秒内多次返回false，未命中任何业务；完整恢复后改为现有真实摇杆走路、就绪射线→单次点击。不是招募算法缺陷，不把该轮真实链计通过。
- 多次完整域切换的Missing/invalid token原样留在unity.jsonl；仅恢复只读桥，没有重发Draw/确认。正确尺寸不重复AddCustomSize。
- 外部准备r01脚本曾因强制manifest参数带入旧equipment04清单，仅作编译参考，非本批候选；r02明确preparationOnly后重编，最终candidate01观察器再以本批manifest重编通过。原记录及PREPARATION-COMPILE.json保留。
- M的保护目录重名冲突、不支持的--report及Stopped误用Play-only call均由TOOL-FAILURES.json留原失败，最终正确原生Poll制作结果另验。工具失败均不计产品通过。

R最终独立只读核验于`2026-12-07T06:35:06Z`：Stopped/unpaused、6373逐文件完全匹配、完整native七项精确等于最新135844源、双备份SHA均`3c8c594383dae0e35b1df107cb6efc9c5427cb32ad9dc66060c94c4536578169`、无活动MW024 backup。源namespace SHA`65d232fc2fc434950abc93dbda811719bb35d9015cacdfdf7ec6d5ac354dcfc1`；派生输入SHA`10f409aefde2df54f94918a77538315bac224f043cc507e42caf4007076746fe`。

见FINAL-STATE.json。完整native及实际测试输入留在`client/Library/GameCLI/RecruitStarterFix/acceptance`，不把原始用户备份作为tools正式交付。两轮恢复均重新逐值核对同一最新源；测试续档没有覆盖用户进度。M的终检另行留证，不替代R上述独立原始核验。
