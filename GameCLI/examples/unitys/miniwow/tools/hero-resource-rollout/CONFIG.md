# 正式表与导出

使用现有 tools/e2cs/e2cs.csproj 经 dotnet build 后执行 config/bin/Debug/net8.0/e2cs.exe -i <input> -o <output> -f Config。输入为 config/prop*.xlsx 的隔离副本，工作区 client/Library/GameCLI/HeroRollout。机器仅安装 .NET 10，子进程使用 DOTNET_ROLL_FORWARD=Major。核对 [validation.json](validation.json) export 的 35 份正式 bytes，重新导出的字节全同，包括 LanguageConfig。未回写用户语言表，无需重装相同配置。没有修改生成代码及 bytes。

- tbhero 按实际表序读 ID，57 行无重复。HeroGrowth 对品质、职业对应 BlacksmithHero.Trade、碎片转换与解锁、星级、等级组等逐项核对。HeroResource 两标志各 57。RecruitHero 初始英雄 125 的 ActorID=0 为特殊入口，场景由 VillageSetting 和 Actor 1 接管。其余 56 项按 RecruitHero 和 ExploreDispatchHero 的 ActorID 及原生路径交叉核对。
- 原 tbherocallpool 41 条，本地按已批准扩展增加 16 条。当前 4 池分别 5、10、17、25。按等级权重，32 人从 1 级可进入候选，25 人从 2 级可进入。RecruitResult 4 行服务特定历史结果，动态抽取使用独立池和成长配置。未调整概率或资格。
- HeroSkillMap 保留全部 1368 个英雄星级行。570 直接技能加 12 委托，729 效果、575 Buff、10 BuffPlay、22 BuffShow、105 FightPlay、50 FightProjectile。校验脚本按来源逐键比较顺序与并行数组，检查 111 个历史类型集合。详见 [技能检查](skill-validation.json)。

复算顺序为 python -B tools/hero-resource-rollout/skills.py、python -B tools/hero-resource-rollout/models.py、python -B tools/hero-resource-rollout/verify.py。在产品根执行，需本机原件与忽略目录证据。models.py 遇 158 缺 mining 会先写报告再非零退出，应检查 issues 后独立运行汇总。verify.py 的成功表示记录可复算，工单状态另判。
