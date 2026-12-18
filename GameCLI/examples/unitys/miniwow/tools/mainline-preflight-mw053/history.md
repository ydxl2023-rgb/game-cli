# 历史问题归因与受影响范围

[48个范围分项](historical-issues.csv)在联合候选前按需要采取的动作分类。Q01～26沿用历史编号，Q06的HUD和收益另列，其他条目包含一组证据、流程或工单范围。合计不能用作任务通过率。A 22 项沿用，B 9 项需定点回归，C 3 项修产品，D 1 项修取证路径，E 4 项缺证，F 2 项已有批准，G 4 项外围延期，H 0 项，I 3 项等待真实前置。历史验收次数保留。联合候选实测、独立判定和当前轮次以本批总报告为准。

## 冻结文件

在 Miniwow 根目录运行 `python -B -X utf8 tools/mainline-preflight-mw053/history_check.py` 读本机历史原件，重新生成 [冻结差异](frozen-diff.csv)、[历史分项](historical-issues.csv) 和 [核验结果](history-check.json)。冻结后须在独立副本重算，避免改变候选输入。脚本不写产品、旧候选或个人档。

- R5 于 12 月 17 日 20:49 冻结，清单 SHA256 为 947d562b986a0ac4b923b7be1eb59131942e3daea84fd28f42bb64001a7e570b。对应 f89aa921 上的工作区，不能将 f89aa921 的提交内容当作全部候选。到 99e2b7c6e 入库时，Git blob 比对 303 项相同，54 项仅行尾规范化，3 项去除末尾空行，另有下列三项。生成的 LanguageConfig.cs 注释原文中还有 416 个内嵌 LF，按模板行 CRLF 还原命中原摘要。
- UIBattleEntry.prefab 原件在 client/Library/GameCLI/MW056/bridge，完整 SHA 命中。R11 为 61712 将反馈 Y 从 72.5 改到 185.25。TaskSystem.cs 的 R11 哈希与 R5 相同，R12 为 guides.Start 传当前任务。对 R12 字节逆去该参数命中旧 SHA。TaskSystem.Chapter.cs 亦核同 R11 摘要，R12 将奖励预取扩到下一章。旧正文未恢复，不能证明其余每行相同。三个脚本 dialogue.py、freeze.py、verify.mjs 分别还原 1、2、2 个尾 CRLF 后逐一命中，参见 bridge/git-check.txt。
- 到 c13446034，R5 所列文件中另有 35 个 Git blob 发生变化，与上述项目有交集。c06fd7bdb、9421c12bc、c13446034 固定关扩充和首通预览，a051a7906 随机副本、战斗声音，a2c0e8ac4 英雄资源绑定。原生地图存在 GUID、音效引用的真实变化。BattleEntry 增 682 行，旧键零删改。ExploreRandomEvent 改 198 行，FightModel 改 1386 行。重验任务页、地图和集结共用入口，原战斗动态仍只对应当时版本。
- R5 与本次采集工作区直接比较 45 个路径字节不同。CSV 分列记录 R5 到入库、入库到当前 HEAD、HEAD 到采集工作区三段，Git blob 采用对象 ID，原候选和工作区使用 SHA256。JSON 按 data 下一级键比较，Excel 按工作表值比较。propLanguage.xlsx 工作区仅文档属性不同，propTask.xlsx 只改 Task 第 686 行第 4 列，详见 [导出差异](raw/text-delta.json)。

## 60980 与连续链

原 042832 档已扣集结号角，按钮可见但首射线为空，采样没有证明出发业务拒绝。后续 054002 和 060537 继承同一事件 e31d20dbccd94e289cec675967adb567 和尝试 89c3a17484924004b5e075f091b9684c。历史[经济核验](../continuous-01-14/results/ECONOMY.md)记录 F363 出发、毛额495、净385、税110。旧证据仍缺一路完整淡入。本次离线核父链和同一尝试唯一战斗收据。任何补测只看地图和前往，无再次集结或扣号角。

