# 旧工程世界状态与初始化对齐

依据只读来源XFightLogic.lua的Init/Start/InitStateMachine/OnLoad*/OnReady*/Run/OnFight*以及XFightCopy.OnReadyEnter，哈希记录见runs/20261204-legacy-world-states/source-hashes.json。

旧工程真实注册状态为Load、Ready、Fight、Dead、Reset、Over。数值来自programmer/config/common/define_enum_const.lua：None=0，Load=1，Ready=2，Fight=3，Dead=4，Over=6，Reset=8。公共枚举另有Story=7，但XFightLogic不注册，本轮也未实现剧情状态。此前Created/Loading/Running/Closing/Closed不是旧工程玩法状态，已移除。

对应实现：

|旧入口|当前入口与顺序|
|---|---|
|Init清空加载标记|Start重置sceneLoadComplete/fightWidgetComplete/herosComplete/preloadComplete|
|Awake.InitStateMachine|构造仅注册六组Enter/Update/Exit回调，不进入玩法、不加载资源|
|Start先收集解锁英雄，再SetState(Load)|PrepareActors先读取Home配置及持久HeroEntity，然后进入Load|
|OnLoadEnter.LoadAsyncLevel|Home.BeginLoad通过配置异步加载场景，完成后标记sceneLoadComplete|
|InstallFight回调标记控件，调用InstallHeros|Home先实例化验证摇杆界面，再构造逻辑角色与渲染模型|
|InstallHeros后PreloadAsync|出生帧和视图建立后标记herosComplete，再验证已加载模型及AnimatorController依赖，标记preloadComplete|
|OnLoadUpdate四标记全部完成|每帧四条件合取后进入Ready，不能只因场景加载回调完成就进入玩法|
|Run进入Fight|基类Ready不自动运行；Home.OnReadyEnter按XFightCopy模式调用Run，再通知HomeReady|
|Fight进入/退出绑定事件与角色|Home进入Fight才绑定AIMaster、相机和摇杆事件；退出解除操作，不直接销毁场景|
|Destroy/LeaveFight独立清理|Close/isClosing/isClosed表达资源生命周期，异步卸载完成后closed；Over不等于销毁|

产品差异明确保留：当前Home只加载配置指定的一名本地英雄，未迁移全部解锁英雄、敌人生成、装备刷新、完整战斗UI、音乐、特效预加载、死亡、重置及结算玩法。Preload验证真实已加载本地资源，不伪称已做旧特效异步缓存。Dead/Reset/Over保留与旧基类一样的扩展回调，没有填造业务结果。HomeReady通知在Home进入Fight、输入绑定完成后发出，保证原登录交接契约。

27项独立.NET验证通过：六状态、数值、PrepareActors顺序、四gate分别缺失时停留Load、Ready不自动Fight、Run后推进、Dead/Reset/Over不默认推进或关闭、异常清理、PrepareActors和OnLoadExit内重入取消。准备阶段取消后不得继续加载，Ready入口取消不得发送ready。

实际Unity运行结果及最终编译记录见runs/20261204-legacy-world-states。Player/移动设备和完整旧战斗玩法不属于本次状态与初始化修正验收。
