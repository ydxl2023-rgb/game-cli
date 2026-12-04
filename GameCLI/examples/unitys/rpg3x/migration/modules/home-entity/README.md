# HomeEntity 首个玩家 Hero（2026-12-04）

## 初始化来源

旧 XMasterEntity.InitHeros 遍历 Type=Hero 的角色配置、按配置ID排序，再 AddHero→XHeroEntity.new→XUnitEntity.Init，负责属性、默认技能、装备、天赋的初始化。旧玩家实体拥有 Hero，场景不是持久数据的所有者。

本次沿用持有和构造层次，由 HomeEntity 担任当前单角色本地版本的持久所有者。首个配置仍来自 CONST_HOME_RUNTIME.heroId，沿用已有存档位置与持久ID，不改成 Lua 列表序号，也不一次创建全部角色。新玩家的首个 Hero 解锁并保存；已有有效存档恢复成长与装备。当前角色选择是配置驱动，不宣称迁移了完整招募/英雄列表。

## 数据与世界生命周期

HomeEntity : XEntity 使用 [Initialize]，由现有 GamePlugin.InstallEntities/XEntityManager 启动扫描创建；构造时不读配置或文件。InitializeHero(characterId,path) 只在首次进入 Home 时读取/创建，成功完成验证和必要保存后才安装 hero。相同配置和归一化存档路径重复初始化返回 false，保留同一个 Hero 及未保存进度；不同身份/路径明确拒绝，不偷偷覆盖。

HomeWorld.PrepareActors 读取运行配置、构造既有 StorageKey 路径，再 QueryEntity<HomeEntity> 并初始化。HomeSystem 继续只持有 HomeWorld，不新增 Hero 缓存。HomeWorld.InstallLogic 读取 home.hero 的移动速度创建 HomeLogicWorld；现有 MasterActorFactory 创建 MasterActor，进入 Fight 后安装 AIMaster，通过摇杆/键盘/点击控制，Render 接收逻辑帧。

流程：HomeEntity.hero（持久业务）→ HomeWorld（初始化桥接）→ HomeLogicWorld / MasterActor（本次场景实例）→ AIMaster 手动输入 → 渲染帧。

HeroEntity 与 MasterActor 是同一个玩家角色在业务层和战斗层的两个对象，不混用生命周期；本次沿用既有速度转换，并未新增完整装备/天赋属性到 Actor 的转换。scene actorId 仍为配置的世界局部ID，heroId 为持久角色ID，两者不强制相等。

退出场景：LogicWorld.Shutdown 释放 Actor，HomeEntity.SaveHero 保存 dirty 进度，随后卸载表现资源；HomeWorld 只放开 HomeEntity 引用，不销毁 hero。再次进入用同一个 Hero 创建新的手动 Actor。应用 EntityManager 关闭时 HomeEntity.Destroy 才释放 Hero。Destroy 本身不写盘；已授权业务变更需 SaveHero，当前 Home 关闭已接入这一保存入口。

## 存档与失败

继续沿用 Application.persistentDataPath/StorageKey.For<HomeSystem,HeroEntity>(heroId)/配置ID.json 与 HeroData v1。坏主档可恢复备份；错角色、文件系统失败不留下半初始化 hero。SaveHero 仅在有dirty角色时写盘，成功才清dirty，失败可重试。已有存档若首个Hero为锁定状态，会先解锁并保存，确保当前玩家可操作。

## 验证

3353项独立实际源码断言通过（旧3328+新增25），覆盖初始化、复用、未保存数据保留、保存重建、备份恢复、错身份/路径、初始化和保存IO失败、解锁旧档及Destroy边界。测试宿主替代XEntity生命周期和Initialize标记，真实管理器/场景接入由Unity单独验证。

代码无error，6个既有review保留；架构无issue。证据 runs/20261204-home-entity。未进行Player或手机验收。

Unity真实管理器与Home回归PASS ALL：World引用manager-owned HomeEntity、其Hero为解锁玩家数据且Actor安装AIMaster、移动速度来自该Hero、退出保留同Hero、重进创建新手动Actor。完整摇杆/移动/转向/动画/分区导航回归通过。清理临时脚本后最终编译通过，Console error 0。
