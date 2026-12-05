# 服务器安装与首次角色初始化分离

用户纠正：安装 LocalServer 不应读取 HomeRuntimeSetting、创建临时 HeroEntity 或带入默认角色和旧存档路径。可配置常量统一进入产品 propConst.xlsx。

## 常量表

复用现有 config/propConst.xlsx，通过 Unity CLI dry-run/写入并由 e2cs 导出：

|别名|NumID|值|用途|
|---|---|---|---|
|CONST_INITIAL_HERO_ID|90002|10001|首次创建角色的配置 ID|
|CONST_INITIAL_HERO_LEVEL|90003|1|首次角色等级|
|CONST_LOCAL_DATABASE_FILE|90004|home.homeentity.hero.sqlite3|保持已有数据库路径|

CONST_HOME_RUNTIME 删除 heroId，只保留 Home 的战斗/表现运行参数。HomeRuntimeSetting 仍用于 Home 自身 tickRate、出生位置等场景参数，不再用于服务器或角色初始化。后续需要的产品常量继续维护在本表，不在安装代码硬编码。

## 生命周期与职责

GamePlugin.InstallLocalServer 只按常量取得文件名，new DataBaseService(path)、new LocalServer(storage,version)，然后注册原生成 RpcInterface 和绑定 Tcp/Http 本地会话。数据库构造不打开文件、不创建玩家、不访问 Entity。

LocalServer.Login 校验票据后调用 DataBaseService.Login(accountId,serverId,CreateInitialHero)。DataBaseService 在一个事务中保存账号、检查角色是否缺失，只有缺失时执行服务器初始化回调并插入完整角色图。任何异常回滚账号与角色；成功提交后 LocalServer 才颁发 sessionToken。

CreateInitialHero 读取新增角色常量和角色配置，生成 HeroData、技能、天赋及初始装备。正常初始化不创建临时 HeroEntity；装备默认数据复用现有 ItemEntity 数据模型。原 HeroEntity 仍由客户端 HomeEntity.ApplyHero 根据服务器结果创建/恢复。

ReqEnterHome 不再携带 characterId，HomeWorld 不指定初始角色；EnterHome 只读取已提交角色，不创建角色。已有账号角色不会调用初始化工厂，所以后来修改初始 ID/等级不会覆盖或阻塞已有角色。

DataBaseService.ImportLegacy(path) 是显式一次性迁移 API，仅空角色表允许导入，保留原文件。安装和正常登录不再自动查找或导入旧 JSON。现有 SQLite 存档继续使用同一路径和 schema 2，无需重建。

## 依据与验证

沿用 development 的配置加载顺序与常量导表、原 Rpc 会话机制，以及目标 SqlDatabase.Transaction；不改生成器或 development。产品差异来自用户授权：初始化是 Login 业务规则，存储事务属于 DataBaseService，场景参数不作为服务器配置。

证据目录 runs/20261204-server-initialization：导表 export.log；真实生成/RPC/SQLite 独立验收 acceptance；产品代码/架构 code.json/architecture.json；Unity 运行 unity-result.txt 与同旧版本的身份/角色快照对比。具体最终结果以各结果文件为准。未验证远端服务或新增 Player 发布能力。

最终验收：19 项真实生成/RPC/SQLite 断言通过，包括首次初始化原子性、初始数据与原角色规则一致、重开/旧 schema 迁移及显式旧档完整精度导入。Unity 完整 Home 验收 PASS ALL；临时探针已移除，最终编译通过、Console error 0、代码与架构 error 0。
