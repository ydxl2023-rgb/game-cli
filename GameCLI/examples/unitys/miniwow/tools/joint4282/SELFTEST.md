# 联合自测 · 2026-12-30

原始文件在 client/Library/GameCLI/Joint4282。候选目录中的 [窗口索引](movies.csv)、[PTS 与命中](hits.csv)、[逐项断言](check.py)和[实测结果](checks.json)配合各运行目录下 capture/capture.mp4、video-timestamps.tsv、manifest、几何和 ledger 回查。未复制个人存档进版本库。Read.mjs 读取 PostgreSQL 全记录到 baseline.json。所有操作在 Editor 的 MINIWOW_SAVE_DIR 隔离空间进行，stage.py、items.py 仅解包未平移原件。未更改系统时间。

## 竞技场

见[逐项历史对照](arena/README.md)。本轮首次登录 171330，171427 关签到、首充进入试炼，171450 打开榜单后退出，171533 从 404 重入，171611 停 Play 后重登，171956 完整重启后登录、再开和返回。八次保存的 arena 与原档仅有 revision 16→17、day 和 periods 三字段差别。全包首次仅 70042 增 2000、81001 增 10，此后两项和 70041 不变。排名 1、积分 1210、参与 7、购买 0、兑换空。旧记录与阵容未变。第一个周一不补发，日、周各一次，用原表 401001、402001。二次登录无弹窗重发，临界日结算无独立奖励弹窗，直接入账。64226 未派发。

171533 的 4.432 秒进入榜单，安全区 y=72..2304 命中 1 层，挑战和返回在界内，恢复后依次切 1920/2160/2340/2400。长屏第 7 行可见，15.764 秒返回。171450 旧辅助探针 count=0 不作安全区证据。挑战、对局、取消、战报、重复结算、活动观察及引导按未经修改的历史路径复用，部分往期原片已清理，依据独立签审与原始存档。离线 14 次拒绝另见 arena。

## 主线奖励

[逐项奖励](matrix/README.md)及[实际使用](consumer/README.md)。原 TaskProxy.TaskReceiveRequest 将激活与普通展示分开。development UIRewardEntry.Unref 仅释放展示，目标 UIWidget.Unref(VM) 核绑定后释放，未改资源生命周期。现有 HomeVillageEntity.Grant 和 HomeRewardView.PlayTaskRewards 各自遍历全表。改为 RecruitEntity.TryGetActivation 使用生成表 IReadOnlyDictionary 的实例作弱键，沿用 HomeVillageEntity.RelicAttributes 的 TryGetValue / GetValue(table, callback)，正 ID 建唯一索引。重复配置在首次建索引即报错。未改原有发放时机、事件、预制或分包。index.ps1 以实际程序集两次重载 4 条正映射和 8 个反例，旧引用不复用。零数量拒绝无突变，已拥有 138 再激活只增 10 专属片。原提交防重仍由任务和村庄收据负责。

172059 自然 60644 原件进入，172117、172156、172230 完成三次单抽，次数 3→6，重复英雄展示直接结算碎片。172257 关闭结果及招募页后 11.763 秒点任务。普通金币 24098→24108，英雄 138 仅新增一次，队列 newHero=true，碎片 0，背包未留 30138。11.8 秒转场，12.0～12.5 秒人物、光柱、圆环和技能出现。1920、2160、2340、2400 同页，18.883 秒点击关闭后回主城。172348 新编辑器登录无重放，同一收据，英雄 1 星 1 级，经验从 0 到 120 有两条探索来源各 60。背包及展示未新增补给。旧路径的安全区及引导按机制复用，未在此奖励弹层模拟切口。83035 仅有离线成功和历史拒绝，真实持药正向 UI 无合法输入，非主线要求补给。

13 片 5563 帧，27 次 down/up/click，哈希及单调 PTS 通过。三个未派发请求排除。171450 退出榜单后需重新开试炼，171749 热编译后停在 HotfixSucceed 登录按钮未出现，重启 PID 29108 后正常，另两次冷启正常，未定位该次热编译停滞原因。172156 重复英雄无需新英雄弹层，转点实际结果页。未将失败请求计成功。正式代码检查通过，默认架构有 10 个 OXA_CONDITIONAL，symbols.mjs 对 5 组符号各 703 文件 22 系统无问题。源码研究基线 stale 未刷新。用户库两份规范化 SQLite 镜像与最终只读副本一致，恢复两项 Unity 会话值后 changed 为空，正常编辑器非 Play。
