# 新授权两轮交接

2026-12-15，前两轮原记录保留。用户另授权两轮，连续计为 R3、R4。每轮统一冻结，主控单独操作 client，开发人与当前项验收人分开。未切换 Git，起始 d41cd7b8，承接原有产品改动和 quality-01-14 记录。Unity PID 66688 停止且未暂停，无 MW024 备份和录制。数据库预检 78 条、7 张 blocked。下列原始材料位于本机 client/Library/GameCLI，时间为上海时间。未上传。

## R3 排查与集中实施

- 继承 ISSUES、RESULTS、QUEUE、原始录像和回执。重新核原作 BuildingHeroStateGotoHealing、HealingQueue、BuildingHero、UIMountCom、UIChatCom，原最大属性和图片、真实配置、导入和语言映射。对照 development/ShopVisualRepair 的 LoadPrefabContents、SaveAsPrefabAsset 和 finally 卸载，实际 Unity UI Image.GenerateSlicedSprite 依赖 hasBorder，产品节点按既有 MiniwowEquipmentSetup 使用 2/3 倍 PPU。漂移仍 stale，559 个文件索引，详 Quality/drift3.log。没有刷新基线。
- Q06/13 见 world-r3。原作跟随本人投影，移除全屏搬移与角度翻转，按 MainPage 层级把成交画布置于入口和 HUD 下方。layer.ps1 原生预览/应用计划 SHA 72bbc29602357bc636d415f2482ad77d39f35bcad68d7bcd972a60051cdd47bc，重开 effectiveOrder 50→0。
- Q12 见 slices-before3、slices-dev3、slices-qa3。第一次处理原清单 21 个直接序列化实例，另有嵌套买家卡的两项覆盖。第二次在同一开发期补齐 GatherBacking、GatherCard0–2、HeroOperation_n0 和 Separator 的 4 份原边界引用。来源 Building/GatherHeroPage n51、GatherTeam n0、Common/HeroDetailCom n0、CommonShowRewardCom n43。保留其余 63 个未证需改的实例。Unity 原生批处理入口为 MiniwowUiPolishSetup.ReviewSlices，生成或导入完成后使用 author.ps1 slices，按 slice-borders.json 和实际 Sprite 边界双重核对。两次原始记录 Quality/original-slices-*、slices-*，verify 均 0 待处理。
- Q16 见 events-r3。candidate-config.py 经原表结构工具和 CLI 处理 57 行，按原 tbhero.MaxAttribute，不向存档写属性。candidates.ps1 回读 19 项绑定，原 76 项保留。先发现头像路径为空，再导入缺少的 27 张，41 张可见像素同源。保留未实施技能二级说明的边界。
- Q17 源生成器按 tbitem.Name 查 tblanguage.SimpleChinese，原文非语言键时保留。rewards.py 对旧别名进行一次性 UnityCLI 源表迁移，不重复插入。18 行 CommonText、3 行 Language，e2cs 后 CommonText C# 和 bytes 字节不变，Language 两个输出仅键换为金币。223 个事件再查，196 无额外，18 金币，9 材料。Quality/Q17c 记录正式差异。第一次副本检查遇到空行，第二份因只读工作簿未释放造成共享冲突，显式关闭后再开新副本。e2cs 所需 .NET 8 不在本机，对该进程设置 DOTNET_ROLL_FORWARD=Major 后沿用已写完的输入，未重复变更。
- Q18/19/20 与 Q10/15 见 trade-r3。按当前请求准备弹窗整组实际资源，交易反馈走既有 TipsBar。440 个历史检查点未找到满足高阶报价的图纸，不能以旧人工改建筑和图纸的样本代验。
- 开发中并行写入遇源变动，verify 中止，临时输出变量拼接曾指向同名 .json，改为分开命名。首次读取新 HeroGrowth 时中间编译有三条 CS1061，待表发布与重新导入后已清除。Quality/builddev3f、consoledev3f、codedev3f、architecturedev3f 均为最后开发读回。编译无错误，代码 11 条 review，架构通过。
- 19:28 冻结 qa3-core.json 12939 项 SHA256 7e007711f727e1c8b7f1214d3d23dd873cfe4898ee23851f31c71ae635c01275。qa3.json SHA256 abe8e14cff65e1488a732351b5b75dcf24654325d19948fdda55f6b6da64871d。先以短每日领取/预览链复核真实操作，再顺序 world、store、door、service。每场核冻结文件、源档、无活动备份和上一场恢复。只用历史隔离副本和真实 UI 行为。
- 验收分工为 world 交叉看资源、地图、装备、活动和招募，trade 看世界、招募和地图，events 看世界、每日、交易和服务。主控不签自身实现。

## R3 独立验收转交 R4

见 accept-w3、accept-t3、accept-e3。五场 726.941 秒，全部完成恢复，控制台错误为零。Q17 实机为三个不同实例同一种事件，Q18 两箱四高度，Q19 反复取消均见首帧图片，Q12 见到交易框和材料框，未展示的图片不作视觉签收。Q06 恢复本人挂点，仍有九人同文互遮。Q13 仍与入口叠。Q15 生产后真实治疗六次，到店选人时未抓住服务期。Q20 主动关窗截断提示。Q16 六次预览实开，箭头朝反、技能二级未接，不能签完。

## R4 最后一次集中修改及冻结

