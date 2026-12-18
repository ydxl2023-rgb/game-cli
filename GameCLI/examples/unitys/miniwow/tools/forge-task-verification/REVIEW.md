# MW-051 独立审查

## R1 整批结论

独立审查者 /root/review，未参与开发或操作 Unity。核验 R1.json 七项 SHA256 一致。正式证据根为 client/Library/GameCLI/Continuous/MW051-R1/20261218-014649-be9d4171，下文序号对应文件名前缀。专项检查目录为 client/Library/GameCLI/MW051。

**本轮未签收**。008、failure.json 显示商店已打开，cases.py 读取 view()['cards'] 抛 KeyError，购买前停止。工具失败，材料购买到账到扣材链未验。未发现本轮产品失败。下一轮只复验所缺链、相关录屏及原档恢复。

### 功能与数据

- 重新遍历 tbchaptertask.TaskId 关联 tbtask，41-4 的 63828 至 114-7 的 64227 共 31 项，均 EmptyCondition、3、1041001。核对 audit.py 的源表、propTask.xlsx、Task/TaskChapter/TaskGuideConfig 校验及 forge-tasks.csv。原 tbguidetask 1041001–1041010 为导航 60002、等待 0.4、推荐、制造、等待 0.5、结果交易、推荐、英雄、两次交易列表指引。GuideManager、TaskProxy.GotoTaskGuide、UIMainView、UIChapterTaskView 的前往与领取分开。预制 targetKey 和 UIBlacksmithHero、UIDealItem 的动态索引可定位目标，未自然派发第 41 章。
- 原 UIForgeView、ForgeProxy.ForgeEquipment 传 buildingId、forgeId、num，HeroEquipForgeResponse 成功才入库、弹页和通知。UIEquipmentDealView 调 DealWithHero，成交是 HeroEquipSetHeroResponse。另查分解、强化、物品变更各有独立响应。客户端不含服务端任务计数。按批准的本地成功件数规则核查。
- 018、020–023 双击首击命中，第二命中为空，真实派发 1 次。110001 新增 167，70001 从 1118466 到 1118399，76001 从 52 到 40，76002 从 13 到 8，forged 121→122。051–053 最大后取消，检查点 4 和 5 装备账一致。057–062 制造 110011 三件，168–170，金币再减 201，76001 减 36，76003 从 16 到 1。总件数 125，sold 全程 127。检查点 2–4、6–9 各自 blacksmith 逐值一致，跨两次重启。032、073 回到第 40 章，无伪造任务观察。
- MW051/round1/result.log、legacy.log、receipts.json 与 Cases.cs、原 TaskCheck.cs 对读。实际程序集和正式配置下，17 历史件归零，提交后观察前中断重建为 1，迟到与重复不增，跨配方加 2 到 3，三次单件、批三、批四封顶。取消、重复已清选择、缺金币与两材、店级、容量、耗尽图纸、编号与总计溢出均拒绝且快照不变。31 个任务均验证迁移和重放，104 个观察收据完成。测试接收器验证领取重入和已领拒绝，不能推定真实 63828 奖励到账。

### 画面及输入

独立读 tools/equipment-system/resources/source-ui.json 中 ForgePage、ForgingPage、ForgeFinishPage、EquipmentShopPage、EquipmentDealPage 的 720×1560 组件、控制器及转场，对照 UIForgingView 的一秒进度和 NPC 回收、UIForgeFinishView 分批入场及关闭飞入。复看历史 Continuous/Plunder-R6ForgeMain/20261217-100759-0a36095d 首片 18.250–22.608。旧 EquipmentSystem 目录原片当前缺失，未据其清单代签。

按 analyze-video quick ui-motion 审阅 recordings-000001 下三片 window-video/capture.mp4 的时间轴及片 1、2 关键区间。时间用片内秒。

