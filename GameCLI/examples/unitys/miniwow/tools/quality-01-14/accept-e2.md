# qa2 独立复核 Q05–15

记录仅覆盖本人独立核查的分支，不签活动开发项。原作参照和 qa1 失败基准见 accept-e1.md。冻结以 client/Library/GameCLI/Continuous/qa2-core.json 10:53:12Z 为准，12885 项，逐项比对 qa1 后复算变更文件 SHA256。Quality/buildqa2、consoleqa2、codeqa2、architectureqa2 原始读回为编译结束、错误 0、规则通过、518 文件 18 系统无报告问题。运行证据路径均在 Continuous 下，各片先查账本和恢复，再用本地 analyze-video deep 整屏及事件采样，重点帧按同目录 video-timestamps.tsv 的秒数。

## 静态核验

- Q05、14。BattleSystem 241–277 用当前区域 MapPath 预热后才开窗，回调比较请求身份。UIBattleEntry 593 先调用 BattleMapRewardView.ReservePreview，将三行掉落框连间隙加入避让，再排标。异步中断、资源缺失、无解拥挤布局未实测。
- Q06、13。HomeEquipmentPurchaseView.LateUpdate 恢复上帧尖角、登记 HUD 及可见图形、脚底至 2.4 挂点的角色范围，成交按属性与装备两阶段整组登记，之后处理行进标记、金额、入口及排队发言。与原 BuildingHero 的 tipsPoint 及既有时长衔接。676 行无解分支仍可能选最少重叠，不能据一般样本保证任意密度。
- Q07、09、10。沿用 accept-e1 所列原方法和 qa1 有限样本。标题、集市切换与报价分派代码不变。报价底板共用图有新边界。仍需区分首开、重入、滚动购买、取消、单独打造。
- Q08。BlacksmithSystem.OnBlacksmithOpened 匹配窗口并刷新后才切换设施，符合原 UIEquipmentShopView 的先后关系。冷开和重启首帧分开判定。
- Q11。BlacksmithEntity 635–641 只有正额 Collect 推 ReceiveBuildingGold，零款由 BlacksmithSystem 短路，售出不推。装备店接本地通配 80006 为产品差异，原服同链未证。
- Q12。独立对照 accept-e1 原包数值，复算 PNG 与 importer，核对 borders-verify.json 原生匹配。common_bg_13_2、6_6、5、11、6 的左下右上分别为 34/34/33/31、30/32/15/15、51/0/38/0、75/60/68/56、27/32/35/29。PNG 内容未变。遍历 GUID 得 13 份预制的 36 个 Image，20 项 Sliced（各 15、1、1、2、1）恢复原边界。余 16 个 Simple 不受此次修复影响。包括首充、试炼、签到、章节各 HeroVisible 与 ItemVisible，英雄及医院材料气泡 SourceHeaderBack，旅店 BG、医院材料 Bubble，医院商品 Frame 和 PriceBack，装备买家 EquipmentPanel 和 Card。尤其 Card 将 168×127 映到 979.5×229.5，EquipmentPanel 将 68×68 映到 516×129。需核对透明遮罩、实际启用与画面，不能以 16 一概判坏。
- Q15。核原 UIEquipmentDealView.OnClickDealBtn 346–376，BlacksmithSystem 518–545 预约成功才按 Inn、Hospital 服务态选提示，Cancel 清选择配方、装备与数量，保留 selectedHero。死者本地不可预约。独立只读重扫 Quality/Q15/backup 及产品 xlsx，reset_dimensions 后两表 3614→3616、3559→3561，旧行均在。实装两 bytes 的 data 3585→3587、3556→3558，旧键值零变化。4200121→1138702692 为“英雄正在休息，稍后会自动前往”，4200122→1300820000 为“英雄正在治疗，稍后会自动前往”。静态通过，服务结束后出发、结算和失败反馈须有独立运行样本。

## quality-qa2-world / 20261215-105322-49e7b6f6

67.179 秒，444×790。restoration 两项 exact 真、backupActive 假。