- Q06、Q13 依据 world-r4，在停止态用 layers.ps1 分别 preview/apply/verify 三个 owner。原生画布均为 -1，环境 -5，建筑入口 0，HUD 1。原版未查到合并说话人或减员规则。保留角色数、资格、原尺寸和发言周期。1100 建造牌是圣所，保留 MW-066 的独立入口，原作缺对应建造牌，不擅自删减。
- Q16 见 events-r4、trade-r4。先 arrows.ps1 将 8 个预制的 24 个实例依原 flip/pivot 修正，再 candidates.ps1 生成候选技能详情和说明。Quality/arrows-dev4b 三次差异分别 24→24、24→0、0→0。candidate-dev4b 从不匹配到 32 项全部匹配。未将另一类奖励箱尖角套用该变换。
- Q21 招募切镜露底。qa3-door 44.97340 入口仍在，45.00345 裸城，45.05033 出窗。原 Zombie/UIHeroCallMainView.OnShow 195–203 在窗口激活时隐藏 HUD。核对 UISystem.OpenWidget<T> 成功与空返回、OpenRecruit 和 BlacksmithSystem。RecruitSystem.OpenCall 改由 OnCallOpened 完成刷新后再通知隐藏主城、切镜和完成导航，保留 openingStep 与失败守卫。影响招募入口及引导。
- Q15 最后一次按真实路径缩短制药后停留，Q20 在实际预约后等待 2.35 秒再关店。last_cases.py 沿用既有点击和保护脚本，预设候选前后三卡各点 3 个技能，增加每日积分说明。没有改变任务或服务状态。开发编译中招募一行 OX019 已换行。Quality/builddev4b、consoledev4b、codedev4b、architecturedev4b 复核，代码 passed 留 11 条 review，架构 passed，无 Console 错误。
- 19:50 统一冻结 qa4-core.json 共 12939 项，SHA256 fd2aaab3bea8436d2a3605a04fee2da98a8fabd3920a1136b70dfb63c515a556。qa4.json SHA256 59930117bd499e7fbd4e4bee102f999e2017a45dd0c514a665bb8c4cfecd18b6。串行 service、store、door、world。旧 R3 入口与证据保留。world 验招募、资源和装备，events 验世界、服务、装备及每日，trade 验世界及招募业务，不签自己的箭头。冻结后不再修改产品。

### 同一冻结版本的启动异常与恢复

19:50:24 的 qa4-service 持续 135.439 秒。编辑器 Play 55.133 秒，随即再载入程序集，登录探针在 62.706 秒仅完成三次观察。登录超时，回登录页清理报 GamePlugin 不存在。未进入业务、未加载隔离档、未生成录像或运行时 typed-backup，不计任何通过。原 restoration 保留 errors.return。现场用户完整档、逐值及原生命名空间三组双镜像同哈希，exactTyped、exactNamespace 为真，录制 PID 空、无活动备份、编辑器已停且未暂停。该场单独按启动失败分类，不按成功场 checked_restore。4 条 previous domain invalid GC handle 均已存 final-console 和 Quality/qa4-service-after，停止态反射 Clear 被拒，沿用 MiniwowBattleSceneSetup 的 clear-console 后零错误。store 在保护前被测试观察器引用哈希守卫拦截，未启动实跑。

19:54 重新读取引用，只有 Library/ScriptAssemblies/Assembly-CSharp.dll 和 Assembly-CSharp-Editor.dll 变化。复用同一 qa4-core 清单，重新编译相同源码的观察器，qa4b.json 为 6c871d1e9e2b9d6b3cdd49abb2a7c006faae22863bb15f3fbafda2b5c87d72a3。未改产品、用例和登录超时。冻结目录逐文件校验后新建 qa4b 隔离证据，未覆盖旧失败目录。

### 录像停帧和定向补证

qa4b-service 真实发言、治疗和交易有效，qa4b-world 地图、每日和补充的积分卡画面有效。qa4b-store 业务完成但 1415 帧源校验和始终相同。qa4b-door 0–74.023143 秒相同，事件 85 缺 0.217538 秒，保留原 media-incomplete。独立审片及额外核对 GameView 子窗均确认停帧。调用 Windows SetThreadExecutionState 的临时 DISPLAY_REQUIRED 后原捕获恢复变化，未修改系统时间、电源配置和 Unity 窗口。没有以成功解码或脚本无异常代替画面审查。frame_audit.py 输出源校验和数量及最长静态区间，加载中数秒相同不自动判错。

同一 qa4-core、同一 last_cases.py、输入仍为原隔离来源，qa4c.json SHA256 b4de20885d8e72eb445d3d7f1cdb181b2c17b80bbd1e34ac4cd36b816204d7ad，另录 store 和 door 两场。各自从未提交交易的隔离起点进入，未在已收款的现场重复执行。新旧账本不累加。qa4c-store 共 1465 帧、862 个不同源校验和，独立审片确认普通反馈完整退场，金额遮挡复现。

4D 复录 2988 帧、2414 个不同校验和，时间索引无缺失。4I 旅店专项使用 dining.py，清单 qa4d.json 为 d5a61b36d65899c5b5f7e7bec728470191aae6f8b7bd6d10af518aab0dfdbfba。选择已核对的 sign 原档，医院真实治疗六人后再等旅店真实缺餐。沿用现有服务测试和同一商品 20，按实际用餐时间窗和本人筛选，未直接改状态。最后补验原 Q19 连换配方，由 swap.py 串起同店两个等级，qa4e.json 为 5242dcf0712cd1ef2298b5b723db838f51e316a67e5a2e8daab39f9bdfa124f2。所有 qa4 后缀均对应 fd2aaab3… 原冻结清单，未新增产品修复版本。
4E 三次确认、取消，选择及取消六次真实命中，4E 23.673411–25.328403 进店画面缺失，29–35 秒区间有效。20:18:18 核对全部停止态，最终统计及数据库结果见 BATCH-REPORT.md。
