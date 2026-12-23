# 原件、反查与口径

路径起点为产品目录。原件行号以 research/code-study/managed/decompiled/HotUpdate 为根，产品行号以 client/Assets/Scripts 为根。UI 包名区分大小写。以 [基线](baseline.json) 的树摘要和本轮日期为准。[原件覆盖](source-coverage.csv) 用 type 和 key 联合定位，[原方法](operations.csv) 用 file 和 line，[子功能](features.csv) 用 feature。系统可有多个入口，页和协议可能共享。来源归属是追查方向，直接调用证据优先于包名和同名符号。

## 版本与可复核边界

- 原托管代码见 research/code-study/managed/MANAGED-REPORT.md 和 manifest.json，原表以 research/config-study/provenance.json 对应的 JSON 为准。未将本地 106 版缓存中的热更包替换进原研究目录。两个版本的热更和配置包不同，不推断还原代码和最新缓存逐字一致。research/code-study/packages 下可读的是清单与恢复说明，未见可直接打开的 game.js 正文，未执行第三方脚本。server 仅 README，无法推断原服奖池、时区或活动投放。
- 只读漂移检查返回 stale，记录 196 项。含 development 的 HomeEvents、Loading、Settings、Mail、Shop、工具与第三方示例。当前 HomeEvents 的 Profile、Avatar、Mail 是参考枚举。Miniwow 没有因此自动获得邮件能力。复核 client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs:646,852,868 和 Systems/Login/LoginSystem.cs 的泛型打开、就绪、取消订阅和立即关闭。漂移仅作版本提示，未更新共享基线，未把 development 模板当成产品现状。
- [正式表](excel.csv) 28 个工作簿 149 张工作表。143 张同名导出 data 行数吻合，另 6 张为 Home 和 IdleProductionUI 资料页。逐字段比对限章节专项。读取前重置工作表读取范围，避免 FunctionSystem 的旧维度漏掉 10021 StatueSystem 和 10022 ManorSystem。GamePlugin.cs:263、284 按 InstallOnStartup 和 ClassType 匹配，Active 控制模块激活，MasterSystem.OnSystemActive 按需加载。22 条注册和原路线图 22 组恰好同数，职责并非一对一。Home 持有英雄和多种存档分部，Actor 等提供共用层。GM、开发宏与真实发行路径分开。
- 覆盖原 4,239 个 C# 文件，其中 940 个逻辑和辅助文件、766 个表类型、2,533 个协议目录文件。协议注册伴生文件合并到 1,269 个类型。BootModule.EnterGame 注册 36 个代理，WaitForProxies 后 AfterRequestData，按开场、重连团战或村庄进场。重连重新等待并发消息，退出释放代理并清理引导。1,038 个代理及管理器方法见 operations，保留批量、取消、重置、查询、通知和回调分支。caller_candidates 可能含重载或同名调用，不能单凭命中签收。
- 原表 166 份共 109,500 行。source-coverage 原表行列字段、系统用途、直接 Tb 读点，30 表未检出同名直接读取，仍须核生成属性、共享数据或服务投放。另有 80 开放、20 主活动、37 活动、8 菜单、21 建筑、5 试炼、6 支线解锁、258 商品逐条记录。71 个无主归属协议为元数据或响应等，保留类型名和追查线索。Regist、FameTech、FameShop 缺独立可达证明。UIPlayModeView.OnClickMore 仅提示敬请期待，翡翠秘境、竞速秘境、组队地下城不加系统数。未发现独立好友管理、独立回流系统或另一个与藏品不同的遗物系统的充分入口依据。
- 全部 381 个页面键中 6 个 GM、测试或编辑器键排除，7 个跨服键缺创建器，27 个未在原逻辑检出直接字面打开。其余存在引用仍要核条件。ViewDefines.creator 与 ShowView 交叉定位，原件以 [组件](asset-components.csv) 中 package/name 连接控制器、子组件和转场，产品绑定见 asset-unity 的 consumer 和 exampleReference。UIExploreTrainView、UIExploreCardView 等短声明不可单独立项。静态索引无法证明服务端实际开放或动态画面一致。

## 操作与消费