- 片 1，16.200 商店商品可见，23.900 配方，25.600–26.761 确认与三项成本，26.892–27.936 铁匠动作和进度，28.067–29.800 单件结果，30.660 返回。020 命中 (540,477.75)。
- 片 2，11.500 确认，12.800 已取消，13.400 重开，15.400 数量 3，15.617–16.486 进度，16.703–18.224 三件，18.441–18.658 飞入。061 有 43 帧单调推进、1.118 秒。片 3，12.300 返回主城。040、043、046、049、056 核 2160、2340、2400 几何，045 为安全区，052、059 实际命中取消与确认，064、065 返回。1920 单件及 2400 批量未见遮挡、错层或明显拉伸。

### 规范及恢复

- 产品差异限 BlacksmithEntity.ChangeQuantity、Forge。数量先拓宽再夹取，候选消耗前检查编号空间和合计，未新增业务计数或任务特判。HomeVillageEntity.Commit 保存后切换状态，ExecuteBlacksmith 清选择，BlacksmithSystem 发 HomeVillageChanged，ReportEquipment 经 XPluginUtility.FireEvent 同步分发绝对值。TaskSystem.OnProgress 保存进度，SaveIssuedTasks 与 OnRewardsRegistered 建立一次基线并重放，RestoreSnapshot 和 ReconcileRewards 分别还原收据与对齐已付奖励。
- 复核 development 漂移及目标 XPluginManager、XEventModule.Subscribe、XEntityManager.QueryEntity 实现。standards/checks.json 代码 24 条 review，修改文件无命中，UIBlacksmith.Deal.cs:229 为穿戴空值返回。架构 9 条条件编译报告经 symbols.json 三组符号分别检查均为零。编辑器旧 MiniwowHeroPageSetup:279、MiniwowMarketSetup:117 两项错误不在本次修改。compile.json 已结束，final-console.json 无错误。
- restoration.json 两种精确恢复均真，errors 为空，typed-backup 的 fingerprint 解码后与 typed-restored 逐项相等。无活动备份、录制进程，final-editor 已停止且未暂停。隔离机制检查与真实经济重启分开签收，第 41 章联验留 MW-052。

## R2 差异复验与最终裁定

**MW-051 能力增量独立验收通过，使用 2/3 轮，停止。** R2.json 两项及引用的 R1.json 七项 SHA256 复算相符。仅 purchase.py 显式读取 ShopLayout 并限定补验链。产品、程序集及隔离测试未变，复用上轮功能、双击、跨店批量、适配、架构和迁移证据，关闭唯一工具缺证。

本轮证据根为 client/Library/GameCLI/Continuous/MW051-R2/20261218-014957-c8d3dac9。另起受保护副本，实例编号独立，不能与 R1 相加。

- 原 tbshop 6011、propShop.xlsx ShopGoods、ShopGoodsConfig 的铜锭每份 10 金。原 tbheroequip 和 propBlacksmith.xlsx BlacksmithCost 两配方逐项一致。ShopEntity.ApplyPurchase 经 Exchange 和 materialTrades 入账。012–016 调至 12 份，确认命中 (540,672.75)，金币 1118466→1118346，76001 从 52 到 64。018 已保存。020–027 从 60002 选择 110001，确认命中 (540,477.75)，金币至 1118279，76001 回到 52，76002 从 13 到 8，货架新增 167，forged 121→122，sold 127 未变。
- 独立 scan、inspect 首片，17.700 货架、17.884 数量 11、18.068–19.539 数量 12 及价格 120、19.723 回货架、21.200 回主城、28.500 配方、29.600 确认、30.700–31.453 制作、31.800–33.300 结果、33.866 返回、46.300 重进主城。029 有 50 帧单调进度，1.062 秒。
- 034–040 及检查点 3、4、5 的完整装备账与 027 提交后一致，040 保有同一购买收据。typed-backup 的 fingerprint 解码与 typed-restored 逐项相等。restoration 两项 exact 为真，两种哈希与 R1 原档一致，errors 为空、无活动备份或录制进程。final-editor 已停止且未暂停，final-console 无错误。

裁定限本地按成功件数统计的能力与现有合法制造入口。第 41 章真实派发、手指全链及自然领奖仍待 MW-052，未将隔离任务收据当作章节通关。
