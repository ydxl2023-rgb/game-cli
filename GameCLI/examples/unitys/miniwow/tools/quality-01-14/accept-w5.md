# 第五轮独立验收 · 装备、技能与服务开页

2026-12-15。仅复读冻结代码、原件、配置、账本、CLI 结果和本地录像。独立报价测试写入专用系统临时目录。未启动 Unity、读写运行库、改动产品或签署本人实现的世界排版。

## 冻结、架构与 Console

复算 Continuous/qa5b-core.json 的 SHA256 为 34e31f23ac6a7e26bb53f5d8971bf14b060f7d142762b07ac8225ae57ce2eb24。12939 条文件逐一重算，无 SHA256 差异。核 Library/GameCLI/Quality 下 architecturedev5d.json 的 oathx-architecture/1 报 passed，518 文件 18 系统、无 issue。codedev5d.json 的 project-handwritten 417 文件 8984 成员均有文档，passed。仅认可各自规则范围，不能推导所有编辑器脚本无风格告警。consoleqa5b.json、下述商店片入场前、进 Play 后及 final-console 的 error 过滤均为 0，未据此推定无 warning。

## Q10 隔离测试通过，章节真实补料未证

- 读完 CheckQuote.cs 后将 quote-r5.ps1 的工作目录仅在内存中替换为 %TEMP%/quote-w5-a272d737bfd14116bc1247c49d7758d8，脚本目录实路径不变。pwsh.exe 独立编译执行，使用既有 Assembly-CSharp.dll，SHA256 9BE101F01DA6080B47360497291E44D8C715B35FCECCFF28FBD94B7D04358565。输出 PASS total=196 eligible=12 refused=168。12 条正价配方缺 12 份时各为 1200，材料 76055/76077/76078/76079；覆盖纸数、差一份、数量变化、库存满、缺钻、报价快照失效、店铺与取消。拒绝路径比对整个村庄序列化前后相等。未调用有效 Supply 成交，未运行真实按钮或存档。
- BlacksmithEntity 268–269 按 TierFormula 和图纸库存筛选，Operations 87–107 的 Quote 先核资格、库存，再计正价差额；135–154 的 Supply 复算并逐项比对。BlacksmithSystem 602–605 仅在有报价时打开。独立复跑 quote_sources.py 扫到历史 checkpoints 506/506 有可读库存，正数目标图纸 0。目标 110301–305、110311、110321、410401–405 只在 Cost、Enhance、Recipe、Shop 四表出现。没有在第 1–14 章找到合法来源；这不能覆盖未来发放或证明任意账号绝无图纸。5b-store 52.2–54.4 的普通打造页及取消不计补料验收。

## Q20 正常交易提示通过，治疗和休息另验

原 Zombie/UIEquipmentDealView 346–369 在成交后关闭交易页，按休息、治疗和死亡状态发独立 UIUtils.Tips；普通成交额外提示属于产品行为。forge-tip-dev5a-verify.json 原生复核 UIBlacksmith 的整段运动上、下界距顶 339.5 和 626，Header 650、Recommendation 730，差异 0→0。

- qa5b-store/20261215-133651-02f9f353，duration 和 restoration 齐，exactNamespace、exactTyped 均真，backupActive 为假，recordingPids 空。139.367 秒是运行时长，录制源片 61.043 秒，444×790，1465 帧。MP4 SHA256 110735434d3f15757c7cfd089529514eac4c09b1e0148fc1b1574c4ecc092f92。封片后本地 analyze-video deep/ui-motion 213925，先通览三张整屏时间图与索引，再核 29.70–32.85、33.8–37.8。29–33 秒相邻录制帧最大间隔约 48.2 ms。
- 30.529 仍在交易页，30.66 全帧“英雄正在前往柜台购买装备”清晰，条约 y194–231，Lv.3 炼金商店条约 y266 起，推荐行 y299 起。32.36 已上浮淡出，32.6 消失，未见与商店头、推荐行及英雄列表重叠。第一行英雄被裁是 RevealEquipmentRow 后列表滚动状态，不能归因为提示遮挡。
- native.jsonl 可核 143 的 DealClick 与 DealButton 双击。trade-60003-counter.jsonl 记录 purchaseId 3acf5abb41a94843900e6d520a3d85fa 从 committed=false 变 true，装备 20、旧 31、配方 110121、价格 185；transactions 的 collected-rings 记 70001 增 185，未冒充 newReceipts 非空。只签本次普通路径。

## Q24 静态通过，动态待片

