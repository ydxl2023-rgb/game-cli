# MW-072 第一轮独立复核

候选 candidate01。清单 SHA256 `fc4ff8ae33554f0d87abbf2e59f5cf80c5885e701df9373e427045fabf833a6a`。批次持续 214.145 秒。此页是主台账的证据附件，未修改候选、工具、存档或 Unity。来源对照见 [REFERENCE.md](REFERENCE.md)。

|签项|结论|边界|
|---|---|---|
|功能|incomplete|首场真实结算、声明税点场景和时钟通过。自然两场、真实支付、重启恢复及下列机制缺证。|
|原过程与 UI 动态|incomplete|原片看见绿副本进入、交战、结算，搜索无券、重开，税点交付和日报。正常结算退出、蓝色和地区 2、真实券支付与短到期缺证。|
|规范|静态 passed，整体验收 incomplete|配置、绑定、架构、代码与命名核查完成，候选最终停止、未暂停、原档恢复，运行中四条 Editor 域错误待分辨。|

## 原始证据

产品内 `client/Library/GameCLI/` 下保留原始档案，不纳入 Git。

- `RandomDungeon/independent/candidate01/` 有 source-audit.json、code.json、architecture.json、naming.json、natural-ledger.json、各模式 stderr 和分片 media-* 原片分析缓存。静态报告 SHA256 `dd8b5f4686c37c0ad6da786a0ff1fba813c5b93841ed0160b2b298fbadf396e3`，首场复算 SHA256 `c6aeba557aacf9a8795d338a3f6e9aac52f2e537992dedfbad735d5119dcd131`。
- `MultiPartyBattle/acceptance/20261214-095515-party-072-candidate01/` 有 batch.json、duration.json、unity.jsonl、observations.jsonl、分组快照、各窗口 MP4 与时间戳、Console 及恢复记录。审片采用 analyze-video quick ui-motion，未用状态代替显示。
- `HospitalSystem/20261214-015514Z-current-user-protected/protection.json` 的 typed 和 completeNamespace 均与各自镜像逐字节一致且 SHA256 正确。完整 7 项与 full-native-namespace-restored.json 一致，typed-backup.fingerprint 解析后与 typed-restored 3 项一致。无活动 MW024 备份，final-state 三个播放标志全 false。

## 已通过或可以复用的项目

1. [独立静态检查](independent.py) 从原始 json 到正式 bytes 追踪 20 地区、193 等级、223 事件和战斗、446 组、1561 怪、23 种地图名及 3 种波规则。全体怪物 Skill 为空，技能、目标、效果和 Buff 无新增怪物分支。126 种普攻有 39 种普通投射物和 1 种曲线投射物，未把攻击资源全部视作已安装。核查 102 种材料、券、39 个税率、4 场开放配置 201001、201002、201003、202001 的房间、入口、挂点、模型和攻击特效目录。
2. 原始审查有 5 项 PNG 字节不等，保留全部原始结果。76011、76025、76042、76059、76081 沿用 066 的 `tools/explore-system/world-ui/prepare_sources.py` 原图偏移填充。逐像素复核非透明边界左上分别为 (21,32)、(20,42)、(20,28)、(21,28)、(21,31)。原图与对齐后的 alpha 和可见 RGBA 差异全为 0，仅透明边及透明颜色不同，属于静态工具字节假设过严，无需替换资源。
3. [独立账本](ledger.py) 对 natural-00-input 至 natural-1-03-settled 验证了旧场无新增材料、首场 `e31997f2b838424c9ce808e4d0561de8` 201002，三处独立地图按钮均命中。号角 20→19，五波三路按路号负胜胜，击杀精英 4、7、6；实际胜路 13 抽，总胜 1 抽分到败路成员。物资 14，毛额 310，净额 244，税 66。5 条收据。search-restored 沿用了此组收据，76001、76005、76006、76007 背包变化为 +5、+3、+3、+3，税余额 66。这是数值旁证，不能证明正常退出后全流程。
4. natural-1-battle 原片约 4.4 秒显示入口，7.3 至 13 秒显示集结和传送，16 秒起三路对战，48.7 秒、56.8 秒后部分线路先结束，81.3 至 82.3 秒可见结算依次展开三队和物资。直至约 102.25 秒仍在结算页。工具等 CloseClick 中心命中超时，记录中有按钮，不能仅据此判为产品无法返回。
5. search-visible 原片约 6.3 秒开页，白绿 3 标记与余额 0，9.5 秒关闭、10.66 秒重开；后续画幅切换、26.7 秒关闭、27.3 秒重开。读取 1920、2160、2340、2400 观察及拒绝反馈，时钟从 2 分 39 到 2 分 21。search-declared-boundaries 的独立快照真实调用支持支付、重复、错区、已集结、全保护槽、9 个时段和十天跨越。不能据此签原生支付。
6. tax-result 的 15 项成立。17 笔声明交付含两英雄各 8 笔纯材料，同英雄逐笔顺序提交，4 位受阻英雄保持待交，铁匠预约与先交付顺序留痕。1304 条逐帧样本中 17 笔提交均首次跨过 0.5 秒，实测 0.5001 至 0.8047 秒，最慢帧不能作为精确墙钟等于 0.5 秒的证据。原片 2.27 至 2.46 秒见图标从左方英雄向税点移动，后续多英雄接近与离开，35.5 至 37.75 秒见税页、日报和领取后余额变化。物资 76001 至 76004 增加 5、4、4、4，税 22 手领，重启保持，未把本组当自然来源。
7. CodeVerify 的 343 个手写运行时文件、14 个系统、766 个命名输入均无 error。10 条 review 含 GamePlugin 条件编译及配置缺失处理、Actor 初始化、BattleEntryEntity 失效入口、BattleRandomMapCellView 空槽、ExploreEntity 非法事件、UIHero 空技能、HomeEntity 角色初始化、HomeScene 启动失败、TaskEntity 奖励接收方。未见这些空值检查绕过事务。BattleEntryEntity.SelectRandom 重复检查过期两次，列为轻微冗余。静态检查不证明运行时持久化、异步清理与回调归属。
8. 主线仅核实原 26 项参数及生成枚举。实际路径是 BattleSystem.ReportProgress、ReportSearchProgress 与 TaxSystem.RefreshTaxPages → TaskSystem.OnProgress → 已激活任务 TaskEntity.Apply、Matches → collection.Save。17 项随机胜利映射 7，4 项税领取映射 72，4 项指定地区品质映射 5 并匹配两个参数，1 项付费搜索映射 23。当前批次没有令 26 个目标实际接收和拒绝对应观察的证据。

## 尚需验证

- 工具失败。蓝色和地区 2 在读取旧档 unlockedAreas 时 KeyError，未进入业务。search-declared-input 含 83009×1 与短时入口，但 search-before-expiry-save 已是上一自然链三个实例、余额 0。短窗和支付前提均未成立。自然结算中心点击超时，后续第二真实 attempt、材料本人实走、税和事件分别领取与重启未验。
- 未覆盖。已付集结中断后恢复、取消不退款、同场换位及倍速保持掉落、资源未齐拒扣、一路胜总败与全败、无事件奖励、任务 26 项实际观察、跨日提交和中途领取、真实中断后的队列。后继地区或临界输入必须声明。声明税点链可复用，仍缺正常自然提交过程。
- Console。natural-console、blue-console、area2-console 相同 4 条 `Release of invalid GC handle. The handle is from a previous domain.`，无来源堆栈，不能累加为 12 次。search、tax、final 的错误数为 0。下一轮核查域重载与业务时段，不能称第一轮全程无错误。

