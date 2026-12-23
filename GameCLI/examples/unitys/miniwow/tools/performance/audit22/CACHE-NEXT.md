# UI 资源引用单独修复提示词

> 历史参考。下文的测试场景及预算可复用，范围与授权已由两阶段计划替代。请使用[第一阶段新会话提示词](PHASE-1-PROMPT.md)，本阶段冻结 Oathx 框架。

请在 D:/sv_client/game-cli/GameCLI 开展 Miniwow 的 UI 缓存引用计数修复，范围为 tools/performance/audit22/issues.csv 中 UI-R1、UI-R2。优先英雄、布阵，其余页面复验。本工单独立于 NPC 标量读取优化，建立自己的前后对照。授权修改本范围正式业务代码与必要测试、生成器、文档；若涉及共享 Oathx 包，先确认仓库维护、引用版本和同步方式，再在本地可维护源中做必要最小修复。不要直接修改 Library/PackageCache、覆盖未提交修改、提交或推送。不要开发章节、运行 Android 真机或变更画质和玩法。

读三层 AGENTS.md、Miniwow Skill 和工作流、Oathx 索引、development-rules、widget、widget-extension、bundle 等实际模块及 development 入口和相关章节。执行源码漂移检查，查看实际参考方法、调用方和重载，记录所有权机制与产品差异。按最新 SQLite、存档安全规范核验双备份和前后哈希。只在全新隔离工程、独立公司与独立目录用已验证来源的合法档，先证实 Player 选库路径，无正式档回退。使用最新 pwsh.exe，保留用户现有 Editor，Unity 仅有一个操作者。不得启动带 PlayerConnection 的新构建或更改防火墙。

读 audit22 的总报告、CACHE.md、RENDER.md、framework/review.md、ui/README.md、core/data/advanced/refs.csv 和各页开关原表。在修改前先复测第 113 章，记录每个请求和释放的规范地址、类型、消费者、实例、异步代次、成功失败取消、取得与归还数、剩余所有者。检查 UIHero 预热、布阵列表、MetadataSyncFactory、UIResourceManager、UILoader、UISystem 以及 XBundle 的边界。定位累计增长的真实调用链。保留冷加载并发合并，明确预热持有与独立绑定，确保相同键重复请求幂等或有准确对应的归还。不能猜测 obj.name、全局清空缓存、强制归零、停用预加载、每次关闭即卸载、强制 GC 或调整自动回收时长掩盖问题。先证实计数正确，再评估是否需要额外回收。

进行成对的冷启动、热启动、30 和 100 轮开关、关 A 留 B 共享、同名不同路径、同地址多回调、加载失败、重复取消、迟到回调、滚动复用、异步切场、返回登录、重进及超过 60 秒空闲。逐键热轮净变化应等于实际所有者变化，无负值、丢图、串图、动画重置、重复监听、缺包或额外加载峰。其余已测 18 类页按原脚本复测。比较主线程分配、帧尾、图形内存、实例、缓存、活跃订阅和 Bundle 依赖。保留完整原始证据，安排独立只读复核与视觉动态验收，明确通过与缺口，不得把计数归零直接报告为释放了多少内存。
