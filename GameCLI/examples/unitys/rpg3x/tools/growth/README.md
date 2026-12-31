# 英雄成长第一阶段

本阶段完成 G-03 至 G-06。进入「村庄 → 英雄」可查看每名英雄的当前战力、目标战力、饱食百分比和雇员日薪。战力不足会在列表中标色。装备求助邮件、建筑升级、分级产品和材料采购仍按[后续任务](../../plans/hero-town-growth.json)推进。

## 策划调参

[正式表 propHeroGrowth.xlsx](../../config/propHeroGrowth.xlsx) 按角色模板和等级取行。首版覆盖 24 个模板的 1 至 100 级，共 2,400 行。ID 为 HeroId × 1000 + Level。HeroId 取 propCharacter 的模板 ID，同一角色的多个存档实例分别记账。

| 字段 | 用途 |
| --- | --- |
| Capacity | 饱食上限。默认从 100 起每级增加 2 点。 |
| Salary | 雇员完整日薪。默认从 5 金起每级加 1 金，村长为 0。 |
| BasePower | 对应等级的裸装基础战力。 |
| GearPower | 建议的额外装备分值。 |
| TargetPower | 目标战力。当前表等于基础分加装备要求，实际比较直接读取此列。 |

改动模板后，检查属性等级覆盖、复合 ID 唯一性和目标分之和，再用现有 e2cs 管线导出配置。游戏只读正式导出数据。[rules.json](rules.json) 和 [REPORT.md](REPORT.md) 用于离线经济试算，命令 `python -B tools/growth/simulate.py --check` 检查试算回归，不能代替正式表逐行核对。

## 行为和存档

- 升级及旧档登录按原比例换算饱食值，保存上限和扣减余数。1 点对应 60 个存储单位。按百分比判断，低于 70% 才去买餐，10% 及以下饥饿，恢复至 20% 解除，80% 起获得精力。食物仍回复固定点数。移动时延后进食，远征期间暂停小镇消耗。
- SQLite 升到 54，hero_payroll 按存档英雄 ID 保存日期与未投递应付额。新增雇员首日按剩余分钟向上取整，已有历史工资信的老档不追发。跨日按新日薪累加。4 级中午入职的首日为 4 金，完整日为 8 金。
- 有应付额时，雇员在需要用餐且旅店营业，或不够付餐费时申请工资。投信时锁定金额，后续欠薪继续单独记录。村长批准后镇库和英雄钱包同步转账。缺钱保留信件，审批校验投信时间，重复审批不重复扣款。药费最高收取钱包余额，救治不因余额不足而中断，镇库仅记实收。
- 永久战力以基础分加装备与常驻天赋的实际属性增量计算。复用已有权重，避免主属性和派生属性重复计分。临时战斗状态不参与。EquipmentPower.TryPreview 在副本上试穿，职业和双向部位互斥与穿戴共用校验。原一键穿戴继续按单件评分排序。

## 接入约定和验证

依据 development 的 GamePlugin.ReadConfigFiles 与 IConfigData，rpg3x 沿用 GamePlugin.LoadConfigFiles 读取生成表。按 XEntity 生命周期从角色快照重建常驻属性，按 ISqlSession 事务结算工资、治疗和世界存档。HomeVirtualWorld 在逻辑帧边界接收工资资格、余额与上限快照。界面不写库。

[Unity 回归](../../runs/20261230-hero-growth/verify.txt) 共 32 项，含全表逐行读取、旧档重登、击杀升级、午间入职、欠薪、重复审批、急救扣款、实际穿戴和村庄总览。[总览截图](../../runs/20261230-hero-growth/heroes.png) 和[编译后控制台](../../runs/20261230-hero-growth/clean-console.json) 保存在本地 runs。另有[配置核对](../../runs/20261230-growth-excel/verification.txt)、[饱食测试](../../runs/20261230-growth-client/probe-results.log) 与[装备试算](../../runs/20261230-growth-gear/verify/evidence-staged.log)。

[HeroGrowthProbe.cs](HeroGrowthProbe.cs) 为 Editor 隔离回归工具，依赖本机专用的 v52 测试样本 client/Library/GrowthTests/live.sqlite3 和已存在的 runs/20261230-hero-growth 输出目录。样本含 4 级英雄 6、英雄 7、旧工资信和既有任务。工具复制样本到独立路径后才修改数据。测试时暂放在 client/Assets/Editor，编译完成后在 client/Library/GrowthTests/request 写入 verify，从登录场景进入播放。日志末行应为 DONE。退出播放后向同一标记文件写入 remove，由 AssetDatabase 删除临时脚本和 meta，重新编译。样本和临时数据库不随工程提交。