- Q14 本次首开通过。22.51096 主城，22.55633 地图首帧已有区域底图、三蓝标与关卡，22.58751 镜头缩放，未重现蓝标露主城。
- Q05 本组通过。008–015 为 2400、2340、2160、1920 视口及安全区。28.34118、30.07156、31.75720、33.45932 三蓝标彼此分开，左栏不再盖“副本”。actions.jsonl 三次 RandomEventClick 的 frame 1214、1348、1485 分别命中 -9149404、-9149500、-9149308，discovery 前八位 7441b8db、acc890b3、3f4f60ec。三次均弹黑嚎兽栏地狱，未进战斗。
- **另发现随机副本奖励文案错误。** 35.34588、37.50724、39.67460 直接渲染 Res_Coin，2000 从 2 后断行。旧 LanguageConfig 也含这三句，非 Q15 修改所致。657411943、605559040、373669756 共关联 18 条 TEXT_RANDOM_REWARD。应修正 propCommonText 及对应生成来源，重导后实测 500、1000、2000 三档。
- Q06 本次医院通过。positions.jsonl 18 组共 140 条 hospitalWaitPoint 均 waiting 与 visible 为真。53.30685 九句“该补货了！”、入口和角色均在画面，未见等待发言消失，EnterClick 成功。拥挤时尖角离角色较远，不能仅凭账本证明每条都能肉眼对应说话者。Q07 该帧首充可读。Q12 57.95949 医院成品区正常空态，未展示成品 Frame 和 PriceBack。

补查随机奖励原链。tools/random-dungeon-system/prepare.py 75–78 拼接 items[r['Id']]['Name']，research/config-study/tables/tbitem.json 的 70001 Name 是 Res_Coin。tblanguage.json ID Res_Coin 的 SimpleChinese 是“金币”。按原语言字典解析且对已有 18 条执行受控更新，不能仅重放只新增别名的 label。

补查 Q12。16 个 Simple 的 Image 均 m_Enabled=1、颜色 alpha=1、PreserveAspect=0。原生控件尺寸分别为 HeroVisible 751.5×816、ItemVisible 744×420、SourceHeaderBack 678×75、BG 与 Bubble 162×81、Frame 162×162、PriceBack 193.5×55.5，另两项装备见上。MiniwowEquipmentSetup 83–90、MiniwowChapterTaskSetup 268 在 Sprite 已有边界时会用 Sliced。Bubble 直接 Paint 原图。以上并非透明占位，建议按原生成规则用原生增量处理，须保留染色和点击。

## quality-qa2-readback / 20261215-105539-c7c2f2b0

- Q11 本次重启保留通过。actual-input 指向 qa1-payment 00007，实算 SHA256 d0f63f98667166ab3b1b76f6b956f8cfa1e2fe150e22288b673d4cc7c0273f57 一致。00001 相比来源仅 idle、shop 变化，shop 仅 quotaCycle 0→1。paid-once 00002 和 restart-paid-once 00003 间仅 hospital、idle 变化。00001–00006 的 daily 均为 day 20802、80006 进度 1 且已领、stages=[1]，英雄 143 金币 499851、戒指 20、村币 116116、60016 和 60003 收入 0、receipts 87，未重复结算。此流程从已领后快照起步，未证明另两店从零触发。恢复 exactNamespace、exactTyped 为真，typed-backup.fingerprint 反序列化与 typed-restored 全等。
- 录制三段 20.260、94.549、25.887 秒。片二为重启等待及回城。片三 0.22106、3.96588 可见主城和首充闪电，标题可读。实际动作仅预览和试炼等，无装备开窗，不能签 Q08 重启首开，不签本人活动实现。

## quality-qa2-store / 20261215-110000-0d947a23

68.421 秒，444×790。restoration 两项 exact 真，backupActive 假，typed-backup.fingerprint 与 typed-restored 全等。