复读 UISkillDetailCom、独立调用只读 plan 解析原 hero_fui 的 SkillDetailCom 名称 GearColor，按 tbheroskill.Quality.value 和技能 ID 联查实装工作簿、bytes。570/570 吻合，品质 2/3/4/5 分别 206/70/119/175。delta 中三件实装后 SHA256 均吻合。五个 prefab 的 skillTitle 逐项转 8 位颜色，均为 #fff5e4、#4fec18、#01d0ff、#fe4ef1、#ffa627。五处均调 SetQuality(skill.Quality)，实现为 colors[quality−1]。这不代替真实点击、断句和不同技能画面的核验。

## Q25 静态通过，动态待片

原 BuildingInteractiveModule 474–477 的旅店和医院统一进 ConsumableShopPage。复读目标 UISystem.NotifyOpenWidget，Active、交互恢复、显示通知之后才回调。HospitalSystem.OnHospitalOpened 有效 widget 先 Invalidate 再发 10006 visible=true，InnSystem.OnOpened 先匹配请求和 RefreshInn 再发 10007；空回调进入失败分支。仍需在开页前后逐帧核实入口、HUD 和目标页真实交接，商店片不代签。

## QA5B 招募片与 Q24

- quality-qa5b-door/20261215-133912-0be392fc，恢复双 exact，无活动备份或录制残留；final-console error 为 0。源片 SHA256 ac8d7b60f485cf76d238a0315583ae30ed7e272e975c2b1108572cae1535778b，444×790，3867 帧，161.125 秒。封片后本地 deep/ui-motion 214331 通览六张时间图与索引，再查 70–77.6、79.6–86.2、88.4–92、92–97.8、108.4–111.8、111.8–117.5、120.7–127.5、130.6–137.4 与 140.4–155.6 秒。
- UIRecruitCall.ShowSkill 按 MaxStar、HeroSkillMap[heroId × 1000 + star]、技能 ID 取该槽标题色。首池 133、141、125 均三绿。刷新后 137 三绿、143 的 1430401、1430302 蓝而 1430303 绿，133 三绿。18 次人物技能均有 accepted、dispatched 及相应图标、等级和标题，16 绿 2 蓝，与实装和原件相符。121.6 秒圣光惠泽为蓝。无紫、橙、品质 1 或其他四页动态覆盖。
- skill-hits 的输入时间依 capture clock 对齐，四个实际命中均为 BubbleDescription，sent=true。90.052 和 93.620 命中 Buff_9，90.6 和 94.2 全帧均为护甲提升 10%、最多 5 层。109.934 和 113.355 命中 Buff_1，110.4、114.1 为按攻击力计算伤害的灼烧说明。LinkDismissClick 分别在 91.41、94.86、111.18、114.59 左右返回原技能，BubbleDismissClick 约 91.80、95.25、111.55、114.97 退到预览。6 次 CandidatePreviewCloseClick 退人物，逐层返回未跳页。这些是 EventSystem 实际命中回执与画面互证，时间为视频秒近似。
- **滚动未证**。89.5 秒沉重打击、109.2 秒灼魂之焰升级区第 4 级末行在视口外，正文还出现逗号或 % 位于行首。原样文本与自动折行不能证明滚动可读。SkillHitReview 命中链接后先返回，才有未命中时的滚动分支；本片 4 link、14 none、0 scroll。不能从未执行滚轮推断控件失灵，也不能签滚动及全部断句通过。需另测 125、137 首技能 FollowingEffects。
- checkpoints 2→3 与 4→5 的 recruit 对象各自全等。刷新 17→18，免费 3→2，fd158eaa0dcb4d1189f511c3a3052ac4 记 costCount=0。140.69 左右 DrawClick 后依次轮亮、聚焦左位、出结算，152.62 左右退结果。checkpoint 6 的 79e25ff798d4488c90e2eb8a2bae4e77 记 137 已持有、一倍、81001 ×1、碎片 10、经验 +1，regularCount 18→19，transactions 对应 81001 −1、31137 +10。7 只清理待展示字段，保留回执。标题、链接及回退通过，整项保留滚动缺口。

## QA5B 医院片与 Q20、Q25