|路径|原始提交和反馈|当前边界或影响|
|---|---|---|
|菜单、府邸和试炼|UIMainFunctionBtnsCom:71–123、UIMainTabsCom:85–121,193–213、UIPlayModeView:152–167，经开放判断再开屏或弹窗。邮件绑定红点 111001|本地塔、竞技及圣印已有入口。藏品需 63213 和开服第 2 日，宠物 63509 和第 7 日，书 63817 和第 15 日。均在已配主线段内出现条件。不能声称前 40 章已复刻所有同期玩法|
|活动与市场|UIMainActivitiesCom:173–187,474–535 接活动开关、红点和推送变化。首充、签到、试炼、模板、冲刺、商城、魔术夜、转盘、限时、榜单、订阅和分享分发不同页|本地部分活动各自装配，缺通用运营期和服务投放。FirstRechargeSystem.cs:107,211 的测试领取不代表支付。SDKProxy 按支付成功和到账通知分开处理，不能仅按按钮成功发奖|
|建筑与商店|BuildingInteractiveModule:455–480 区分祈福、旅店、医院、装备。UIShopBuyView:183,186,189 分别为拍卖、公会、普通购买。ShopProxy.RequestShopBuy 实在 UICardExchangeView:70,93|ShopSystem.CommitSelection 经 ShopEntity.Confirm 扣款、限购、入包。交易行本地材料可用，未证明完整线上装备市场。BlessProxy 的建筑祈福与 AuraProxy 的领地增益独立|
|背包和来源|UIBackPackView:116–136 按英雄、图纸、普通、随机、自选、合成分流。ItemProxy:210–265 收响应后通知，随机与自选受效果判断。Jump 指向来源并非已有消费者|本地有余额、专属货架和奖励，缺通用背包完整返回链。物品静态可用标志不代表玩家能操作|
|自动使用与保存|原 tbitem 有 5,100 项、3,934 项自动使用、548 项可使用，标志可能重叠。12 类自动效果含圣印和符文各 1,600、宠物 303、装备 197、英雄 57 等|HomeVillageEntity.cs:1344–1372 按招募激活、塔物品、自动白名单拒绝、普通入账处理，成功后写 receipts 并 Commit。1700–1717 持久化后替换状态。成长试炼、签到有独立检查。禁止凭库存余额推断符文、宠物和装备属性已生效|
|属性进入战斗|PetProxy.Equip、BookProxy.RequestReplaceSkill、RelicProxy.UpStar、StatueProxy.RequestTotemRuneAdd 均有独立业务|本地已有 Hero、Blacksmith、Statue、ManorAura 分部，不能据此认定上述额外属性已送入战斗。ManorWorkerFetter 有源表但未检出生成配置的直接业务读取。英雄页宠物按钮有不可用提示|
|任务与返回|GuideManager.cs:98–134 由 TbGuideTask 驱动并释放消息模块，tbguide 的 DenseFog 与分组语义不混用。TaskProxy.GetSideTasks → UIMainView.RefreshSideTaskCom，订单由 UIOrderTaskView 请求|TaskCollectionEntity.cs:36,125,324,371 读写快照与对账，TaskSystem.UninstallTasks 清协程与页面。主线领奖不构成支线接取、订单提交和每日观察。日常只在页面 Presented 后核身份，缺七类进度|
|设置和平台|UIGameSettingView:218–352、399–442 包含授权、复制 ID、头像、兑换、订阅、选服、停用、隐私、关闭、30/60 帧和音量持久化。UIManorAirplaneView:115 和 UIManorResRefreshView:223 等待激励回调|本地登录与回登录不代表账号服务。无可签的微信、真实广告与支付链。未经授权不补成功回调|

[物品矩阵](items.csv) 的 source、cost、other 使用原 JSON 的表名、1 起行号及嵌套字段。按 Id 与 Num/Count 对和字段语义分类，22 个有成本但未命中同结构来源的 ID 需要反查标量、掉落或运营发放，不能断言绝版。excel_candidate 是含道具语义列中的数字命中，须剔除同值数量和别名。长记录应使用 Python CSV 并提高字段长度上限。原表 [1,397 个任务](all-tasks.csv) 均有正式 Task 定义，78 种条件只在主线用 43 种，其余需按各自系统验证。未领取、未派发与没有定义分开。