自然末件 060537 的 00012.json 为第8章，已领47/96。编队三路分别为127/143/138、125/133、139/129。60980 的条件为三名英雄装备绿品武器，前往1041001指向武器铺。现2/3，76005余3，每件需8，仍缺5。上一笔英雄127支付185、打造消耗67金、18铜和8件76005。历史辅助96/96单列。history_live.py 在没有 --execute 时只核来源、父链、恢复镜像记录、未决业务和库存资格。复验沿用 Continuous 首射线、遮罩等待、异步就绪及录制，禁止重试未知提交。

## 质量问题与实现依据

- Q06 按[已有批准](../quality-01-14/20261216-home-guide-gm.md)，BuildingHero 及两种排队状态按每个 tipsPoint 持续发言。保留各自挂点和允许彼此重叠的决定。右侧HUD、收益与对白须另取同时发生样本，单张稳定画面不能涵盖动态。旧 Android 触摸超时和本地 Editor 证据分开。
- Q10 查 BlacksmithEntity.GetRecipes、Quote、Change 及 UIBlacksmithConfirm.ShowSupply。库存检索没有合法持有适用图纸的历史输入。选真实辅助第14章已建首饰店三级档，仅在隔离副本补110321一张，保存父子哈希与字段差异。配方用金67、76001×30、76079×12。缺项单价100钻，预期取消无扣、确认1200钻换12个材料，图纸仍保留。真实图纸自然掉落路径另缺，报价补料不代表完成制造。
- Q22 原 BuildingInteractiveModule 墓地为触发入口，本地 MW-066 保留建造牌。按 UIMainFunctionBtnsCom.RefreshBtns 与现有 UIHome 功能显隐、原生按钮边界和末行位置，计算牌面水平避让。原活动区仍向下避让。UIGraveyardEntry 整体平移标题、价格与按钮，移出冲突后按原回位时间恢复。费用和业务资格不变。
- Q26 旧 H 片 F532 原料57先显示，约31毫秒后图标才到。原 UIConsumableShopView.OnRenderConsumable 与 OnRenderMaterial 同步取 CraftCost、物品图和数量。development ShopSystem 的激活刷新与关闭分离。目标 WidgetSpritePath.Prepare 合并未完成请求，缓存命中可同步回调，SyncSprite 未完成时隐藏图片。沿用 UIHomeSettlement 和铁匠铺的准备机制，在 HospitalSystem 打开前准备当前服务实际引用的药品、材料图。关闭、撤销、卸载使旧服务快照失效，开窗后仍按实体刷新。窗口有效时才接替主城，需复核冷开和重入。

## 15～40章

- 15～26章 R10 终档逐项核88个已领状态和每项一张真实收据。来源为历史承接5、补给前10、库存辅助31、库存和英雄辅助42。R11/R12 共24次隔离取证含中断，逐次核输入、分支偏移、父摘要、检查点、MP4、PTS、恢复及停止状态。18次领取按编号去重16项，分支切换重新从该输入起算。62202 R12 从2进到3待领，Bags/2 目标和圣印保持[已签结论](../mainline-chapters-15-26/REPAIRS.md)。
- 27～40章逐对核145个待领与已领原件、收据唯一增量和实际奖励余额，其中历史辅助78项、接续67项。另核108件 CLI 原件和三组 R5 侧链。63825 在 R3B 的 00057→00058 从1108466金到1118466金，仍为40章。R5 两次打开四项均已领且无按钮，恢复无新增收据。第41章尚未正式派发。
- 63501 原 tbtask.TaskDescription 为“提升幽暗沼泽探索等级”，tblanguage 未找到对应翻译覆盖。原 UIChapterTaskView.OnRenderTaskItem 第93行和 UITaskCom 第55行都读 TaskDescription。TaskProxy.UpdateTask 接受服务端任务，没有可用于改写参数的原客户端判定。原 AreaExploreLevelTo 93 的 Param1=4、FinishValue=5，tbbattlearea 4 为环形山脉。当前 ExploreSystem.ReportProgress 按 areaId 调 ReadLevel。MW056-R1Squad 原件00006地区4实际23级，进度封顶5，00007实收20000金。本批用户批准仅修本地文本，保留原参数、收据和导航。