- quality-qa5b-service/20261215-134314-de959d38，恢复双 exact、无活动备份，三次 Console error 均 0。MP4 SHA256 29535f65c8c4ea9adc9ccd0b875acce752c3e140d200f05cdde72ba4e8832374，62.012 秒。本地 deep/ui-motion 214556 先通览三张时间图和索引，复查 21.60–22.44、22.50–23.05、42.35–44.90 及切换相邻帧。
- Q25 原空景本次未复现。编号从零起，F531 22.131055 有入口、人数字样和 HUD，F532 22.179057 医院主体已出现；F546 22.755141 医院自动生产已勾，F547 22.802151 直接回完整主城。**另见首帧原料花图标迟到**，F532 已有 57 数量，F533 22.210063 才有花，约 31 ms。与整页交接分列，不能签所有资源首帧到齐。
- Q20 治疗路径通过。42.96 全帧“英雄正在治疗，稍后会自动前往”，在商店标题及推荐行上方；44.37 上移淡出，无重叠。011 pointer 真实 DealButton 20，012 hero 143，visit 15f37785fb7840e79ac43c717a037c30 的 start 639329391138039912 < 点击 639329391146062014 < observed 639329391147188675 < deadline 639329391175481784。014 回执同 visit，purchase b26580e7e4674f519a1987a5336ceed6。patient-counter 约 42.554 未扣钱，50.060 committed，HP 497→1324，个人 499986→499801，戒指 31→20，60003 店收入 0→185、110121 售出 5→6。这一段证明店内入账，不计村庄收款。


## QA5B 旅店片与 Q20、Q25

- quality-qa5b-inn/20261215-134537-ae3cb926，恢复双 exact、无活动备份和录制残留，三次 Console error 均 0。MP4 SHA256 aa890caddd1d4f97be2934c2152730e9942722024532785730a921305b75e263，444×790，2071 帧，86.298 秒。封片后本地 deep/ui-motion 214902 通览三张时间图和索引，再核 22.55–23.60、49.40–50.40、66.55–68.95、69.15–69.55 及切换相邻帧。
- Q25 医院 F545→546（22.719063→22.750403），返回 F562→563；旅店 F1188→1189（49.503803→49.550781），返回 F1204→1205（50.172619→50.220133）。入口和主城 HUD 直至打开前一帧仍可见，下一帧已是目标页面，未插空景。本片医院花和旅店鱼首帧均可见。上段 service 的一帧延迟独立保留。另记 49.503803 主城右侧两条“我破产了”与集市等右栏交叠，由世界专项复核。
- Q20 休息路径通过。67.13 全帧“英雄正在休息，稍后会自动前往”，68.51 上移淡出未遮标题或推荐。progress 的 127 在 639329392803419628 和 639329392811449425 同为 visit af015a76a91e4133948fb28c32c9c605，phase=3、已付 17、产品 77111；两记录夹住 DealButton 20 的 639329392810054975，均在 639329392801784290 至 639329392841784290 的实际 Dining 时间内。014 与 patient-counter 交叉核对 purchase 9105f3ae5005460ba8f71c0f3f8401b4，66.668 秒仅预约，74.519 秒 committed，个人 499347→499162，戒指 21→20，店 60003 收入 0→185。普通、治疗、休息三条提示均已补齐。

## QA5C 滚轮补验及最终边界

- quality-qa5c-wheel/20261215-134834-a7e9db72，qa5c-core 与 qa5b-core 的文件清单及摘要相同，三次 Console error 均 0。恢复双 exact，无活动备份及录制残留。MP4 SHA256 d78a353bc15e1e46c00c51b19412e66dea82882348ea2fd06f01bdb421c027f2，48.680 秒。本地 deep/ui-motion 215052 先通览两张时间图和索引，后查 27.8–32.3、37.7–41.5 秒。
- 补片关闭上文的滚动缺口。SkillWheelReview 要求射线命中的控件归该 ScrollRect 处理，经 ExecuteEvents.scrollHandler 发滚轮。wheel-hits.jsonl 中 125 沉重打击的 30.170–30.742 秒和 137 灼魂之焰的 39.320–39.953 秒各 7 条 FollowingEffects、sent=true，overflow=42，每步约 1/7，由 1 连续降至 0。全帧 29.9→31.2、39.0→40.4 见标题和首段不动，下栏滚至四级末行，15% 和 40% 以及 22 星解锁信息可读。两次均按技能层、人物层返回，未误触招募。五份快照 regularCount/回执数均 18，余额无变化，只有免费刷新 3→2 和对应换池。
- Q24 标题绿色、蓝色、四次词条解释、逐层关闭和两个实际长文滚动均通过。仍能看到 29.9 秒正文“，冷却3回合”以逗号起行，39.0 和 40.4 秒升级率数字与 % 分行。属自动换行可读性残项，不能把滚动通过写成断句全通过。没有对未展示的色阶、全部技能组合或其他页做动态外推。
- 综合 Q10 隔离通过、真实补料未证；Q20 三条实测通过；Q24 按上列边界部分通过；Q25 开页交接通过，单次原料图标延后 1 帧需单列。仅报上述冻结范围架构与 error 日志。