- Q08 本次目录通过，打造弹窗未通过。27.46204 主城→27.50803 饰品店首帧完整三卡，43.13863→43.16847 重入图文同步，56.00752→56.05286 裁缝三卡同现。58.75313 目录，58.80019 亚麻外衣打造首帧仅成品、消耗框和数量，缺配方纸与全部三材料，58.84816 同时补齐。核 BlacksmithSystem.CatalogSprites 及 UIBlacksmithConfirm 130，确认弹窗 FullIconPath 需要按所选配方与成本一起准备，并检验取消后的回调身份。未覆盖武器店、重启后开店。
- Q12 仍有拉伸。30.50862 买家列表，三张 Card 左右角和下沿呈横向拉长的深色勾边，EquipmentPanel 中部刷纹横向拉伸。35.67077 滚动后仍在。31.88281 成交选择页及 58.84816 打造大底板边角完整。未见全部引用。
- Q15 空闲路径提示可读性不通过。35.63913、35.79459、35.96385 “英雄正在前往柜台购买装备”（语言 988042998）正压在买家卡底边和下一行之间，边线穿字，且贴下栏。BlacksmithSystem 544 调 UIBlacksmith.ShowFeedback，289–291 写 vm.Feedback。新休息、治疗两句共用同一位置，有相同风险，此片未触发这两种服务，不签。
- Q06、13 原遮挡本组改善，稳定性未通过。38.84171、39.01169、39.33760 进入箭头向侧边让开买家，40.37905 可读 +185、属性变化和入口。43.09252 成交整组位于活动下方。45.25469 戒指中心约 (40,331)，45.30072、45.34707 跳到 (158,213)，45.37747 跳回 (40,330)。两帧中角标贴近签到，未直接盖住签到、首充或村级字。建造和等待发言同步换位。45.75078 仍显示，45.96663 已消失。54.83520–55.06777 进入标记可读，右侧等候语横过裁缝 NPC 头部。建议在原位置仍合法时保留已有布局，启动新排布时优先保持前帧相对位置，并核 NPC 实际纳入范围。
- Q11 该次接单、到达付款、实收通过。trade-60003-counter.jsonl 帧 1124 预约 c7ab3bb1，1327 到达，1354 唯一提交，1455 订单释放。00001→00002 英雄 143 余额 500036→499851，戒指 31→20，60003 营业额 0→185，村币 115505，80006 未出现。43.16847 和 43.92247 营业额 185，44.29801 归零，村币 115690。00003–00005 持续该余额、80006=1，receipts 均 84。无重复入账。
- Q10 仅 SelectClick、CancelClick，没点打造或钻石报价；取消配方不能等同报价取消。

## quality-qa2-door / 20261215-110229-c2a9e78c

83.801 秒，444×790。restoration 两项 exact 真、backupActive 假，typed-backup.fingerprint 与 typed-restored 全等。

- Q06 在场等待可见，离屏表现未通过。positions.jsonl 帧 306–979 共 12 组 89 条 hospitalWaitPoint 均 waiting 且 visible，末三组各九位英雄。23.71563 七句，29.08342 和 30.68423 九句，入口可读；下方两句与半透明摇杆相交。33.29223 移动中一句遮到金发角色身体。36.25313、37.37974、38.50232 医院排队角色已离开画面，仍分别有九、九、八句“该补货了！”被拉回屏内。39.21348 还剩两句，39.84322 才全部消失。HomeHospitalWorldView.LateUpdate 226–230 每帧按挂点投影，HomeEquipmentPurchaseView.TryReserveSpeech 转 PlaceFeedback 635–640，检查先用整块宽面板和屏幕求交。说话者已离屏但面板余边仍在时，TryPlace 会把整句挪入画面。建议先判实际说话者投影可见性，保留等待状态再排版，返回画面时恢复。
- Q07 20.21717、21.95847、37.37974 图标题可读。47.59077 门闭，50.21395 三英雄与概率同现。HornClick 属招募。00003→00004 物品 81001 从 41 到 40，31137 新增 10，00005 未再扣款。此处不覆盖 Q09 集市免费副本号角。

## 范围结论

Q05、Q07、Q11、Q14 限已测分支通过。Q06 离屏残留、Q08 打造首帧、Q12 未切片卡面、Q13 回跳、Q15 提示压边仍需处理。Q09 沿用 qa1 切页证据，Q10 报价仍仅静态证据。未证分支包括三店各自独立从零触发收款、重启后首次开装备窗、休息与治疗结束自动出发、报价购买与取消、集市滚动和实际购买、所有共享图实例。另列随机事件 Res_Coin 泄露。以上不构成全量签收。
