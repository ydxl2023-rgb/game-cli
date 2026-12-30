# RPG3X 迁移状态

## Home 地形与寻路网格裁切（2026-12-30，Unity 实机验证）

地形和导航同步缩为 192×192，每格 1 单位。保留所有建筑、道路和刷怪点。地形与导航两份资源合计从 39.38 MiB 降至 1.98 MiB。使用隔离存档检查 81 组镜头和旧坐标恢复。[裁切与验证](modules/home-terrain/README.md)

## 裁缝店、珠宝店与铁匠铺界面（2026-12-30，Editor 自测）

三店共用商品、打造、订单、升级四页，接入背包、战力、补货任务与现有顾客账本。商品价格、配方和升级为预览。未改存档结构和原营业结算。[界面与配置](modules/home-ui/workshops.md) · [隔离验证](../runs/20261230-workshop-ui/verify.txt)

## 英雄发起裁缝店与珠宝店建设（2026-12-30）

伊芙发起裁缝任务。第 8 关回收切割轮，银行改为独立推进。第一章首领掉落未加工宝石，拾取后由加伦提出修复珠宝店，施工后才防守。沿用存档版本 54。[建设顺序](../BUILDING_UNLOCKS.md) · [隔离回归](../runs/20261230-gem-verify/verify.txt)

## 英雄成长第一阶段（2026-12-30，G-03 至 G-06）

英雄上限、日薪与目标战力读取 24 个模板的逐级配置。村庄英雄页显示当前与目标战力。存档升至 54，饱食比例、已投递工资与未付账款分别处理。医院只入账英雄实付药费。[实现与规则](../tools/growth/README.md) · [32 项实机检查](../runs/20261230-hero-growth/verify.txt) · [村庄总览](../runs/20261230-hero-growth/heroes.png)

## 远征停刷与伐木场收款（2026-12-30，Editor 自测）

出发后暂停 Home 逻辑，拒绝刷怪和袭击排队。返村恢复原有怪物与任务，重新检查当前剧情防守。雇工后普通木材订单在顾客付款时记营业收入，村长到场后收款。已有存档升级至 53，历史已付订单不再发钱。[流程](modules/village-orders/README.md) · [回归日志](../runs/20261230-migration-town-receipts/verify.txt) · [收款实机图](../runs/20261230-migration-town-receipts/receipt.png)

## 暮色森林首次建设与关卡材料（2026-12-30）

[建设任务与实测](../BUILDING_UNLOCKS.md)已接入。首单后追击到晚钟镇、老松锯木场，施工后仍需雇工、首批入库和保卫伐木场。规则 51–60 接铁匠铺、裁缝店、金矿、珠宝店、银行和章节首领。序章以井边短战、医院保卫与篝火守卫发放五件专件。

首次建设使用存档版本 52 的迁移。旧建筑无需重建，未施工但已取得旧关奖励时仅补部件。已验证新档井边战斗、商人对白、第二关未领取物恢复、原队进入第三关和返村施工。第 4–9 关通过任务与数据事务测试，未对每关做实战平衡验收。经济系统后续里程碑仍暂停。

## 生物工坊首批 30 个怪物（2026-12-30，self-tested）

角色 28024–28053 已导入 Data/Monsters，含每个角色 8 段原动作、两套攻击帧、独立体型、同号 AI 和掉落组。Home 及关卡刷怪池保持原样。Unity 登录页逐个经角色工厂验证加载、攻击、受击和死亡溶解，30/30 通过。全项目静态检查仍有原业务脚本问题，详见报告。[导入与复核](../tools/workshop-monsters/README.md) · [实机图](../runs/20261230-workshop-monsters/unity.png) · [配置](../tools/workshop-monsters/configuration.md)

## 雇佣角色乘狮鹫到岗（2026-12-29，self-tested）

雇佣后共用驿站接送和落地交接。隔离存档通过伐木工砍树入库、矿工开采交矿、英雄雇佣及重登恢复。测试通过游戏任务请求触发，镜头在测试中对准各岗位。[配置说明](modules/task-system/director.md) · [实机画面](../runs/20261229-migration-hire-flight/mill-orbit.png)

## 伐木工到岗（2026-12-29，self-tested）

任务 59018 改为从堆场报到，新增绿色工种名和报到特效。用已有存档副本验证重登，模拟雇佣确认后约 3 秒出发，25.57 秒完成首次入库。未重复执行付费步骤。详见[流程](modules/village-orders/README.md)与[截图](../runs/20261229-migration-lumber-arrival/arrival.png)。

## 村庄总览（2026-12-29，self-tested）

主菜单「村庄」打开总览，任务「查看库存」直达库存。英雄、库存和经营共用同一面板，按游戏日统计收支。隔离存档通过入口与切页验证，账本通过重开及跨日验证。[模块与验收记录](modules/village-overview/README.md)


## 战士坦多目标覆盖与持续仇恨（2026-12-29，self-tested）

持盾首领及同伴优先对全部可攻击参战目标各有效命中一次；BUFF 30101 按秒跨过正常转火阈值后增加攻击力 100 倍的仇恨，活动战斗内刷新，脱战/超距/死亡/武器变化后清理。未参战路过怪不纳入，未命中不算覆盖，其他输出形态不变。源 AI/Buff Excel 已导出。实际 AI/伤害/Buff 方法的隔离模拟覆盖 241 个固定步及 12 个脉冲，未改用户存档。详见 [坦克仇恨](modules/tank-threat/README.md)；未做全关卡长期平衡验收。

## 英雄天赋（2026-12-15，self-tested）

角色页红色按钮已接入天赋学习、升级、重置和 SQL 存储。第一组 17 个节点通过隔离测试，第二组缺少等级效果。详见 [天赋迁移记录](modules/talent/README.md)。

## 熔炉小火焰（2026-12-11，self-tested）

修复铁匠铺炉口新增小火焰及无阴影暖光，保留烟囱烟雾，沿用AmbientEffects/BuildingEffects生命周期。夜晚运行、暂停恢复、父级隐藏验证通过，Console零错误。详情modules/facility-repair/FORGE-FIRE.md。

## 夜晚地表反光修复（2026-12-11，self-tested）

纯色贴图改RGB24，消除Alpha=1被URP TerrainLit当成高光滑度导致的两个亮斑。Home夜晚实测通过，保留火堆照明；证据runs/20261211-terrain-matte。

## Home 草地、土路与火堆干泥地（2026-12-11，accepted）

最新按用户要求改纯色地表：三层共用1×1白纹理，通过层颜色呈现纯绿草地/纯棕土路；保留原道路及火堆干泥地分布和柔和过渡。纯色专项独立验收通过。Home场景/导航SHA256不变，Play核验高度全0、三层正确、控制台无错误；编辑视图独立验收通过。详情modules/home-ground/README.md，证据runs/20261211-home-ground。

## 设施 NPC 绿色头顶名称（2026-12-11，accepted）

八个 NPC 名称由 Facility.NpcName 本地化配置驱动，含用户确认的水井“村民”。绿色描边字幕跟随头顶，随 NPC 隐藏，退出清理；八名称专项及重登 PASS ALL。详情 modules/facility-repair/NPC-NAMES.md。

## 火堆与三座修复设施可攻击（2026-12-11，accepted）

补充火堆Building99993，保留铁匠99999/珠宝99995/裁缝99994；火堆归Buildings且变换不变。攻击包围盒排除粒子，Health0停用建筑常驻特效，修复换模和存档重入不会复燃。四目标真实近远程AI/死亡/SQL重开均PASS ALL、独立验收通过。用户存档未修改，未执行Player构建。详情modules/facility-repair/ATTACKABLE-FACILITIES.md，证据runs/20261211-attackable-facilities。


## 火堆大范围补光试做（2026-12-11，self-tested）

新增无阴影宽角暖色聚光灯，与原点光源共用昼夜权重。开关对比证明更大范围地面与周边物体受光，运行专项PASS ALL，代码检查无问题；尚未GPU性能测量，效果待用户反馈。详情CAMPFIRE.md，证据runs/20261211-campfire-fill。


## 中央火堆火焰与夜光（2026-12-11，accepted）

fire_850增加循环火焰与暖色无阴影点光源（用户后续要求大火：粒子尺寸翻倍、夜光半径14、强度18；证据runs/20261211-campfire-large），现有HomeDaylight驱动夜晚渐亮、白天关闭。日夜/无灯画面对照及暂停恢复、卸载专项PASS ALL，独立验收通过，编译无错误。验证当前HighFidelity质量档。详情modules/facility-repair/CAMPFIRE.md，证据runs/20261211-campfire。


## 铁匠铺烟囱烟雾（2026-12-11，accepted）

完整模型新增AmbientEffects/ChimneySmoke，复用旧工程烟雾材质并按4×4序列播放，6粒子/秒、最多40，无新增灯光阴影。FacilityRepairView在完工/已解锁恢复时创建，随世界暂停恢复并在关闭时释放。真实任务验证铁匠完工出烟；专项生命周期PASS ALL、独立复核通过、最终编译成功。未完成本轮完整七任务回归或Player构建。详情modules/facility-repair/FORGE-SMOKE.md，证据runs/20261211-forge-smoke。


## 铁匠铺修复任务（2026-12-11，功能验收通过，导航保留原烘焙）

设施5/任务62005接入通用RepairFacility，保留用户新的NPC站位；5金币修复、施工3秒、换完整模型、显示NPC、奖励10金币。新增RepairHidePaths隐藏两组独立旧木板，其他设施为空。完整七任务、旧Ready领取、施工中退出和重登PASS ALL，最终编译及Console零错误，独立复核通过修复/解锁流程。用户存档未重置。

明确限制：HomeGrid未重烘焙，旧木板隐藏后原范围内部分格仍不可走（5.5,27.5及9.5,26.5）；交互点路径可达。后续修复前后导航切换须保留其他物件阻挡，不直接清格。详情modules/facility-repair/FORGE-REPAIR.md；证据runs/20261211-forge-repair。

## 铁匠铺完整模型（2026-12-11，accepted）

按用户原图新增开放式石炉铁匠作坊，对应forgebase_building-60002红圈位置，保留原挂点、水平占地和破损资源。2620三角形、单材质prefab、FBX及可编辑Blender完成；正背面、Unity导入和原节点下占地检查通过，独立复核通过。炉火为静态几何，本轮未改设施5的任务/模型切换配置。详情modules/repaired-buildings/FORGE.md，证据runs/20261211-forge-model。

## 珠宝店与裁缝店任务/NPC（2026-12-11，accepted）

新增62006珠宝店、62007裁缝店，接原五建筑任务后；两者按配置扣费、施工3秒、切换完整模型后显示NPC。原默认开放废墟7在登录时按新任务门槛回锁，已完成建筑和角色数据保留。裁缝节点移入Buildings，新增NpcAnchor最终(5,0,43)/Yaw90，通过导航和实际Game视角遮挡检查；原七个站位不变。七任务完整流程及存档重登PASS ALL，代码/架构零error、Unity Console零错误、独立验收通过。详情modules/facility-repair/CRAFT-FACILITIES.md，证据runs/20261211-craft-facilities。本条覆盖前次模型尚未接入任务的阶段说明。

## 珠宝店与裁缝店模型（2026-12-11，accepted）

按用户确认的上方珠宝店、下方裁缝店新增两套完整模型，保留原废墟和Home场景。FBX、单材质prefab和可编辑Blender已生成；原挂点及水平占地保留，完整高度独立恢复。2332/2972三角形，UV2与Unity导入检查通过，Console零错误。详情 modules/repaired-buildings/CRAFT-SHOPS.md。尚未接入这两家店的新任务/NPC及修复切换。

## 建筑修复任务（2026-12-11，accepted）

旅店、医院、商店已接入配置驱动的 RepairFacility：到达交互点显示按钮，点击后事务结算，播放施工效果，切换完整模型后显示 NPC。商店使用用户指定双坡棚，旧模型保留。重复提交、旧 Ready、暂停、施工中退出与重登全部通过，Unity 完整流程 PASS ALL，独立复核通过。详情见 modules/facility-repair/README.md。本条将此前仅模型的阶段推进为已接入任务；未进行 Player 发布构建。

## 公共 UIJoystick（2026-12-04）

HomeJoystick 已抽取为 Systems/Common/UI/UIJoystick.cs；预制和图片位于 Assets/Data/Widgets/Common/Micros/Joystick。HomeWorld/HomeRenderWorld 使用公共类型，Home安装工具同步公共预制路径。组件仅输出输入状态，不依赖Home或Battle，未来世界复用同一组件/预制。脚本/预制GUID保持；脚本改名后的缓存引用问题已通过重新导入预制/场景解决，未新增运行时防御或自动查找。输入死区、多指归属、拖动、双实例隔离、禁用复位、主角移动动画与退出释放全部通过。详见modules/common-joystick及runs/20261204-common-joystick。

## World 目录整理与取消 IPlayWorld（2026-12-04）

已删除 IPlayWorld，PlayWorld 直接继承 XActionStateMachine；共享基类移至 Systems/World/PlayWorld.cs，7个Home世界实现脚本移至 Systems/World/Home。HomeSystem/HomeEntity保留Systems/Home。8个脚本通过AssetDatabase移动，GUID全部不变。28+27+42项世界/逻辑检查、代码/架构检查通过；真实登录进入Home、相机/摇杆/场景绑定及返回登录 PASS ALL。最新结构见modules/world-layout，证据runs/20261204-world-layout；下方旧记录中的IPlayWorld结构已被本条替代。

## RPC 接收方法统一 bool（2026-12-04）

全部3个手写 RpcServerCallClient 接收方法（LoginSystem.Host/Login、HomeWorld.EnterHome）已改为 bool，现有失败/忽略分支 false，正常接受 true。RPC运行时已支持反射调用且忽略结果，无需修改框架/生成器/发送协议。规范已同步，51文件检查零错误，真实登录拒绝、Host/Login→Home及返回登录验证通过，证据 runs/20261204-rpc-bool。

## bool 事件回调（2026-12-04）

rpg3x 的 XEventModule 新增 Func<T, bool> Subscribe 重载，复用原 void 注册路径；不消费 bool、不停止派发。LoginSystem.OnEnterGame 返回提交是否接受，无额外业务转发方法。六项实际源码事件测试、51文件代码/架构检查及真实登录/返回Login验证通过。规范已更新，证据 runs/20261204-bool-events。

## 登录删除额外防御状态（2026-12-04，覆盖前次保留结论）

按用户明确纠正，删除 LoginSystem 的 requestTimeout、pendingRequestId、deadline、计时 Update、请求身份跟踪和回复关联比较；Host → Login 直接按协议 code 执行。保留现有协议 requestId 字段的即时构造，不在业务系统持有。共享 development-rules 和 AUTHOR-STYLE 已禁止擅自恢复此机制；原超时/迟到过滤验收不再适用。证据 runs/20261204-login-direct。

## Systems 原作风格整理（2026-12-04）

已按 AUTHOR-STYLE 基准逐文件审阅并整理 Systems 下 50 个手写 C#：统一注释、换行与逻辑分组；精简 Login 顺序请求状态/地址失败处理、HomeWorld 透传和重复异常层、Hero 重复校验及 LocalServer 通信层重复检查。保留必要的请求取消、事务、数据精度、输入所有权与帧顺序契约。

51 文件（含 GamePlugin）代码及架构检查零错误；本地数据19项、核心27项、Home逻辑42项、状态机28项检查通过。Unity完整流程 PASS ALL，覆盖登录失败/超时/迟到、进入与取消Home、摇杆动画/转向、退出重进、长距离分区寻路及存档一致性。临时探针已归档并从Editor移除。逐文件审阅和原始结果见 runs/20261204-systems-style；未提交或推送。

## 原作代码风格基准（2026-12-04）

已重新阅读用户指定 rts3x LoginSystem/WebProtocols、LogicSystem、GamePlugin 相关生命周期，以及 UnityRpcExample 的原 RPC 示例。事实、写法、明确格式修正与检查边界记录在 skills/oathx/references/development/AUTHOR-STYLE.md，来源哈希独立记录。共享开发 Skill、RPC Skill、迁移 Skill 和本项目 AGENTS 入口均已接入；本轮仅整理规范，未修改业务 C#，不宣称 LoginSystem 已精简。

## GamePlugin 统一 System RPC 生命周期（2026-12-04）

Type/泛型 Load、Unload、UnloadAll 统一注册与清理协议；LoginSystem 删除自注册，HomeWorld 动态注册保留。安装和激活失败清理，重复加载/卸载不重复操作，延后删除完成前明确拒绝重载。详见 modules/system-rpc/README.md 和 runs/20261204-system-rpc。

## 同步事务返回值简化（2026-12-04）

SQL 提供 Transaction<T>，Action 重载复用同一实现。EnterHome 直接 Transaction(Read)，Read 单次查询主记录并明确处理缺失，保留完整图事务一致性；Login/Migrate 去掉外部结果变量。验证见 runs/20261204-transaction-result。

## LocalServer 拥有数据库服务（2026-12-04，最新）

GamePlugin 仅持有 LocalServer，提供平台存储根目录和版本并绑定 RPC 会话；LocalServer 读取数据库文件名常量，私有创建、持有和释放 DataBaseService。Dispose 幂等，安装失败仍释放服务器资源。此条覆盖下方 GamePlugin 并列装配数据库的历史结构。规则已写入 rpc-protocol Skill，并在迁移 Skill 主入口显式引用。验证见 runs/20261204-server-ownership。

## 服务器安装与首次角色配置分离（2026-12-04）

GamePlugin 安装只装配 DataBaseService(path)、LocalServer 和会话，不创建 HeroEntity、不读取 HomeRuntimeSetting。propConst.xlsx 新增 INITIAL_HERO_ID、INITIAL_HERO_LEVEL、LOCAL_DATABASE_FILE；原 Home 配置删除 heroId。首次成功 Login 在单一事务初始化账号和缺失角色，EnterHome 只读取已有角色，协议不再携带 characterId。旧 SQLite 路径和数据保持；旧 JSON 改为显式 ImportLegacy。详见 modules/server-initialization/README.md。

## 协议方法去 Req（2026-12-04）

Host/Login 方法名已同步发送与接收两端，请求 DTO 保持 ReqHost/ReqLogin。63 项完整 RPC/SQL 验收、Unity 编译通过。命名空间验证：当前生成器支持限定 DTO 参数，但接口放入命名空间会生成无法解析的短名称；此次未修改生成器，完整协议命名空间尚未接入。证据 runs/20261204-protocol-names。

## Rpc / Protocols / DataBaseService 简化（2026-12-04）

按用户最新结构删除 XRpc 和两个 Repository。协议集中 Systems/Protocols/Protocols.cs，业务使用生成 Rpc；LocalServer 只处理生命周期与协议，直接 Rpc.Post 到原接收队列。DataBaseService 直接封装建库、schema 迁移及账号/Hero 读写。数据库路径和已有数据保持，当前同步 SQL、RPC Update 延后客户端分发，无 LocalServer worker/完成队列。当前实现和验证见 modules/local-server-simplify/README.md；下方同日旧结构均为被替代历史。

## 本地 HTTP Host/Login 流程（2026-12-04）

按用户提供rts3x LoginSystem结构接入ReqHost→ReqLogin→LoginSucceeded→Home。使用原HTTP发送生成规范，扩展本地session适配HTTP控制流，生成器未改。SQLite schema2保存唯一游客账号pid/创建时间，Home请求强制验证登录token。Login UI处理失败、超时、双击、迟到和关闭；提示来自Excel正式导出。独立真实链路与Unity Home交互通过；细节、证据与远端边界见modules/local-login/README.md及runs/20261204-local-login。下方直接点击进入Home与无授权读取是历史实现。

## 通信协议 Req 命名（2026-12-04）

按用户要求将请求类型 EnterHomeRequest 改为 ReqEnterHome，发送/处理/接收协议方法仍为 EnterHome，保持协议 hash 和数据字段。新增共享 skills/oathx/rpc-protocol/SKILL.md 并接入 Oathx/RPC 规范入口；本机 oathx-rpc-protocol Skill 指向仓库权威文档。响应类型前缀未获指定，未顺带重命名。当前可执行 session 验收同步新类型名，旧运行记录保留历史状态。

## 恢复原 RPC 会话规范（2026-12-04）

状态 self-tested。按用户提供 UnityRpcExample/MsgPackExample 修正：WidgetGenerator 源码恢复 development 原版，仅生成发送协议调用；移除生成接口句柄、XRpcRemote 和全局 offline 分发。XRpc 继承原生成 Rpc 发送入口，Tcp 逻辑路由由运行时绑定 XLocalSession，LocalServer 标记方法处理请求，回应由原 RpcServerCallClient/Update 分发。11 项生成器、38 项真实完整数据链路、13 项 runtime 验收及 Unity Home 回归通过。详见 modules/local-server/README.md 和 runs/20261204-rpc-session。下方统一接口句柄方案已废弃，不能作为当前规范。

## 统一 XRpc 重构（2026-12-04）

状态 self-tested。按用户纠正移除 IGameServer/GameServer/XLocalRpc，业务统一生成的 XRpc，IXRpc 绑定 LocalServer 或 XRpcRemote。补齐原 RpcOfflineCallLocal 注册与分发，生成器支持显式 Initialize/Shutdown、Local 分支及句柄替换。SQL 调度留在 LocalServer 内部，主线程 Update 回调。38 项业务验收、27 项生成器与 17 项离线路由验证，Unity Home 回归通过；远端仅验证生成转发，未连接真实服务。见 modules/local-server/README.md 与 runs/20261204-xrpc。下方旧通信入口记录为历史实现。

## LocalServer 与 Home 数据接入（2026-12-04）

状态 self-tested。新增 IGameServer/LocalServer 和 RPC 专属工作线程，由 SQLite 创建/读取首个 Hero；HomeWorld 等待响应后主线程 ApplyHero，再加载场景。旧文件首次导入且原文件保留，后续 SQL 权威；HomeEntity 不再读写文件。26 项数据验收、58 项 RPC 断言、Unity 完整 Home 回归通过。当前只支持进入 Home 的创建/读取，升级/穿戴等写命令待实现。见 modules/local-server/README.md 与 runs/20261204-local-server。以下 HomeEntity 文件保存流程为已被替代的历史实现。

## SQL 存储基础库（2026-12-04）

新增并接入com.oathx.sql，提供SQLite参数化读写、事务回滚、版本迁移和独立结果行；Runtime不依赖Unity/业务实体。首版原生支持Windows x64 Mono，其他构建目标明确拒绝。36项真实SQLite独立断言、Unity Editor与Windows x64 Mono独立程序工作线程验证通过。该基础库切片当时未接入LocalServer；现已由上方后续切片接入。详见modules/sql/README.md及runs/20261204-sql。

## HomeEntity 首个玩家 Hero（2026-12-04）

新增自动注册的HomeEntity，按现有配置/存档创建或恢复并持有首个解锁Hero；HomeWorld查询此实体建立手动MasterActor，退出仅保存角色并释放Actor，重进复用同一个Hero。HomeSystem仍只持有HomeWorld。独立3353项断言通过，代码/架构无error。详见 modules/home-entity/README.md 与 runs/20261204-home-entity。

## SkillEntity / TalentEntity 移除 JSON（2026-12-04）

移除两个实体中的 Newtonsoft 引用和 JSON 配置复制，继续使用明确成员保存等级；GetConfiguration/GetAttributes 直接读取只含私有setter标量/字符串的不可变配置行。3328项回归及Unity编译通过，Console error 0；本轮不重复声明Play Mode验收。见 runs/20261204-skill-talent-members。

## ItemEntity 类型化成员修正（2026-12-04）

按用户纠正移除 ItemEntity 的 JObject 状态与字符串字段读写，标量和词条均为明确类型化成员。Capture/构造使用 ItemData，JSON 仅在 ItemSchema 存档转换层处理；普通成员复制不经过序列化。独立3328项断言通过，详见 modules/item-members/README.md、runs/20261204-item-members。下文子实体结构保持，JObject运行态方案已废弃。

## Hero 装备、技能、天赋实体（2026-12-04）

HeroEntity 运行时直接持有 ItemEntity、SkillEntity、TalentEntity，HeroData 退为 v1 存档 DTO。保持装备全部词条及未知字段，查询与提交隔离所有权，恢复和变更先验证整图再提交。独立2931项断言通过，代码无error、架构无issue。详见 modules/hero-items/README.md 与 runs/20261204-hero-items。装备属性、天赋效果和技能执行未在本切片实现。

## 战斗外角色 UnitEntity 基类（2026-12-04）

HeroEntity 改继承 UnitEntity，基类复用 Entity 数值容器，按旧定义初始化基础和派生属性，处理两位小数精度；构造、升级和存档恢复统一重建，保留 HeroData v1。Home 读取初始化后的移动速度。独立 2150 项断言通过，代码无 error、架构无 issue。边界及证据见 modules/unit-entity/README.md 与 runs/20261204-unit-entity。装备/天赋效果及完整 Actor 属性转换仍未接入。

## Battle / Render 格式规范修正（2026-12-04）

复核 Battle、Render、PlayWorld 与 Home 世界衔接共 23 个文件，统一属性声明换行、显式访问器多行、条件续行运算符、逻辑分组与成员顺序，修正过时注释。源码令牌对比确认只有空白/注释与方法顺序变化。补充专项 Roslyn 排版审计（6 正反例）及 OX007 世界生命周期识别（21 正反例）；代码零 error、架构零 issue，保留 4 个既有 review。证据 runs/20261204-battle-render-style。本轮格式修改不重复宣称 Play Mode 验收。

## Runtime 合并到 LogicWorld（2026-12-04）

取消 IFightRuntime/XFightRuntime/IFightSystem/XFightSystem，统一 ILogicWorld / LogicWorld 的 Startup、Update、Shutdown、工厂/角色管理、友敌关系及帧输出。HomeLogicWorld 继承 LogicWorld 并通过 MasterActorFactory 创建 Battle.MasterActor；HomeWorld 不再持有或查询 Runtime。独立 69 项测试和完整 Unity Home 回归通过，代码零 error（4 个既有 review）、架构零 issue。见 modules/logic-world-merge/README.md 与 runs/20261204-logic-world-merge。以下独立 Runtime 为历史实现。

## 世界生命周期职责拆分（2026-12-04）

PlayWorld 删除四个加载标志，仅等待两侧 Ready。HomeLogicWorld 用 Created/Initializing/Ready/Running/Paused/Stopped 管理纯定点模拟；HomeRenderWorld 用 Created/Loading/Ready/Running/Unloading/Closed/Failed 管理场景、控件、角色模型与预加载依赖校验。HomeWorld 只协调、传帧和桥接输入，关闭等待渲染卸载完成。42 项逻辑与 28 项独立组合测试通过，Unity Home 回归 PASS ALL，包含加载取消、缺失表现失败、Over 暂停恢复、移动动画和退出重进。代码零 error（7 个既有 review），架构零 issue。详见 modules/world-lifecycles/README.md 与 runs/20261204-world-lifecycles。下方四加载标志归属是已替代的历史记录。


## 旧工程状态与初始化对齐（2026-12-04）

PlayWorld改用旧XFightLogic的Load/Ready/Fight/Dead/Reset/Over；初始化先准备HeroEntity，再Load场景、界面、角色和资源依赖，四gate齐备进入Ready，Home特化Run后绑定操作。关闭通过isClosing/isClosed独立管理，不混为Over。27项独立状态验证通过，详见modules/legacy-world-states/README.md及runs/20261204-legacy-world-states。下方通用五状态为已替代历史实现。


## 组合世界与状态机（2026-12-04）

按最新设计重构IPlayWorld/PlayWorld/HomeWorld、ILogicWorld/HomeLogicWorld、IRenderWorld/HomeRenderWorld。HomeSystem只持有HomeWorld，后者负责完整桥接及异步场景清理；取消HomeSceneHost，场景组件仅HomeSceneBindings资源绑定。rpg3x本地XActionStateMachine去掉MonoBehaviour，框架统一更新活跃RuntimeSystem。28项逻辑、13项生命周期与真实加载中取消/重复加载/完整Home交互验收通过。详见modules/play-world/README.md与runs/20261204-play-world。


## World 与战斗渲染分离（2026-12-04）

新增IWorld，纯逻辑HomeWorld封装Battle与导航并输出帧；旧场景组件改为HomeSceneHost且保留GUID。Render改名Oathx.Battle.Render，ActorShape消费位置/朝向/Locomotion/PlayAnimation，插值和Animator控制已移入渲染库。独立无Unity逻辑验收28项与真实Home交互回归通过。详见modules/world-render/README.md及runs/20261204-world-render。


## Bake 自动保存（2026-12-04）

Grid Baker点击Bake成功后立即保存已绑定网格及Scan Profile；首次无网格选择一次位置，未绑定Profile时自动创建。Save Grid As...作为网格另存为。Unity实测自动保存、重复更新、失败保持原文件通过，见runs/20261204-bake-autosave。


## 障碍包围盒规则（2026-12-03）

普通物体按世界包围盒高于地面阈值阻挡，新增 Minimum Obstacle Height、Ignore Obstacle Layers、Precise Obstacle Layers；拱门保留精确碰撞，移除名称排除。Home已重烘焙3037阻挡格（新增211），木板184次格检查、门洞、完整登录摇杆及退出重进通过。见modules/obstacle-bounds/README.md与runs/20261203-obstacle-bounds。以下旧导航计数为当时记录。


## Home 全地图分区导航（2026-12-03）

用户确认1024×1204为笔误，最终1024×1024、1单位格。已烘焙1048576格（1045750可走/2826阻挡），旧中央65536格世界坐标数据完全不变。新增Partitioned算法：32格分区、区域A*、8区域批次细搜、合法直达快路径与完整A*回退；Home已使用。1806独立路径比较、27040墙距断言、动态门重算及既有回归通过。实际Home角色经2416加速固定帧抵达旧范围外(160.5,150.5)，登录/摇杆零寻路/退出重进通过。Unity实际地图100查询平均0.860ms/P951.578ms；合成跨墙Release平均4.415ms（Standard112.804ms）、成本+0.39%。编辑器远景1轮廓Mesh，近景限128块/每重绘生成4块。当前全图驻留、同步搜索，非流式或异步帧预算；最坏动态回退仍全图搜，Player/手机未验。见modules/partitioned-navigation/README.md及runs/20261203-partitioned-navigation/。

## Home 网格绘制对齐修正（2026-12-03）

实际Grid Baker残留另一地图配置：中心(500,500)、1000范围、2单位格、无障碍层。已切到HomeGrid/HomeBakeProfile/HomeTerrain，新增Rpg3x/Home/Inspect Navigation入口。加载网格时恢复自身XZ范围与格尺寸，关闭整地形跟随，避免旧扫描框与已加载网格错位。66049绘制顶点验证X[-158,98]、Z[-122,134]、Y0.04，中心与1024地形一致；原256网格资产未改。见runs/20261203-home-grid-alignment/。

## Home 地形扩展（2026-12-03）

按最新要求仅将正式HomeTerrain扩大至1024×1024，中心仍为(-30,6)、原点(-542,0,-506)，高度图保留129平地。219个几何层级变换核对未变，中央256×256寻路网格与1单位格保持原样；外围暂不可导航。用户新建的对比Terrain对象/资产保留，对象停用以避免地面重叠。Unity尺寸回读和Console零错误通过，证据runs/20261203-home-terrain-expand/resize.json。

## Home Unity Terrain 平地（2026-12-03）

按最新约定统一采用 Unity 世界单位：256×256 平地 Terrain、1 单位/格，共65536格。202个建筑/植被/道具保留原X/Z、旋转及比例，统一Y平移-0.1613922，布局位于地形中央略偏北；旧3个地表实例移除、原模型保留。导航由新Terrain和障碍物重烘焙，62710可走/2826阻挡。登录、门洞、建筑阻挡、摇杆零寻路直移、转弯、松手、退出重进通过；100次路径查询全成功，Editor平均0.348ms/P95 0.634ms。桥与亭子内部暂作为阻挡，不代表原导航全部可达性；未做Player/手机验证。见 modules/home-terrain/README.md 与 runs/20261203-home-terrain/。

## 手动方向直移（2026-12-03）

按用户修正，摇杆/键盘不再转换短距离目的地，不调用A*。AIMaster新增持久方向模式，与目的地/停止互斥；Home每定点tick通过MoveAgent计算方向位移，仅做网格扫掠阻挡与墙滑，StopAgentImmediately保留当前自由位置。点击地面仍寻路。15项直移/碰撞、16项独立输入测试及Home集成PASS ALL；手动连转寻路计数零增量，97观测逻辑更新零停帧，松手坐标完全不补走，切换/重进通过。见runs/20261203-home-direct。此前“手动必须走完格边”的历史方案已替代；多人精确几何碰撞、真机/Player不在本轮验收。


## Home 转弯连续性（2026-12-03）

修复GridCrowd网格交接空等帧：同tick按一次速度预算继续跨段，重定向搜索共享预算；保留当tick经过路段预约以防互穿。Home朝向改为每渲染帧限速旋转，稳态方向降低目标刷新频率，急转立即提交，去除每逻辑帧重复A*预检。Home连转/反向测试195渲染帧、98个观测逻辑更新无零位移停帧，位移9.677，松手/待机/切换/重进通过。底层速度预算、停止、双角色避让及既有Crowd/Smoothing回归通过。证据runs/20261203-home-turning；仍是网格路径，未宣称自由全向移动或手机真机手感验收。


## 摇杆居中与原动画控制器（2026-12-03）

用户修正：摇杆改为屏幕底部中央。已按1080×1920的(540,230)重新生成并绑定。完整迁入旧ACHero、NoWeapon覆盖控制器及动画/Avatar依赖，原speed参数驱动Idle/Run；清理旧Lua动画事件依赖。修复网格交接零位移导致的动画反复切换，显示位置对逻辑帧插值，Root Motion关闭。77帧连续Run无相位重启、每帧腿骨姿态变化、松手Idle、输入切换/短触/重进均通过。详见runs/20261203-home-animation；未声明已完成攻击等动画状态的业务接入。


## Home 操作摇杆（2026-12-03）

Home 左下新增固定摇杆，复用旧 UIFightCopy/UIEndless 的 yaogan_03 底盘与 yaogan_10 把手，按 1080×1920 排布。UnityCLI ugui 生成层级，Editor 后处理仅挂组件并序列化引用。HomeWorld 随场景创建/释放控件；摇杆通过现有 AIMaster、定点寻路、Battle 帧与 Render 驱动角色。死区外采用英雄配置速度，不是模拟量变速。过滤重复目标格以避免群体导航每帧重规划导致不移动；按下/释放通知确保短于逻辑帧的手势也能停止旧路线。Home 不使用长距离平滑预约段，松手完成当前相邻格边后停止。

验收证据：runs/20261203-home-joystick。覆盖真实 Login→Home、单摇杆、死区、限幅、多指隔离、边外释放、导航移动、相机输入隔离、Input 替换、失焦/隐藏归零、退出重进。真实鼠标点击命中底盘及释放归零已记录；自动化 drag 被 Unity 合并为终点点击，因此不把该工具动作当作真实持续拖动验收。持续拖动和多指通过 Unity PointerEventData 验证，手机真机未测。


## 分层寻路优化（2026-12-03）

AStar复用workspace/generation/邻接缓存；新增HierarchicalPathfinder连通区域规划与走廊细搜，同一区域直接标准A*。性能示例新增Search Mode并记录构造耗时、查询checksum和路径总成本。同批500x500查询Standard平均10.891ms，Hierarchical最终平均4.134ms/P95 11.443ms，总路径成本+9.82%，200次全部成功；分层不保证最短，也不是逐帧分段执行。原3012/分层3000查询、workspace回绕并发及AI巡游通过；见runs/20261203-hierarchical-pathfinder。


## 寻路性能与 AI 示例（2026-12-03）

已在 com.oathx.pathfinder/Samples/Performance 创建测试场景，Runtime/GridAIAgent 提供定点路径跟随；测试场景统一调度独立基准查询，之后自动巡游。Unity Editor 128x128平均0.715ms/P95 2.683ms，500x500平均14.756ms/P95 56.091ms，各200次成功；为合成障碍地图，不是Level0地图或多线程吞吐量测试。计数器校准表明本机Unity分配统计不可用，报告明确标记。32 Agent巡游与5项移动测试通过；见 runs/20261203-pathfinder-performance。未加入动态避障或接入Battle角色。


## Grid 编辑器升级（2026-12-02）

参考用户指定的 NarDevGH/Unity-AstarPathfindingProject 4.2.17 源码设计，独立增加 GridBakeProfile、额外四邻域腐蚀、Scene 中心/端点操作、Undo 一致性、全量缓存网格线和紧凑地图 Inspector。保持定点运行时、原地形对齐与已保存 Level0 地图数据。Unity 物理/配置/撤销/25万格几何测试通过，运行时3012检查通过；见 runs/20261202-grid-reference。此轮未完成实际鼠标拖动视觉验收（桌面输入拒绝访问），不是原库全部功能移植。

## 定点 A* 包（2026-12-02）

已安装 com.oathx.pathfinder（纯运行时、Unity资产适配、Editor烘焙窗口），标准四/八向 A*、禁止穿角、定点高度约束，按地形/Collider生成单层网格。原 Battle 数学代码提取到 com.oathx.maths 共享包，命名空间保持兼容。菜单 Tools/Oathx/Pathfinder/Grid Baker。3027 项运行时检查、Unity烘焙/资产验证和Battle回归通过；证据见 runs/20261202-pathfinder，使用说明见 client/LocalPackages/com.oathx.pathfinder/README.md。尚未给Home制作导航资产，也未接角色移动与动态避让。

## Battle 数学统一（2026-12-02）

删除自建 Fix.cs，FightInput/RenderCommand 坐标统一 f64，Render 使用 f64.Float 转换到 Unity Vector3。位移累加保留 checked 溢出检查；30 项逻辑检查、Unity 编译及原有运行时回归通过。证据见 runs/20261202-f64-migration/。这不包含伤害、公式库接入或视觉战斗验收。

## Actor 框架结构（2026-12-02）

已建立无 Set 的 IActor/XActor、Property、技能/Buff/AI 接口与单文件 ActorUtility；Runtime 统一定点更新并维护 friends/enemies。属性动态添加、修正、深拷贝/应用和基础冷却/Buff 到期处理可运行。范围不含伤害、完整施放、AI 决策或场景战斗接入，不推进 M2 完整闭环。结构说明见 modules/actor-structure/README.md，编译、规则测试与独立静态审查证据见 runs/20261202-actor-structure/。

更新日期：2026-12-01。

用户目标：把 `D:/Works/rpg3x/master/v0` 的 Lua DEMO 产品化，保留 UI 和业务逻辑，用 C# 和本工程当前 Oathx 框架重写。用户已明确选择 **先完成本地可运行版本，服务端后续接入**。

开发入口：[迁移 Agent Skill](../../../../skills/oathx/rpg3x-migration/SKILL.md)。其来源导航和流程定义任务合同、代码职责、UI迁移、存档与独立验收。此文件记录实际进度，不重复维护规则。

## 实际完成

- 新项目已有 Launch/Login 基础，本地运行已验证；原始报告在 `runs/20261201-launch-login/acceptance/`。这不是旧 DEMO 业务迁移的完成证据，当前仍没有真实本地玩家档案/战斗流程。
- 已定位旧 Unity 2021.3.43f1 工程、Lua入口/系统/UI/实体/战斗目录、旧 `.xls` 配置、原生 prefab 和 Junction 指向。
- [初始来源清单](source-inventory-20261201.json)：120 个 Lua、82 个旧 C# 源文件、30 张配置表、Resources/Widgets 下45个 prefab、7个场景，均记录SHA256；这是指定目录内的文件统计，不是完整美术依赖统计或已完成迁移数量。
- 已抽样阅读 Application、XControllerSystem、XLoginSystem、XMasterEntity、UIConfigure；证实登录成功进入 Fight，以及远端补丁/登录/玩家数据依赖。尚未完成全部源码研究、旧工程运行或界面逐项对照。
- 已完成角色与战斗设计的第一轮源码研究，记录于 `modules/role-combat-analysis/README.md`。确认五类 Hero 职业、Monster/Boss/Pet/Interactive 分类，属性派生、技能等级与几何命中、AI 状态机、GameCopy/Endless/Challenge 三类战斗流程，以及伤害判定顺序。尚未在旧 Unity 运行时验证动画帧、NavMesh、Prefab 绑定和最终数值。
- 建立专用迁移 Agent 工作流、只读盘点脚本及状态入口。本轮没有修改产品 C#、Unity场景、prefab或旧工程，也没有启动全量迁移。

## 迁移队列

| 阶段 | 状态 | 下一步 |
| --- | --- | --- |
| M0 来源与行为基线 | researching | 补齐启动→档案→战斗调用链、旧 UI/资源引用和初始玩家/配置来源；在隔离副本获取运行证据。角色与战斗第一轮分析已完成，下一步核对初始档案、GameCopy 第一关和场景 Generator |
| M1 本地启动与存档 | pending | 定义版本存档、初始数据、本地档案入口及失败恢复；替换远端登录依赖，不伪造认证 |
| M2 首条战斗闭环 | pending | 依赖最小玩家/角色/资源数据，进入场景、战斗、结算、保存与再次进入 |
| M3 角色与养成 | pending | 背包/装备/技能/天赋及其页面与规则 |
| M4 经济和奖励 | pending | 商店、抽取、箱子、奖励、事务与重复操作防护 |
| M5 多玩法与辅助 | pending | 副本/无尽/挑战、引导/提醒/设置；在线匹配另列待接 |
| M6 本地产品候选 | pending | 完成Player资源/配置加载与离线核心循环、保存重启及整体回归 |
| M7 服务端 | deferred | 用户已决定后续接入；不作为当前本地开发阻塞项 |

队列顺序允许按真实依赖调整，不代表承诺每个阶段是单个类/单个系统。各模块开工时填写具体任务合同及验收用例，不批量生成空模块。

## 下一次开发 Agent 的首个任务

继续 M0 中服务于 M1/M2 的必要研究：追踪 XRootContext 的注册和 XMasterEntity 的初始化/数据同步，以及 XFightSystem 进入战斗前所需状态；定位真实初始配置和 UI/场景引用，形成首个可玩切片任务合同。然后按合同实施本地档案→战斗→结算→存档的最小闭环，按实际依赖拆分交付，持续更新本文件。

当前没有新的运行产品代码可验收。后续不得把旧 Login 的演示区服和待接提示当作该闭环已完成。

Agent 配置已安装到 `C:/Users/Administrator/.codex/skills/rpg3x-migration`，正文仍以仓库 Skill 为唯一来源。Skill 校验通过；盘点脚本已实际执行；development 漂移检查559文件无变化。Windows 上校验脚本需 `python -X utf8`，避免系统 GBK 默认编码误读中文文档。

## 续做指令

“使用 $rpg3x-migration，读取 migration/STATUS.md，从当前未完成切片继续；保留旧 DEMO UI与玩法，以本地可运行版本为第一目标，完成实现、自测、独立验收并更新状态。”

若本次只要求分析/计划，则只更新研究与任务合同，不自行把所有阶段作为当轮实施范围。若用户明确要求持续完成多个阶段，按阶段推进，不每个步骤重复申请已授予的授权。

## 登录 UI 横版切片（2026-12-01）

用户追加要求：按旧登录UI修改新登录页，新工程保持横版，删除旧工程没有的按钮。当前已实现旧素材和Logo动画复用、横版重排、仅登录Button与服务器Dropdown，删除其他入口及独立选区弹窗；本轮不扩展到本地档案/战斗/真实认证。交付记录为 `../runs/20261201-login-legacy-ui/README.md`，独立验收以同目录acceptance报告为准。M1/M2业务闭环仍未完成，不因UI完成而推进其状态。

登录UI切片验收：本轮横版UI运行功能 accepted，设计同步Studio revision7；只完成登录UI范围，未将M1/M2标记完成。验证及工具限制见 `../runs/20261201-login-legacy-ui/acceptance/report.md`。最终处于Edit模式，临时探针已清理。

## 最新方向修正（2026-12-01）

用户明确要求登录UI优化为 **1080×1920竖屏**，覆盖此前横版要求。当前预制布局、完整背景、CanvasScaler、Game View、Player默认方向及UIStudio revision9已同步。交付与复验见 `../runs/20261201-login-portrait/`；不要回退运行历史横版生成脚本。
竖屏切片独立验收已通过，截图为 runs/20261201-login-portrait/acceptance/closed.png；当前1080×1920为已验证UI基准，Unity已退出Play，Console零错误。

## Miniwow 实模主场景（2026-12-01）

用户单独授权将已制作的 Blender 实模拆分为 FBX，导入 rpg3x 并建立游戏主场景。已在 `client/Assets/Models/Miniwow/` 按 Buildings、Vegetation、Props、Terrain 分类导出 205 个 FBX（204 个可见实体加地形），附布局清单、18 个共享材质及地表纹理。

`client/Assets/Scenes/Home.unity` 是独立的主场景美术基础，包含模型实例、正交相机、灯光和 PlayerSpawn；构建列表保留 App 为首场景并追加 Home。用户随后要求将 Main 改名为 Home，已通过 Unity 资产移动保留原 GUID，并同步生成工具的输出路径；此前验收报告中的 Main 为历史名称。本次未接入登录后的场景切换、角色控制或战斗，不推进 M1/M2。没有为装饰物生成碰撞体或重新烘焙导航。原 Blender 造型及装饰物与导航重叠的已知限制仍然有效。

沿用 `Rpg3xIntegration.Configure` 的 Unity EditorSceneManager、AssetDatabase、PrefabUtility 原生资产制作方式；本次是 FBX 模型实例与场景制作，不修改 UI prefab，也不改 GamePlugin 的启动装配。`Rpg3xMainSceneBuilder.Build` 提供显式重建菜单；仅存在 `Library/MiniwowScene.request` 时才自动处理一次请求。输出固定场景路径属于编辑器制作目的地，不是业务运行时硬编码加载路径。

导入误差和运行截图见 `runs/20261201-main-scene/`。源码漂移检查559文件无变化。静态检查保留原始结果：新增编辑器代码的 OX027 为场景制作输出路径人工复核项；已有 Login/生成配置代码问题不在本次资产导入中修改。

## Login → Home 与原作相机（2026-12-01）

最新切片状态为 accepted（Unity Editor 本地范围），独立验收结果见 `runs/20261201-home-entry/independent-acceptance.json`。现有登录按钮通过 LoginEntity → LoginSystem → 常驻 Master → HomeSystem 进入本地主城；场景与系统来自 Excel。Home 真正就绪后才关闭 Login/Launch，失败保留重试；连续点击、返回、异步加载中取消及重入均有运行证据。

Home 的历史正交总览已替换为原作透视相机：35°/-135°、FOV25、原145.9焦点投影距离、裁面0.3/200；补偿导入高度偏移，支持有界拖动和缩放。独立复核确认205模型的位置和布局未变。1080×1920截图与完整运行用例在 `runs/20261201-home-entry/`，源码0规范错误、架构0问题，4项人工复核保留原报告。

完整行为映射、复现和边界见 `modules/home-entry/README.md`。这是 Editor Local 主城入口，不是真实在线认证；Player 配置与资源打包、手机触摸实机、角色/导航/战斗仍未完成，不推进M1/M2整体状态。

## 角色与战斗配置（2026-12-01）

21 张角色、战斗及依赖表完成 Excel 迁移、e2cs 导出和 Editor Play Mode 查表验证。范围、旧数据差异、缺省值和共享 ID 的处理见 modules/combat-config/README.md。实测记录在 runs/20261201-combat-config/。

## 多战斗运行句柄（2026-12-02）

状态 self-tested。CreateFight 返回 IFightRuntime，每场独立保存输入和逻辑帧，IFightSystem 管理多个实例及销毁。句柄归属与实例身份校验阻止外部/旧句柄误删。Unity 编译、Console、GameCLI 代码与架构检查以及多场状态隔离/销毁/确定性回放通过。接口和调度示例见 modules/battle-runtime/README.md，证据见 runs/20261202-battle-runtime/。

## 动态导航切片（2026-12-03）

com.oathx.pathfinder 已加入 DynamicGrid 动态阻挡、路径失效保留目标重算、GridCrowd 格子预约/侧让与轮转搜索预算；纯C#回归和Unity32角色两种地图600步验收通过，均零重叠/阻挡违规。500x500平均1.688ms/P95 11.146ms/最大20.238ms，仅调度计时；不是连续RVO或无死锁保证，尚未接入Battle角色。详见 runs/20261203-dynamic-pathfinder/README.md。

## 路径离墙与平滑切片（2026-12-03）

状态accepted（独立规则验收及Editor运行范围）。GridClearance软墙距代价与GridCrowd保守平地直线简化已接入性能场景，保留逐格原始路径及整段动态预约；窄路不硬封，坡面回退逐格。Unity32角色600步，64/500地图均0重叠0阻挡违规，跳过913/895中间点。性能与边界见 runs/20261203-path-smoothing/README.md；不代表Battle业务或Player发布验收。

## 全面导航性能基线（2026-12-03）

完成64组19200查询、19组13800多角色tick、6组Unity动态测试及保存的Level0资产查询，通行/重叠违规均0。512密集拥堵明显超预算（Unity128图P95约51ms），平滑增加分配和预约成本；开阔图Standard快于分层。Level0保存资产仍是全平全通行，不代表隆起地形。未改算法，完整数据与边界见 runs/20261203-pathfinder-full-performance/README.md。

## 寻路统一入口（2026-12-03）

PathfinderService为唯一公开运行操作入口，底层搜索/阻挡/角色/平滑类全部internal，业务仅获取只读角色状态。Sample和Editor调用已迁移；独立程序集封装测试、停止/恢复/移除/安全阻挡测试及Unity避让600步、独立32角色运行通过。见 runs/20261203-pathfinder-facade/README.md。

## 寻路坐标便捷重载（2026-12-03）

PathfinderService新增GridCell/定点世界坐标与TryFindPath、TryAddAgent、TrySetDestination等重载，Unity适配提供Vector3与float速度。外部入口保持统一，失败保留状态、越界不夹取，角色仍取格中心。外部程序集回归、Unity真实Vector3测试、独立审查、规范检查通过，见 runs/20261203-pathfinder-overloads/README.md。

## 编队轮廓采样（2026-12-03）

PathfinderService.GetFormationContour支持圆/凹五角星/梯形/三角形，固定点几何、保角点与有序槽位，标记阻挡/越界/同格并区分精确轮廓和格中心。纯C#、独立验收及Unity Vector3到达槽位测试通过。当前仅轮廓节点，不负责填充或角色匹配；见 runs/20261203-formation-contour/README.md。


## Home 战斗运行时与手动角色（2026-12-03）

状态 accepted（本地 Home 移动切片）。登录进入后按 CONST_HOME_RUNTIME 创建独立 IFightRuntime，加载/创建默认 HeroEntity、注册 Actor 并设置 AIMaster；原 Boy01 模型及 Idle/Walk 动画、原导航栅格化的定点 A*、点击移动/WASD与原角度相机跟随已接入。真实登录、移动、输入替换、离开重进和初始化失败恢复通过。IActor.SetInput 统一输入生命周期，旧 aiAgent 兼容映射 AIInput。完整英雄属性/技能/装备效果转换、自动战斗、屏幕摇杆及 Player/真机验收尚未完成。见 runs/20261203-home-runtime/README.md。

## 战斗外 HeroEntity（2026-12-03）

状态 accepted（数据实体与 Editor 范围）。新增 Systems/Hero/HeroEntity.cs 与 HeroStore.cs：按真实角色配置初始化英雄、技能、装备与天赋；独立快照/原子恢复、经验升级及版本化文件存档/备份恢复完成。五个角色配置均通过，独立验收 37 项断言及 Unity 编辑模式/Play Mode 实际 XEntity 验证通过；生产文件规范和架构 0 issues。尚未接账号英雄集合、UI、装备/天赋效果或 Actor 转换，GetBaseAttributes 仅为等级模板。见 modules/hero-entity/README.md 与 runs/20261203-hero-entity/。

## 行为树表达式与方法调用（2026-12-03）

已接入 rpg3x 独立定点表达式包 0.2.0；条件/动作表达式、黑板读写、Query/Command 白名单和 Actor 方法绑定完成。编辑器提供表达式配置与签名目录，静态校验不执行战斗回调。外部程序集 36 项断言、Unity 编辑模式与 Play Mode 实际 Actor 调用通过。同步表达式不替代跨帧施法/移动，未实现伤害与技能施放；见 runs/20261203-behavior-expression/README.md。

## 定点行为树与可视化编辑器（2026-12-03）

com.oathx.behavior v0.1 已加入项目：纯 C# 定点执行器、七类节点、typed 黑板、JSON/schema/能力目录、节点校验与 GraphView 编辑观察。BehaviorAIAgent 适配现有 Actor.Update(f64)，移除角色/销毁战斗清理 AI。Runtime 外部程序集独立验收及 Unity 编辑器操作、Play Mode Actor 生命周期自测通过；不是 Player 发布验收。群体树发布命令/单体消费/成员移除在测试绑定中通过，正式 Battle 群体管理与 Pathfinder 移动节点尚未接入。用法见 client/LocalPackages/com.oathx.behavior/README.md；证据见 runs/20261203-behavior/。






## 2026-12-04 Direct system flow

Removed Master homeRequested/homeCreated/closing/failed, HomeWorld heroRequestId/responseRegistered and PlayWorld started. Master now has no fields and dispatches system lifecycle events directly. Home response subscription ends when the response is consumed in Update. Actual input history and async resource lifetime remain owned by their existing components.

Validation: 28 PlayWorld lifecycle checks passed; real Unity login, rejection/retry, joystick movement/animation, normal return, cancellation during Load, injected running-world failure, and reentry passed. CodeVerify policy12 code and architecture checks: no errors. Console recorded one temporary test-marker sharing violation (HomePartitionProbe.Check), not a product exception; probe subsequently completed PASS ALL and has been removed. The injected failure is intentionally logged as a warning. No remote stale-response isolation is claimed.

Evidence: runs/20261204-direct-system-flow. This supersedes the prior systems-style review that justified Master's mirrored lifecycle fields.

## 2026-12-07 Render migration — self-tested

Moved IRenderWorld, ActorShape and XFightRenderer from Systems/Fight/Render to Assets/Scripts/World using AssetDatabase with GUID checks. Deleted the independent oathx.battle.render asmdef and old folder; retained namespaces and APIs. Existing Home/PlayWorld integration stays under Systems/World. Battle frame contracts remain in the independent pure logic assembly. No gameplay changes or new wrappers.

Verified: actual renderer assembly is Assembly-CSharp; Unity Login/Home entry, joystick motion and animation, return, loading cancellation, injected failure recovery and reentry PASS ALL. Console has zero errors. CodeVerify code and architecture checks have zero errors. Source drift check current (559 files). Temporary Editor migration/test helpers archived and removed. Historical runs retain their original paths as evidence of earlier revisions.

Evidence: runs/20261207-render-migration.

## 2026-12-07 World base classes — self-tested

Renamed LogicWorld/HomeLogicWorld to VirtualWorld/HomeVirtualWorld and RenderWorld/HomeRenderWorld to DisplayWorld/HomeDisplayWorld. Removed world interfaces. PlayWorld owns VirtualWorld and DisplayWorld handles. All three bases directly inherit XActionStateMachine. VirtualWorld now reads lifecycle from that state machine while retaining f64 simulation updates, factory/actor ownership and ordered frames. Added Oathx.Core reference to Battle for its non-MonoBehaviour state machine; noEngineReferences remains true. DisplayWorld shares lifecycle registration, run/pause and failure/closed notifications; Home overrides presentation operations and owns scene resources. No interface adapters or mirrored lifecycle flags added.

Reference: existing XActionStateMachine AddState/SetState/GetCurrentState; existing Home loading/disposal sequence retained. AssetDatabase moves preserved script GUIDs. Source drift: current, 559 files.

Validation: 27 core + 42 Home simulation checks pass; Unity checks direct base types and completes real Login/Home, joystick motion/animation, loading cancellation, failure cleanup and reentry (PASS ALL). Console zero errors. CodeVerify code/architecture zero errors. Evidence and adapted repeatable pure logic tests are in runs/20261207-world-bases. Temporary Editor probe removed. Earlier historical test projects retain old class paths and should not be used for the current revision.

## 2026-12-07 Unified world startup — self-tested

World lifecycle entry points are Startup(WorldConfigure), Update and Shutdown. Removed PlayWorld Start/Close and display Load/Dispose entry points. WorldConfigure supplies fightId and fixed deltaTime. HomeSystem resolves Excel settings into HomeWorldConfigure; HomeWorld forwards it to display startup and creates HomeVirtualWorldConfigure after navigation/server hero data are ready. VirtualWorld constructor now only registers states. No new lifecycle mirror fields or compatibility wrappers.

Validation: 27 core + 42 Home logic tests; Unity configuration signature assertions and real Login/Home movement/animation, loading cancellation, failure cleanup, reentry all passed. Console zero errors; CodeVerify code/architecture zero errors. Generated VS projects include all three configuration files. Temporary Editor probe archived and removed. Updated tests for this lifecycle revision live in runs/20261207-world-startup/LogicTests; older runs are historical.

## 2026-12-07 State callback bool results — self-tested

Changed rpg3x Core ActionStateNormal and ActionStateUpdate delegates to bool. PlayWorld registered state callbacks and Home overrides return explicit outcomes; OnReadyEnter rejects closing/closed worlds with false. UpdateMachine and PlayWorld.Update propagate the update result. PushState removes rejected entry; SetState stops after unsuccessful exit cleanup. Pop/Clear return cleanup outcomes and never restore already-released resources. No extra flags, retry loops or void adapters. State-change notification remains a void observation.

13 focused Core tests pass (accepted/rejected entry, update propagation, exit failure/draining, empty operations, exception and reentrant transitions). Existing 27 core roster + 42 Home logic checks pass. Unity real login, movement/animation, normal return, loading cancellation, injected failure recovery and reentry PASS ALL. CodeVerify code including modified Core and architecture: zero errors. Console zero errors. Temporary Editor probe archived then removed. Only rpg3x LocalPackages changed; development and other products untouched.

Evidence: runs/20261207-state-bool. ClearOrBlockState now returns successful cleanup (empty stack true), superseding old changed-any-state semantics; current call sites were audited.


## 2026-12-07：角色外观装配（self-tested）

按旧 XUnitEntity.GetAvatar → XAvatarSystem → XShapeFactory/XUnitShape 迁移当前 Home 角色加载链：
- HeroEntity.GetAvatar 输出纯数据 UnitAvatar：默认装备、当前装备覆盖、IgnoreParts、骨架、部件、挂点、控制器、缩放和脚底效果。副手控制器确定性覆盖主手；旧 Scale 缺失按 1 处理。
- ActorShapeFactory 异步加载 Resources 依赖，复用 Oathx.Avatar 的骨架/换装模板，在缓存回调内立即实例化，再装配附件与控制器。HomeDisplayWorld 完成装配后把 Shape 交给 XFightRenderer，再启动 VirtualWorld；Spawn 激活已装配实例，不再为所有 Actor 复制固定 HomeHero.prefab。
- ActorShape 仅负责模型、骨骼挂点、Animator 和帧插值。Battle Actor 不持有 Unity、Entity 或资源加载器。按原控制器 fight 参数选择持武器姿态，这是动画参数，不修改逻辑战斗状态。
- 导入默认 10001 的部件/剑盾/动画/脚底效果以及 Cloth3 换装验证依赖，复用已有 GUID；清理旧脚本、NavMeshAgent、旧动画事件，材质适配 URP。骨架 root 调整为 Animator 的直接子节点，保持世界变换，使 root/... 武器曲线实际命中，避免武器悬空。
- Avatar 合并网格修复骨骼索引偏移、bindposes 写回和并发加载签名匹配。XAvatarRenderer 对缓存和实例共享的生成 Mesh 计数，最后持有者释放；不允许缓存淘汰破坏仍显示的实例。

验证：Unity 编译及错误控制台通过；Home 登录、移动动画、摇杆、退出重进、加载取消及失败恢复 PASS；默认外观、Cloth3 更换/卸装恢复、并发不同/相同外观、缓存容量 1 淘汰、实例隔离、缺资源失败、取消安装和最终 Mesh 释放 PASS。证据位于 runs/20261207-actor-appearance；独立只读审查与资源闭包位于 runs/20261207-avatar-resource-audit。

边界：本轮未实现战斗血条、伤害/特效事件、装备界面实时刷新，以及全部英雄/装备资源导入。现有 Player 配置打包未完成的限制不因本轮 Resources 加载可运行而改变。


## 2026-12-07：渲染消费合并到 DisplayWorld

按用户要求删除 XFightRenderer（含脚本meta），不保留包装或兼容类。DisplayWorld 直接拥有 ActorShape 字典及 nextTick，提供虚方法 AddShape、Apply、Update、TryGetView、Shutdown。fightId 使用 Startup 传入的 configure，不增加镜像字段；释放状态使用现有状态机，不保留 disposed 标记。

基类 Shutdown 进入 Unloading 并释放所有形象，再调用 OnShutdown；默认直接 CompleteClose。HomeDisplayWorld 仅重写 OnStartup/OnShutdown，处理场景、摇杆、相机和角色资源装配，异步卸载完毕后 CompleteClose。逻辑世界最终 Despawn 帧仍在显示世界 Shutdown 之前消费。

验证：Unity 编译、角色外观、摇杆移动与动画、退出重进、加载取消及失败恢复 PASS ALL；code/architecture检查无issue；Assets内无XFightRenderer源码引用。证据 runs/20261207-display-world-merge。


## 2026-12-07：装备资源归入 Data、待机与移动动画修复（self-tested）

467项旧生成角色装备资源及依赖已归入Assets/Data，保留内部层级和原GUID；逐项路径/GUID检查通过。propCharacter/propItem共1646处路径完成更新、导出及运行数据一致性验证，资源入口统一XRes。

ActorShape保留Animator禁用前状态，修复真实Home的AddShape/Spawn清掉fight造成待机脱手。移动同时设置speed与run，满足原控制器的Run/Fight过渡条件；此前仅设置speed导致Run刚进入即退出，动画时间反复归零。

真实Home验收PASS ALL：连续5次Run时间递增、蒙皮顶点实际变形、停止后恢复Fight、3次禁用/激活后剑盾仍在左右手、退出重进、加载取消及失败恢复。Console错误0，code/architecture检查无issue。临时Editor脚本已归档移出Assets。证据runs/20261207-locomotion-fix；配置和迁移证据runs/20261207-equipment-data。

范围仍为Boy01与Weapons依赖闭包；未宣称全部英雄资源迁移或Player发布验证完成。

## 2026-12-07：MasterActorFactory 迁入 Battle（self-tested）

沿用IActorFactory.CreateActor/DestroyActor契约与原创建逻辑；脚本通过UnityCLI移动到Scripts/Systems/Fight/Battle，保留GUID，命名空间改为Oathx.Battle。HomeVirtualWorld原有using和注册调用保持有效，不新增包装或依赖。源码漂移检查559项current；Unity编译通过、Console错误0、代码与架构检查无issue。本轮仅模块归属调整，未重复运行Home交互验收。

## 2026-12-07：登录下发全量角色并初始化内存实体（self-tested）

LocalServer.Login通过DataBaseService.Login在同一SQL事务读取完整角色图，LoginResponse.data直接下发；客户端LoginSystem验证登录身份并应用HomeEntity，初始化HeroEntity及装备ItemEntity、SkillEntity、TalentEntity，全部完成后发LoginSucceeded。HomeWorld直接使用已初始化角色，移除EnterHome RPC及等待字段。

HeroData.equipment改Dictionary<int, ItemData>，所有数据契约集中Protocols.cs。HeroEntity直接从快照构造，Restore/装备替换使用类型化数据及嵌套复制，不再JSON深拷贝或比较。ItemSchema、HeroStore及未使用的ImportLegacy删除；LocalServer创建默认数据不实例化客户端Entity。SQL schema不变、现有数据不重置；legacyFields作为已有SQL存量字段保留。

验证：独立真实生成RPC+XLocalSession+XNetRpc+SQLite链路12项PASS ALL，含精确decimal/18KB数据/子集合/数据库重开/失败回复/客户端隔离。Unity真实登录在Home构造前完成实体初始化；失败及缺数据拒绝、移动动画、装备待机、取消加载、退出重进与失败恢复PASS ALL。最终编译、Console错误0、代码与架构检查0issue。证据runs/20261207-login-hero-data。

范围为现有单主角模型的完整数据，未接实际远端服务器。本轮未新增装备修改协议。临时探针已归档，首次验收的异步取消检查改为等待LoginEntryReset完成，而非假定一个固定帧即完成。

## 2026-12-07：按旧XMasterEntity重构玩家数据根（self-tested）

MasterEntity替代HomeEntity，持有pid/vip、多英雄实体、资源、章节及mainHeroId。LoginResponse.data为MasterData，完整初始化后才发登录成功；HomeWorld借用主控HeroEntity不拥有玩家存档。英雄持久化ID与配置ID分离，兼容GetHeroByConfiguration查询。旧Master转发到背包/商店等实体的边界保留为后续模块范围，不将它们混入本次根实体。

LocalServer按已导配置初始化完整锁定目录（实际5种英雄）、仅解锁初始英雄，章节默认采用旧curLayer/maxLayer/curLevel。SQL v3解除单英雄约束，为装备/技能/天赋加hero_id，增加玩家资源/章节表。事务升级保留旧heroId、主控、解锁、装备GUID、全部道具子表，补齐缺失锁定目录；数据库文件名不变。实际玩家升级前备份位于runs/20261207-master-entity/player-before-v3.sqlite3（忽略提交）。

独立验收：真实SQLite、生成RPC及MasterEntity，合成40独立英雄全量与隔离；大整数资源、章节、重启、v2子表逐字段保留、外键、失败回滚全部PASS。Unity实际登录、完整5英雄/章节初始化先于Home、模型动画/装备、加载取消、退出重进及失败恢复PASS ALL。首次探针从错误启动场景运行未加载GamePlugin，正确设置App启动场景后重跑通过；保留诊断记录。最终Unity编译通过、Console错误0、code/architecture无issue。验证与来源记录runs/20261207-master-entity，模块说明migration/modules/master-entity。

未实现真实远端服务器、招募/主控切换协议、背包商店玩法；40英雄为隔离测试数据，不是默认赠送或新增40种美术配置。


## 2026-12-07：TaskSystem 主流程驱动（self-tested，独立规则验收通过）

新增TaskSystem/TaskEntity/TaskEvents，MasterEntity持有任务实体，英雄职责保留MasterSystem。propTask.xlsx导入小骑士第一章18条原始任务及章节顺序，TaskSystem由FunctionSystem配置启动。登录快照包含任务；HomeReady发布当前任务，完成与领奖分开；领奖提交后推进，60003/60004自动领取。TaskFinishTalk只接受当前FinishTalk任务，其他业务待后续服务端验证操作接入AdvanceTask，不提供任意客户端完成入口。

SQL v4新增master_tasks，旧v3升级保留完整英雄、资源、章节及玩家身份。进度、奖励、领取状态和revision事务提交；重复领奖不重复奖励。TaskResponse只更新任务和资源，保留HeroEntity句柄。RPC回复沿用请求同名方法，修复首次验收发现未注册TaskUpdate hash的问题，未修改RPC库或生成器。

独立真实SQL/生成RPC验收29项PASS，含奖励溢出回滚、幂等、v3升级；Unity独立存档实际登录Home、任务事件推进、退出/重开数据库再登录恢复PASS ALL。代码及架构检查无issue。临时Editor探针已移除。证据runs/20261207-task-system，说明migration/modules/task-system/index.html。

范围：任务核心与流程接口，无任务面板、救火/建筑/招募玩法、通用条件求值；第一章其他业务不会自动完成。原奖励ID后续需与产品物品目录映射。未做Player发布验证，现有配置打包限制仍保留。Target采用原int类型（当前e2cs标量long会导出0）；18条目标均为1，已逐条对照。此轮未提交推送。


## 2026-12-07：原作UIHome主界面迁移（self-tested）

UIHome.prefab按小骑士MainPage原始结构与独立拆图构建，1080×1920参考、189节点；原字体、资源栏、头像区、活动/功能入口、底部导航、任务栏。正式GameCLI ugui dry-run后生成，UnityCLI导入字体并绑定10个VM字段，Metadata无缺失。第三资源经tbglobal和tbitem核对为83008副本号角，使用small_horn；金币70001、晶钻70008。玩家无昵称字段时用CommonText的ID显示，不伪造战力或运营数据。

HomeSystem随HomeReady开窗并消费TaskChanged，退出关闭及迟到回调清理；UI任务按钮通过ReqHomeTask转TaskActionRequested。任务描述、进度、领取状态和章节编号来自现有实体与配置。未实现的其他按钮禁用；前往暂发引导请求，后续Guide/Story接入。原开场IsGuide/VisibleTaskCom显隐与世界气泡未实现，不声称完整原作体验。

真实Unity独立测试存档：登录、任务按钮实际射线点击、领取刷新/推进、重复请求、退出清理、重开数据库重登恢复及HUD单实例PASS；居中摇杆首命中/捕获/拖动方向PASS。最终编译、Console错误0、代码/架构无issue、Metadata10字段无缺失。临时探针归档并移除。证据runs/20261207-home-ui，制作输入client/UNITY-CLI/UIHome，说明migration/modules/home-ui/index.html。截图为506×857实际GameView窗口，参考布局为1080×1920；未做Player发布或设备安全区实机验收。本轮未提交推送。

## 2026-12-07：Home 顶栏修正

按用户要求移除Header和空LeaderPlate装饰面板，货币栏距安全区顶部16设计单位，头像在其下方78处、ID垂直对齐头像。更新UIHome.payload并通过正式ugui重新生成187节点和10字段Metadata，保留原字体及安全区。


顶部布局最终验收：实际Screen=1080x1920，三个货币栏top=1904（顶部16），头像top=1842，在货币栏下方20间距；ID与头像中心对齐。完整ScreenCapture证据client/UNITY-CLI/UIHome/top-render.png显示全部货币栏，先前506x857窗口截图裁切不代表实际渲染缺失。任务/摇杆/退出重入测试PASS ALL，诊断脚本归档后移除。


## 2026-12-08：Home按钮上移
左侧活动Entry101–105顶部从342改为215，右上Entry301–303从225改为78（1080×1920设计单位），保留组内间距。通过正式ugui重新生成并恢复10字段Metadata和字体；实际运行截图buttons-raised.png确认，任务点击、摇杆和退出重进PASS ALL。


## 2026-12-08：Home 运行时寻路显示

按用户确认同时显示网格和路线。HomeGridView以已安装GridMap绘制角色附近绿色可行走网格，半径18世界单位、最多每方向32格；只在角色换格时重建单个Mesh，按实际origin/cellSize及地形高度绘制，不渲染整张1024×1024地图。展示静态烘焙可行走数据，不代替动态障碍可视化。

PathfinderService.CopyAgentPath只读复制当前保留段和剩余规划路线，不重新求路；HomeWorld将定点路径交给HomePathView绘制较粗亮绿色线，起点使用插值后的角色位置。到达/停止/摇杆接管随实际导航清空，退出释放Mesh、Material和GameObject。未修改寻路算法、平滑设置、角色移动和动画行为。

独立本地存档真实Unity登录Home验收：4484个网格顶点、shader有效、请求目的地、10个路径点逐点一致、角色实际移动、摇杆接管清线及退出清理全部PASS。1080×1920完整截图与探针归档在runs/20261208-navigation-view。本轮8文件CodeVerify代码/架构检查无issue；架构静态检查不替代世界职责人工核对。尚未验证Player构建。本轮未提交推送。

## 2026-12-08：平地实际路线平滑（self-tested）

Home原来smoothPaths=false且公共平滑仅前看8节点，空地保留格子折线。现在Home开启smoothPaths，显式shortcutLookAhead=0用于单主角整路直达；公共默认仍8，保留多人短预约范围。GridPathSmoother检查整数扫掠走廊（半格半径）、平地高度与中心线墙距偏好，安全才合并；不使用渲染曲线隐藏逻辑折线。预先生成corners，实际移动和CopyAgentPath共用，障碍版本变化/相邻回退后更新。

长solo路段换目标立即停止旧段，保留连续position，不回拉起点格中心；实际起点偏离中心时扩大硬碰撞走廊检测。普通移动、坡地与墙角约束保持；多人仍默认8格预约。0设置仅用于当前单主角Home，未来多人Home需恢复有限预约或另做短期走廊预约，不能直接复用无限预约。

验证：100×63格空地仅2点，实际偏离直线小于1e-8单位；中途换目标及时且速度连续；墙体绕行、半格贴墙、连续起点旁障碍反例、坡地、多人交叉、动态重算、确定性与100例加权Dijkstra回归PASS。1024格跨度100次走廊检查约25ms（本机.NET测试，非Unity帧耗时）。真实Unity独立存档进入Home，非45°目标(-5,-8)实际2点直线，渲染与导航一致、摇杆接管及退出清理PASS。证据runs/20261208-path-smoothing；未做Player构建或全面性能重测，未提交推送。

### 2026-12-08：Home 取消靠墙惩罚试验

按用户要求将HomeVirtualWorld的PathfinderOptions.wallPenalty显式设为f64.Zero。仅改变Home实例，不修改公共默认值；保留障碍、角色半径、墙角及高差检查。Unity编译与Console错误检查通过，单文件代码/架构检查无issue；本次未重新做运行路线验收，需重进Home创建新的导航实例观察效果。

## 2026-12-08：有限圆角的性能评估与Home接入（self-tested）

用户要求先衡量成本，若大幅增加则不做。参考本地NarDevGH快照SimpleSmoothModifier/AIPath的后处理和距离推进机制，未照搬逐帧转向漂移或整路细分。独立原型比较逐段精确碰撞与控制点包围范围一次验证；采用后者，仅每个安全拐角8个定点二次Bezier样点，倒角最大0.4格且不超过相邻边1/4，最多3次减小，失败保留原折线。直线不细分。

GridCornerRounder只在生成路径时运行。roundSoloCorners默认false，Home显式true，沿用wallPenalty=0；仅solo且shortcutLookAhead=0生成。GridAIAgent沿样点按距离预算移动，CopyAgentPath及绿色路线共享真实样点。整路加半格足迹预约交Free/TrySetObstacle共同使用；动态变更重算，安全预约外放置不额外重算且不掩盖旧未验证版本；StopAgent/StopImmediately可立即停圆角。第二角色成功加入前按实际足迹检查，加入后取消solo圆角并恢复8格预约。多人暂不启用圆角，不能将本次数字解释为多人圆角成本。

性能证据runs/20261208-curve-cost：Unity Editor Mono，128²地图长墙绕行，7组×100次，另100次预热；完整寻路+首帧中位数1.46443ms→1.51013ms，+0.04570ms约3.1%，组间区间重叠，不声称所有地图恒定增加3%。.NET Release集成对比每路径分配28672→29872字节，多1200字节；采样点8→32。200角色回退模式180tick结果hash相同，P95约0.046ms，两开关接近；非整场战斗或设备性能结论。未做Player/IL2CPP/移动设备测试。

功能：位精确重复、拒绝不安全圆角、速度预算/终点、换目标、完整预约、动态变更、预约内远处加入新actor与公开Stop接口PASS；旧平滑/多人交叉/确定性回归PASS。真实Unity独立存档Home35个剩余样点，显示逐点匹配、实际移动、摇杆清线及退出释放PASS。代码与架构检查无issue，独立审查问题已修复。无临时Editor探针残留。本轮未提交推送。

## 2026-12-08：按用户反馈撤回弧线圆角（当前生效）

用户实看认为改善不大，要求恢复。已删除运行时GridCornerRounder及roundSoloCorners选项，撤回圆角专用整路预约、动态版本处理和多人切换分支，恢复弧线前的GridCrowd逻辑。Home继续使用直线平滑（smoothPaths=true、shortcutLookAhead=0）、wallPenalty=f64.Zero，保留运行时绿色网格/实际路线显示。

弧线实现仅存runs/20261208-curve-cost/ArchivedRuntime作为历史研究证据，其Bench/Integration工程改为引用该隔离快照，不参与Unity编译。此前“Home圆角已启用”的记录已被本条覆盖，不得再次自动启用。

恢复后Unity编译与Console错误0；原直线长路、连续换目标、墙角/半径和绕障测试通过；原多人平滑/动态重算回归通过；代码/架构检查无issue。证据runs/20261208-curve-revert。未提交推送。

## 2026-12-08：战斗外技能学习（self-tested，独立复核通过）

Home底部英雄入口打开UISkill，使用旧UISkill面板、技能图标、英雄头像和原字体，1080×1920竖屏，复用FancyGrid/VList。显示已解锁英雄和其SkillList；未学按钮学习等级1，已学隐藏学习按钮，不开放升级/天赋。MasterSystem接管养成，不新增HeroSystem或SkillSystem。

ReqStudySkill经生成Rpc、现有本地会话、LocalServer认证进入DataBaseService事务；校验解锁英雄、可学目录、一级配置，写入hero_ranks并递增revision。重复请求保留已有等级，不重复写入或降级。MasterEntity原位更新HeroEntity，Home角色句柄不变。无新增费用：旧一级UpgradeConds全部为空。新增固定提示维护propCommonText并正式导表。旧技能/角色文本经CommonText.GetLegacy解析LegacyLanguage.CN再查生成语言表；原缺描述保留空白，缺图用原透明common_empty。

真实Unity独立profile：Home入口、学习11004、4→5技能、已学状态、保持当前行与英雄、重复请求、关闭重开、返回登录清理、数据库重开重登恢复、第二英雄格真实射线点击均PASS。生成RPC+SQLite专项9项PASS。最终编译通过，Console错误0；全量手写代码检查无error，三个既有review为GamePlugin预处理分支及CommonText/LoginEntity已有判空，架构无issue。临时Editor探针已删除，证据runs/20261208-skill-learning，说明migration/modules/skill-learning/index.html。未做Player/移动设备验证，未提交推送。

制作修正：当前widget-metadata子路径调用不能替cell生成Metadata，使用正式CLI显式绑定root7/hero3/skill7字段，顺序严格对应VM声明。独立PNG导入必须设置Sprite。旧非玩家角色40001的技能20001没有一级配置，此轮不补造源数据。

## 2026-12-08：技能界面按旧预制修正 — accepted

恢复原纸张底板、黄色学习按钮、圆形头像与技能图标框；按有效prefab覆盖还原Image类型、border、PPU、内缩与尺寸。未学仅底板沿用旧UIGradientGray shader，学会后恢复原色。29节点；Metadata为root7/hero2/skill7。实际1080×1920截图、原参数对照、真实点击学习、滚动、关闭重开、重登存档恢复、第二英雄选择全部通过。独立只读复核无新问题；代码/架构检查无error，Unity控制台0error。证据：runs/20261208-skill-fidelity；临时Editor探针已移除，尚未做移动端/Player构建。

## 2026-12-08：数字键技能请求 — self-tested

Home读取主键盘及小键盘1–9、0的按下边沿，按角色SkillList固定槽位，不按已学列表压缩。当前1–8分别英勇攻击/横扫/刺杀术/割喉/斩杀/轻盈一击/反击/冲锋，9与0为空。按键入AIMaster，固定帧在HomeVirtualWorld校验已学、启用、冷却、敌对关系、存活及距离。无目标时HUD明确反馈，不发技能动作且不消耗CD；用户明确选择严格目标，不允许Home空放。新学习在请求时同步到Actor。原Clip经帧命令驱动动画；伤害、资源消耗、眩晕和冲锋效果仍未实现，本切片不是完整战斗施放系统。

真实Windows数字1按键产生一次请求；无目标/未学/空槽/新学习即时生效/移动保留意图/重置输入均通过。隔离逻辑世界校验超距离、死亡目标、有效目标动画命令和定点冷却；未在产品场景加入敌人。原生按键首次焦点失败后复测focus=True、requests=1。Unity控制台0错误，代码及架构检查无error；临时测试脚本已删除。证据runs/20261208-skill-shortcuts。

## 2026-12-08：取消技能目标限制 — self-tested

覆盖上一条严格目标要求。Home技能按当前朝向释放，不查敌人/距离；保留已学、启用、非被动与冷却条件。实际Windows数字1按键产生一次请求，真实角色Animator进入Attack1，无目标施放开始CD；未学/空槽/新学即时生效/移动意图/重复CD检查通过，控制台0错误。证据runs/20261208-skill-free-cast，临时Editor探针已删除。伤害、眩晕、冲锋位移仍未实现。

## 2026-12-08：Attack1 逻辑时间线与原特效 — self-tested

已按定点逻辑时间推进 Attack1 的 Hit、原挥剑声和刀光；保留原资源目录、挂点及参数，旧 AlphaBlend Shader 仅适配 URP Pass。关闭 Animator 仍触发 Hit、中断取消后续事件并清理表现、退出 Home 无遗留，Unity PASS ALL，独立只读审查无阻塞。详情 migration/modules/skill-timeline/README.md，证据 runs/20261208-skill-timeline。未接伤害、实际预警图形及其他技能事件；未做 Player 构建。

## 2026-12-09：当前剑盾8技能帧与原特效补齐 — self-tested

Attack1–7/Charge已按主角SkillList和实际override导出，保留原事件时间与差异。显示按executionId绑定定义，防止多个技能的相同dataId串用；正常完成退出本次仍在播放的技能动作，修复Charge循环不退出。新增44项原资源，目录与GUID不变，唯一AddAlways Shader通道适配URP；全部9个技能特效无Missing Script。Attack4缺失原声音对象明确跳过，Attack4/5/6空Hit参数保留，Attack7/Charge不补造Hit。

真实登录+RPC学习+8槽逐个施放、原效果实例、事件顺序/数量、逻辑Hit数量、Animator禁用下两段效果、中断、循环Charge退出、全部尾效结束和世界释放均PASS ALL。源码及架构无error，截图无粉色Shader问题。证据runs/20261209-skill-timelines，映射migration/modules/skill-timeline。未实现伤害/预警图形/实际冲锋位移，其他英雄和武器事件另行迁移，未做Player构建。临时探针已移除。

## 2026-12-09：帧同步效果器与 Home 桥接 — self-tested

按原 XBattleEffect 的命令方式新增 BattleEffect 静态入口，运行状态由各世界 BattleEffectRuntime 持有；支持23类命令，技能、BUFF、天赋可复用。配置适配沿用现有表列和定点表达式，命中/定时/弹道由逻辑帧推进，渲染仅消费命令。新增334项原表现资源，保留目录与GUID，实例化时禁用旧玩法组件；骨骼挂点仅影响显示。

37项核心用例、8项实际VirtualWorld召唤用例、325行配置457条定义，以及293条技能Value表达式执行通过。Unity真实登录后验证属性撤销、周期治疗BUFF、原特效/声音/皮肤/链条、弹道到达扣血及回收、原网格位移、眩晕停止已开始路径、退出清理，PASS ALL，控制台0错误。修复空Value生成floor()；本地pathfinder增加SetAgentSpeed以避免效果速度切换吸附格心。独立审查提出的眩晕/路径返回值问题已修正。临时探针归档后删除。

基础攻防命中已接入；完整暴击/闪避/格挡/元素/死亡结算、普通攻击完整目标结算、各产品召唤工厂与表现装配、完整天赋业务流程仍不属于已完成范围。确定性仅验证相同固定步长/输入/种子，未进行联网或Player构建。详情migration/modules/battle-effects/README.md，证据runs/20261209-battle-effects。

## 2026-12-09：Fight 循环播放修复 — self-tested

Fight FBX 的 ModelImporter.loopTime 原为 false；通过 Unity ModelImporter API 为 Boy01 六种武器及通用占位 Fight 开启循环。UnityCLI animator 当前仅接受独立.anim，故导入器设置使用 Editor API；没有手改资源YAML。GUID/引用与攻击动画保持原有资源，Unity升级了旧导入器序列化版本。

真实登录Home后验证运行时克隆Fight.isLooping=true，连续播放2.41周期仍处于Fight；清除fight参数后按原结束点正常返回Idle，世界清理通过。PASS ALL，临时探针已移除，证据runs/20261209-fight-loop。

## 2026-12-09：攻击结束姿态闪烁修复 — self-tested

实际逐帧复现Attack1→Idle（1帧）→Fight。原因是ActorShape.EndSkill无条件选择Idle恢复，与持武器fight参数引导的Fight状态冲突。现按fight参数选择正确待机，保留已开始的过渡，主动结束时使用原0.25秒混合。复测Attack1→过渡→Fight，Idle frames=0，退出释放通过、Console0错误、CodeVerify0问题。修正约定已记录battle-render参考，证据runs/20261209-attack-return，临时探针已移除。

## 2026-12-09：Q/E 武器与动作同步预览 — self-tested

用户选择快捷键验证，不接正式装备持久化。Q/E循环当前剑盾、弓箭、双剑、法杖、徒手、双手武器；外观来自现有表，模型/控制器/技能逻辑时间线在旧技能结束帧消费后一起替换，位置朝向及输入保持，未修改Hero装备或SQL。补齐五种持武器方案34条实际技能动画及24项依赖资源，徒手及未映射动作拒绝施放，保留原作缺失事件/资源审计。

真实键盘E/Q、六方案循环、攻击中切换、准备异常回调、加载中退出全部PASS ALL；旧模型/待装模型正常释放，Hero.Capture不变，Unity控制台0错误，规范0错误。临时探针已移除。使用与边界见migration/modules/weapon-switch/README.md，证据runs/20261209-weapon-switch。未做Player构建。


## 2026-12-09：远程技能与弹道 — self-tested

修复弓武器预览误用战士SkillList、无目标Bullet拒绝发射、43号WeaponMount查找失败。按原配置导出弓/法杖等profile时间线及原弹道参数，加入定点直线/追踪/抛物线、逐帧扫掠、实际命中位置/受击者命令。渲染仅执行命令；原动画事件与旧弹道组件不结算伤害。Q/E选弓后数字1射箭，选法杖后1发火球；预览默认技能不写Hero/SQL。

核心48项测试、293行SkillAttr/45个Bullet绑定、参数覆盖全部通过。Unity真实登录和全武器循环：弓直线/法球弧线、无目标回收、关闭Animator后按逻辑帧发射、真实目标扣血与命中特效位置、退出清理、Hero.Capture不变均PASS ALL。独立审查发现命中位置缺失并已修复；有意自由弹道与旧锁定结算差异已记录。证据runs/20261209-projectiles与projectile-options，说明migration/modules/projectiles。临时探针已归档移除，未做Player构建或联机验收。


## 2026-12-09：箭矢朝向修正 — self-tested

ArrowFire01/ArrowIce01预制根存在88.263度旋转，新表现错误叠加到朝向容器。现将实例根位置/旋转归零，由外层承载飞行方向，与旧LookAt覆盖根旋转一致，内部模型/粒子变换保留。真实Unity验证箭矢forward与发射方向点积>0.999，截图确认箭头朝前，目标伤害/爆点/法球回归PASS ALL，CodeVerify0问题。探针归档runs/20261209-projectile-direction并移除。


## 2026-12-09：可配置世界时间 — self-tested

CONST_HOME_RUNTIME新增realMinutesPerDay=8等六参数：游戏日按现实分钟配置，Battle WorldClock使用f64累计秒推导日历，支持12月、四季、昼夜和逐分钟边界。HomeVirtualWorld经帧命令驱动DisplayWorld/UIWorldTime，原技能/移动步长不随日历倍率改变。正式表导出和本地化文案、独立安全区HUD已接入。18项时钟规则测试和Unity真实登录/显示/物理速率/Pause/Run/关闭清理PASS ALL，规范0问题。当前每次新建Home重置，未接时间SQL存档、离线推进、光照或怪物入侵。说明migration/modules/world-time，证据runs/20261209-world-clock与world-time。


## 2026-12-09：Home昼夜光照 — self-tested

HomeDisplayWorld拥有HomeDaylight，消费既有WorldTime帧快照，平滑调整原Sun、环境光、天空曝光和反射。白天原光照，黄昏暖色，夜间冷色月光并保留最低可见度；初版夜晚偏暗，截图检查后将月光下限调至原强度28%，环境光调至(0.18,0.22,0.32)。原共享材质与场景资产不修改，私有天空克隆在退出释放并恢复原参数。

真实Unity正午/黄昏/夜晚/次晨截图及强度、色彩、Pause、退出释放全部PASS ALL；独立只读生命周期审查无当前流程阻断。证据runs/20261209-daylight，临时探针已移除。

## 2026-12-09：太阳移动与动态阴影 — self-tested

HomeDaylight从WorldTime计算太阳方位和高度，清晨长影、午间短影、傍晚反向；夜间沿用原方向光模拟月光并降低阴影强度。表现插值不影响逻辑，关闭恢复原朝向/阴影强度，不增加灯光或提高阴影质量。真实Unity五时段、暂停和退出清理PASS ALL，独立边界/生命周期审查通过。更新CPU中位数约0.012–0.013ms，Editor GPU波动不足以量化性能差异；未做Player基准。证据runs/20261209-sun-motion，临时探针已归档移除。


## 2026-12-09：世界时间事件与定时刷怪 — self-tested

新增propWorldEvent/propWorldSpawn源表及正式导出，Battle有序日历调度支持年月日/季节过滤和一次、每日、每月、每年循环，既有定点表达式驱动纯条件和显式注册的SpawnGroup。Home每晚20:00敌人少于6时生成3个原作敌方战士，阻挡点整组拒绝；运行验证后将出生点调整至实际可走的(-16,10)。Spawn帧携带角色类型，显示世界预载外观、收到逻辑命令克隆，不让异步加载参与逻辑。

SQL schema5同事务保存时间Raw、事件消费记录和存活怪物，整点/事件后/正常关闭保存；常驻Master接收成功确认再更新内存快照，登录恢复。调度跨年/跨世纪、条件消费/一次恢复与存储事务/升级测试通过；真实Unity两晚生成、第三晚跳过、数据库重开恢复6人且不重复PASS ALL，代码与架构检查passed，独立生命周期审查已修正。证据runs/20261209-world-events，说明migration/modules/world-events。当前敌方单位未接主动追击/攻击AI，不代表完整入侵战斗或完整战斗中途存档；未做Player/远端验收。


## 2026-12-09：怪物持武器姿态与06:30测试刷怪 — self-tested

用户反馈刷怪武器脱手。原因是ActorShape.Clone重建控制器后统一播放Idle且未恢复fight参数；现与原外观工厂一致，激活后复制持武器标记、选择Fight/Idle并评估初始动画。原角色表BIFF XLS与当前propCharacter.xlsx均31个ID，原Lua19个运行字段完整；21001基础NoWeapon+剑盾装备覆盖原配置正确，未擅自改基础控制器或重复覆盖既有路径适配。审计范围为全表ID/字段和21001源行，未重新执行全部Lua数值表达式。

propWorldEvent源表通过UnityCLI单元格dry-run/写入并正式导出改为每日06:30。新世界06:00、8分钟/天时约10现实秒首次触发；既有存档仍等待下次匹配时刻，不重置。Unity自然推进刷出3人、Fight参数与状态、剑41/盾40挂点、近景握持截图、次日触发、条件跳过及SQL重开恢复全部PASS ALL；代码检查0问题，独立克隆状态/控制器所有权审查通过。临时探针已归档移除，证据runs/20261209-monster-appearance。


## 2026-12-09：五职业随机刷怪 — self-tested

propWorldSpawn.CharacterIds替代单角色ID，候选21001战士、22001法师、23001牧师、24001盗贼、25001猎人。每批3人采用逻辑层独立xorshift32部分洗牌无放回抽取，批内不重复；数量超过候选池时耗尽后重新一轮。06:30、出生点及存活数量条件保持。每职业独立属性工厂，表现预载全部候选并沿用原装备/持武器控制器。

SQL schema6将spawnRandomState与同帧时间/事件/怪物原子保存；schema5旧存档保留数据，随机状态0回退稳定worldId种子。核心重复性/恢复/多轮池测试、14项存储升级/回滚测试通过；Unity自然06:30第一批猎人/牧师/法师，跨日条件、数据库重开后下一批与不中断序列一致，8批覆盖五职业模型与持武器姿态PASS ALL。正式代码与架构检查passed，变更检查0错误（可选空快照人工复核），临时探针归档移除。证据runs/20261209-random-spawn；本次未接主动战斗AI，未做Player构建。


## 2026-12-09：Home 怪物行为树 AI — self-tested

每个怪物独立绑定 AIInput/BehaviorAIAgent，按原角色配置初始化五职业技能和装备对应时间线。世界逻辑负责选目标、追击、施法、打击帧和治疗；多角色技能效果按角色与执行隔离。选择按Priority降序、CD升序、技能ID，同分目标以Actor ID排序。ThinkTime[0]用于重寻路间隔且至少0.2秒，不是全部决策降频。

真实Unity PASS ALL：五职业分别真实扣血（含近战）、牧师治疗、暂停、禁用AI、死亡停止、占用出生点重复刷怪、退出和SQL重进恢复AI；核心14项测试通过，Console错误0，Combat截图已检查。变更文件CodeVerify无问题，正式项目code/architecture检查passed；项目既有人工复核提示和静态分析限制保留。证据归runs/20261209-monster-ai。

URP旧GrabPass特效通过运行时私有材质克隆和Opaque Texture Shader适配，原资源不修改，克隆随实例释放。相机颜色拷贝成本未做性能对比，旧深度淡出未完整复刻。存档仅恢复存活身份/HP/位置及重新安装AI，未恢复技能冷却、BUFF、弹道。MP消耗、特殊Boss规则、完整死亡奖励清理重生、Player构建与联机不属于已完成范围。详见migration/modules/monster-ai/README.md。


## 2026-12-09：主角和怪物死亡动画 — self-tested

确认主角被攻击后停止是HP归零，原逻辑已禁止移动/施法但缺少死亡表现通知。HomeVirtualWorld现以HP为死亡依据，记录已发布通知的Actor ID，停止已注册导航、先中断技能，再发送一次Death帧命令；清理角色/世界时释放通知记录。DisplayWorld消费命令，ActorShape清除run/walk/block/stun、恢复动画速度并设置dead=true，播放原Dead状态，不增加另一套死亡计时。

真实Unity确认主角自然HP283→0，Dead非循环动画持续推进且两秒内不重播，移动/技能被禁止；怪物HP归零同样播放Dead，退出清理通过，截图确认倒地。单次复测PASS ALL；控制台仅有测试触发文件读写竞争的IOException，无业务异常，原始记录保留在runs/20261209-death-animation。四个变更文件CodeVerify无问题，正式code/architecture检查通过。未实现复活、死亡奖励或尸体回收。

## 2026-12-09：确认命中的原版 Hit 特效 — self-tested

旧 OnAnimationAttackStart 引用的 react.hitEffects 曾在导出时遗漏。现导出34条武器时间线中的16条命中特效引用，保留原 effect_hit 资源、Center骨点6、follow=1，并在角色加载阶段预载。无参数打击帧仍保留逻辑Hit且不附加特效。实际怪物近战通过目标、范围与角度检查后发 RenderOp.Hit，表现从攻击者执行快照读取特效，在受击者挂点播放；粒子自然结束回收，不修改受击者动画。致命攻击Hit先于Death。弓Attack1原hitEffects为空，继续使用弹道真正到达时的bullet_bow_fire_hit，不重复添加通用特效。

真实Unity隔离验证剑盾Attack1与猎人Attack1：HP降低、对应命令、原粒子实例播放、贴近受击者、致命Hit/Death同帧顺序与退出清理全部PASS；两类截图已检查，Console错误0。正式code/architecture检查passed，目录runs/20261209-hit-effects保存源码审计、探针、报告和截图。首次导出暴露空参数事件后已修复并重新导出。未扩展玩家直击伤害缺口、其他延迟AOE的通用受击配置传递、受击硬直、完整闪避/格挡或Player构建。

## 2026-12-09：怪物追击摇摆修复 — self-tested

定位到追击重定向先强停、非格心SetPath先回格心、相邻段再次被目标换格中断的组合。Home移除重定向前显式Stop；GridCrowd只中断无限平滑的长段，相邻预约段完成后接新路径。从连续位置接相邻段须通过continuousStart保守扫掠检查才能跳过回格心，不安全时保持原路径。未改转身速度、全局lookAhead、寻路算法或移除避让。

独立测试重现X5.7→5.6倒退，修复后5.7→5.8前进；贴墙每0.2秒更新目标三秒内反向0；长段下一tick改向。原多人避让、确定性、动态阻挡、窄通道和坡高回归全PASS。Unity真实登录自然三怪，移动12秒+转向8秒+停止5秒的采样中，>120度方向变化从合计60次降为5次（760与759tick），>60度变化从60次降为7次。场景中仍包含避让和绕障的必要转向，不宣称全部路径零转向。证据runs/20261209-chase-stability及runs/20261209-chase-audit。运行Console0错误，变更CodeVerify无问题，正式项目code/architecture passed；临时探针已归档清理，未做Player构建。

## 2026-12-10：Home 首座可攻击建筑 — self-tested

新增propBuilding.xlsx，先绑定现有客栈100001（HP1000、防御10、玩家阵营），不改变场景原位置、旋转、比例和烘焙阻挡。MasterEntity拥有BuildingEntity，HomeWorld传入纯数据，BuildingActor不注册移动Agent。怪物根据建筑轮廓选择攻击距离和可达站位；远程站位覆盖完整合法射程，弹道按XZ轮廓扫掠命中。逻辑Health/Death驱动原模型变暗，HP0后不再被选为活目标，仍保留占地。本轮没有新废墟模型、修复或升级。

world_buildings与数据库迁移7保存全部建筑，包括HP0。运行验收发现版本上限仍为6导致二次登录拒绝，已同步修为7。真实Unity确认近战/弓箭扣血、外围站位、唯一死亡命令、停止攻击、原Transform/阻挡保持、RPC保存、关闭重开数据库、重启LocalServer及重新登录恢复HP0和损毁材质，最终PASS ALL、Console0错误。专项弹道/AOE与原效果器回归通过，code/architecture passed；历史测试失败保留在runs/20261210-buildings，临时探针已归档清理，未做Player构建。详见migration/modules/buildings/README.md。

## 2026-12-10：帐篷、锻造台接入可攻击建筑 — self-tested

propBuilding.xlsx追加帐篷100000和锻造台99999，均暂用1000生命/10防御/阵营1，固定编号低于客栈100001，避免占用此前版本从100002开始分配的怪物编号。Home现有3座可攻击建筑。复用现有逻辑、表现和存档，不修改模型布局或生产C#。

独立测试存档分别验证两座建筑的真实近战及弓箭伤害、外围站位、摧毁后停止攻击、原Transform/阻挡保持、RPC保存、LocalServer重启及重新登录后HP0和材质恢复，均PASS ALL，Console错误0。证据runs/20261210-building-expansion；临时探针已归档并通过AssetDatabase清理，未做Player构建。

## 2026-12-10：原作属性与正式战斗伤害 — self-tested

修复Character.AttrFactor遗漏，主角10001仍HP283/攻击50/防御18，战士怪21001恢复HP40.6/攻击5.2/防御2.4。Hero恢复存档装备main/core/vice和已学天赋属性，重载不叠加。BattleDamage统一玩家、怪物、弹道/AOE命中及治疗的定点命中/闪避/暴击/格挡/护盾/资源结算；保留旧有效公式与取整顺序，旧未消费event.rate与elementDamage不擅自启用。原动画Normal/Bullet元数据贯通，无参数旧打击帧按原逻辑忽略，360度攻击按全向处理。已学技能启动安装，被动条件在逻辑命中事件中执行。schema8保存伤害随机状态，旧怪物存档HP限制到修正后的MaxHp。

真实Unity独立存档PASS ALL：实际登录、五职业属性、主角52伤害、怪物格挡后1伤害、近战/弓箭打建筑、唯一死亡与停止攻击、原Transform/阻挡保持、RPC保存、SQL重开和LocalServer重启恢复，Console0错误。发现并修复近轴向弹道的定点slab除法溢出，真实坐标回归及原效果器测试通过。属性、公式、被动、时间线、schema升级/事务专项通过，code/architecture passed。证据runs/20261210-damage，映射migration/modules/damage。

本轮未完成施法MP消耗、五秒自然恢复、通用BUFF/Attr资源变更的被动事件、完整战斗快照、Player构建或联机验收；未提交推送。

## 2026-12-10：怪物死亡原作溶解 — self-tested

按XFightLogic/XUnitShape/XStaticEffect还原非英雄死亡的6秒InCubic溶解，迁移原Dissolve材质、CenterDissolve shader、noise09及默认贴图并保留Data内原相对目录/GUID。怪物外观预载后克隆私有材质，身体与武器共同_Clip0→2金边噪声裁切，原作无额外飞散粒子。逻辑层固定帧计时6秒后移除Actor，下一帧Despawn清表现；不由渲染完成回调决定逻辑。主角与建筑保留原死亡行为。

Unity五职业真实登录验收PASS ALL：Dead动画、初始/中段溶解、暂停冻结与恢复、6秒前保留/之后Actor和view清除、私有材质释放、存活邻居不污染、玩家与建筑排除、退出中途清理。截图0/2/3.5秒已查看，当前URP可直接渲染原Shader；Console0错误，code/architecture passed，临时探针通过AssetDatabase清理。证据runs/20261210-dissolve，说明migration/modules/death-dissolve。未做Player构建，未提交推送。

## 2026-12-10：主角自动战斗与摇杆优先 — self-tested

参考旧XAIPlayer/XAIActor/XInput，保留AIMaster接收手动意图，在Home逻辑固定帧推进独立现有战斗行为树。主角按旧默认最短配置CD选可用已学技能，全场索存活敌人，自动追击至射程、面向并施法；怪物既有选技优先级不改。摇杆/WASD方向及点击目的地优先，暂停自动树并中断技能，方向移动不调用寻路；摇杆松手/点击到达后恢复。中心按住摇杆保持手动控制，数字技能键保留。学习成功通过HeroSkillsChanged更新当前技能；武器切换刷新技能集合并保留冷却，换装帧避免连续自动施法抢占。

真实Unity独立存档PASS ALL：登录、无按键自动追击与伤害、实际摇杆raycast/拖拽2秒期间无新技能且移动、松手恢复、死亡换目标、暂停、无敌停止、退出；扩展验证战斗中换弓并实际射箭伤害、换回、新学技能事件同步（内存等级fixture，未重测购买协议）。Console0错误，code/architecture passed，独立审查修正未完成初始化时的AI清理，临时探针通过AssetDatabase移除。证据runs/20261210-auto-combat，说明migration/modules/auto-combat。未做Player构建，未提交推送。

## 2026-12-10：Home 场景清理与材质合并 — self-tested

删除指定 pit_building-60019-f02c3e38ee4df66b0154（含其导航占地）及水井7个coin实例。194个保留对象维持变换、包围盒、法线及224966三角形，通过Unity API生成独立单子网格覆盖，17种纯色URP Lit合为32×1色板及1共享材质。保留对象材质槽368→194；建筑仍独立受击与MPB损毁变色。原FBX不改，临时制作/验证脚本已通过AssetDatabase删除，源归档runs。

导航1024×1024重烘焙，释放69格、没有新增阻挡、高度不变，出生点至四角可达。实际登录、3栋建筑变色、共享材质不污染PASS ALL；同冻结画面批次753→434、三角305524不变，非FPS同比例承诺。前后非删除区域最大色差1/255，最终运行截图正常，Console0错误，代码/架构检查passed，独立只读审查无阻断。说明migration/modules/home-materials，证据runs/20261210-home-materials。未做Player性能测试，未提交推送。

## 2026-12-10：Home 交互建筑与装饰分组 — self-tested

HomeWorldGeometry/Buildings保留已配置旅馆、帐篷、锻造台3个交互建筑，原配置路径不变。其余191模型放Decorations/<原名称类型前缀>，共33组，同组按名称排列，移除空Vegetation/Props节点。194模型世界矩阵与Renderer bounds、140个Collider bounds全部不变；共享材质与导航文件不变（SHA256一致）。

实际登录Home、3栋建筑绑定及损毁变色、191模型逐项类型分组PASS ALL，Console0错误，code/architecture passed，独立只读审查无阻断。临时工具和探针已通过AssetDatabase移除并归档。说明migration/modules/home-hierarchy，证据runs/20261210-home-hierarchy。未提交推送。

## 2026-12-10：水井、狮鹫及pavilion交互建筑 — self-tested

propBuilding新增99998水井、99997 gryphon_1286、99996 pavilion，均沿用HP1000、防御10、友方阵营1。水井井沿2件、井顶、桶2件共5 Renderer置于Buildings/wellrim，统一1个BuildingActor；gryphon_995及邻近桶箱仍为装饰。Buildings现6个实体根、10个模型，Decorations剩184模型。194模型世界矩阵/包围盒与140 Collider bounds、导航哈希全部不变。原3条配置与运行代码保持。

三个新目标逐一真实登录、近战/远程AI伤害、弹道命中、死亡指令顺序、毁后停止攻击、RPC保存、LocalServer重启、重新登录恢复损毁PASS ALL。Console0错误，代码/架构检查passed，源表6行与导出数据一致，独立审查无阻断。临时脚本经AssetDatabase删除。说明migration/modules/interactive-buildings，证据runs/20261210-interactive-buildings。当前接入现有可攻击建筑机制，未新增专用功能菜单。未提交推送。

## 怪物死亡立即释放导航（2026-12-10）

死亡帧清除怪物导航代理与 swept 预约，尸体独立保留六秒溶解；缺失导航代理时不再同步默认位置。五职业死亡当帧原位占位复用、尸体位置、溶解/暂停/清理及独立审查通过。详见 modules/death-navigation，证据 runs/20261210-death-navigation。

## 圆形脚底阴影与固定太阳（2026-12-10）

主角/五职业怪物/换装关闭身体武器实时投影，沿用公共预制和共享柔边黑圆材质；空怪物Shadow配置默认使用公共脚底阴影。死亡同钟淡出、暂停和退出清理通过。太阳方向固定，昼夜亮度颜色保持；本轮未烘焙静态场景。50额外角色同帧测试drawCalls1483→1096（约-26.1%，Editor统计，非FPS）。详情modules/foot-shadow与runs/20261210-foot-shadow。优化前检查点已推送origin/main 472d485b1；本轮阴影优化独立提交。

## 2026-12-10：配置驱动设施任务与解锁NPC — self-tested

追加旅店→医院→商店→狮鹫→铁匠铺五任务，通用InteractFacility读取配置目标、消耗、奖励及解锁列表，不按任务ID写分支。propFacility配置既有建筑路径、NPC角色与站位；保持场景布局。LocalServer SQL v9事务扣费/领奖/永久解锁，MasterEntity随登录和任务回复恢复；HomeDisplayWorld预载NPC，解锁提交后显示，暂停与退出统一管理。NPC暂用已有三维职业角色去武器适配，未迁移二维Spine或实现经营窗口。

实际Unity完整流程124项断言及PASS ALL：五次HUD寻路/交互/领奖、非法请求与资源不足拒绝、幂等、NPC显示/暂停/销毁、服务器重启重登、旧v8存档升级保留英雄资源。代码/架构passed，独立审查通过，临时探针已归档并经AssetDatabase删除。每日06:30刷怪增加铁匠铺解锁条件，不删除已有怪物。详见modules/facility-tasks及runs/20261210-facility-tasks。未做Player构建，未提交本轮改动。

旅店交互点修正（2026-12-10）：Facility ID1站位改(-15,0,-2)、Yaw0。实际HUD寻路/领奖/NPC显示PASS ALL，最终画面确认门前可见、不再藏于树后；其他设施配置不变，证据runs/20261210-inn-point。

任务金币消耗显示修复（2026-12-10）：UIHome不再用资源70001查装备表，改用CommonText金币名称配置。完整任务线、带成本HUD、重登升级与全程0异常通过，code passed、Console0错误，证据runs/20261210-task-cost-fix。

商店NPC遮挡修正（2026-12-10）：ID3改为(1,0,14)、Yaw0，原建筑/导航不变。五个实际NPC均按Game角度复查，任务/重登/0异常通过，证据runs/20261210-npc-visibility。

## 2026-12-10：NPC场景站位编辑器 — self-tested

Rpg3x/Home/NPC站位编辑器，五建筑下创建EditorOnly的NpcAnchor，W/E编辑世界位置与Y轴朝向、Inspector半径、真实去武器Idle预览及Scene交互圈。同步按钮保存场景并调用tools/facility-points写Excel和原e2cs导出，仅发布Facility相关资源。源Excel并发变化、锁定、非法输入和语言引用变化明确失败，普通发布异常回滚；同步时又拖动不误报一致。运行仍读配置，编辑预览不影响战斗。

Unity编辑/Undo/Redo/实际同步/并发编辑/保存重开/预览清理PASS ALL；完整五任务与重登、锚点隐藏和无预览泄漏PASS ALL，全程0异常。代码架构检查passed，独立审查通过，临时探针归档后通过AssetDatabase删除。说明modules/npc-anchor，证据runs/20261210-npc-anchor。未做Player构建，未提交推送。

## 2026-12-10：水井与废墟交互NPC — self-tested

水井复用building99998，新增Facility6；rubble移Buildings并以99995注册建筑，新增Facility7。各增NpcAnchor和默认开放NPC，UnlockTask0登录事务幂等入库，不修改原5任务或用户既有站位。七导航点可达、NPC显示/点击、原任务线、旧档升级、SQL重开恢复及0异常通过。code passed、独立审查通过，证据runs/20261210-extra-facilities，说明modules/extra-facilities。未做Player构建，未提交推送。

## 2026-12-10：旅店、医院、商店完整模型 — self-tested

按原完整态图与当前模型的尺度/pivot制作真实几何修复版，保留独立损毁模型。Blender源位于art/repaired-buildings，FBX与单材质优化prefab位于Assets/Models/Miniwow/Repaired。三角面8292/2216/672，Unity导入与材质合并bounds误差0、UV2有效、Console0错误；正反面独立审查通过。Home场景、NPC站位、配置与导航未改，任务完成切换完整模型尚未接入。详见modules/repaired-buildings与runs/20261210-repaired-buildings。未提交推送。

## 2026-12-11：双坡木棚修复版商店 — self-tested

用户选用当前双坡蓝屋顶木棚作为商店，修补孔洞/檐口/木构件并保留造型。新增Shop-Gabled-Repaired.blend和shop_gabled_building-60019_repaired预制，原破损模型与此前四坡亭保留。1012三角面、单材质、UV2有效，Unity导入0错误，13旧文件哈希不变。证据runs/20261211-gabled-shop；任务修复切换未接入，未提交推送。








## 2026-12-11：修复完成后的 NPC 显形 — self-tested

单段青白闪现接入修复完工，0.2 秒显示 NPC、0.9 秒清理；4 层24粒子，无新实时灯光。配置90008指向独立特效预制。暂停、刷新、防重播和重登录检查PASS ALL。详见modules/facility-repair/NPC-ARRIVAL.md，证据runs/20261211-npc-arrival。未提交推送。

## 2026-12-11：每三小时随机刷怪 — self-tested

WorldEvent 每天八个时点（00:30起每隔3游戏小时），保留ID1的06:30；原铁匠铺解锁及敌人少于6条件不变。每波从五职业随机3只。Excel源与导出同步，实际调度器跨两天/恢复/跳过及随机选择测试PASS ALL，Unity导入编译通过、Console无错误。证据runs/20261211-three-hour-spawn与runs/20261211-three-hour-config。未提交推送。

## 2026-12-11：周边随机入侵与怪物显形 — self-tested

WorldSpawn新增Points，八个外围点经Unity导航逐点验证；每波确定性随机选点、失败换点，原三小时/三怪/职业池与解锁条件保持。新Spawn帧播放共享NPC显形，初始读档不播，目标销毁安全清理。修正粒子速度曲线模式报错。隔离SQL场景测试PASS ALL，48个怪物主动向村内目标移动；控制台0错误。CodeVerify无错误，独立审查及随机单元测试通过。见modules/world-events/RANDOM-APPROACH.md、runs/20261211-monster-arrival。未做Player构建、未提交推送。

## 2026-12-11：入侵先到NPC周边再攻击 — self-tested

行为树新增Approach阶段，Facility站位提供逻辑落点、可达/动态占用检查、停滞轮换，Home平滑预约范围改8。hasEnteredVillage通过DTO/复制/SQL10保存恢复；旧怪补入城。实际8方向24怪全部抵达，抵达前无施法、之后进入战斗，旧SQL迁移与双状态重登PASS ALL。发现并修复建筑缺移动速度属性时减速Buff异常，效果器回归和独立行为树测试通过。代码无错误，Unity Console无错误。详见modules/monster-ai/VILLAGE-APPROACH.md及runs/20261211-monster-rally；未做Player构建，未提交推送。

## 2026-12-11：角色最大索敌范围 — self-tested

接入已有AI.DetectionRadius，默认8Unity单位，十个英雄/怪物角色独立AI行及Character引用。半径约束Select、缓存目标及fallback，超出停止追击；手动移动、入城与已飞行弹道不受影响。Unity远处刷怪主角不动/不施法、边界、丢失追击及独立配置测试PASS ALL，代码架构检查和独立审查通过。详见modules/monster-ai/DETECTION-RADIUS.md，证据runs/20261211-detection-radius。未提交推送。

## 2026-12-11：怪物就近入城 — self-tested

取消ID轮转NPC；首次按实际可达path.cost选择最近落点，正常行进锁定，停滞优先同NPC换侧，耗尽后才换附近NPC。全阻挡重试可恢复旧候选。8方向最低成本独立对照、24怪并发全部入城、攻击门控及双状态存档恢复PASS ALL。CodeVerify/架构无issues，Unity Console无错误；证据runs/20261211-nearest-entry。技能目标语义、DetectionRadius、寻路库未改。未提交推送。

## 2026-12-11：寻路线显示开关 — implementing

HomeSceneBindings 新增 Show Navigation，默认关闭运行时网格和路线；Inspector 可切换。关闭时跳过网格几何更新与路线复制，寻路逻辑不变。Unity 编译、控制台与 CodeVerify 检查通过；未执行 Play Mode 视觉验收。证据 runs/20261211-navigation-display。未提交推送。

## 2026-12-11：法杖冰雨与救火任务 — self-tested

Skill16001新增三维冰雨，所有技能增加CastCondition，主角与怪物选技/施法校验武器条件。五层空间粒子及独立灾害火焰，逻辑三秒Hit决定灭火，暂停/中断/重复拒绝/范围均有验证。新增学习→商店→旅店→医院灭火任务，自动衔接原修复解锁链，SQL保存及重登PASS ALL，旧已解锁建筑跳过灭火不清档。修复切换法杖时相机跳回初始位置。CodeVerify/架构无errors，Unity Console零错误，临时Editor探针已归档移除。详见modules/hailstorm/README.md，证据runs/20261211-hailstorm及runs/20261211-hail-config。未做Player构建，未提交推送。

## 2026-12-11：冰雨目标点修正 — self-tested

键盘入口与按钮统一绑定当前救火建筑中心，每次请求刷新逻辑任务目标；无任务时将朝向归一化，避免每帧位移导致落点贴近角色。隔离存档三建筑键盘0施法中心逐一断言、灭火及重登PASS ALL，Console零错误，CodeVerify无issues。正式重置存档未改。


### 2026-12-11 冰雨手动点位引导 — self-tested

16001新增AutoCast=false/Channel/Point，采用旧火雨14006的Magic1循环动作。自动AI排除手动点位技能；数字键0按鼠标地面点施法，救火按钮传建筑中心，通用入口不再锁任务建筑。3秒引导期间停止导航，移动中断且停止粒子，重复请求不重启。隔离SQL Play Mode测试验证待机不连放、任意地面点、循环骨骼运动、站立、移动取消、不提前灭火、三处任务和重登持久化。结果runs/20261211-hailstorm/result.txt=ALL，正式进度未修改。CodeVerify code/architecture无issues；未执行Player构建。


### 2026-12-14 重登怪物恢复战斗 — self-tested

根因是e2cs标量bool未赋值，AutoCast在正式bytes中全部变成false，而非存档AI未恢复。源表AutoCast改int，54个旧技能为1、冰雨16001为0；WorldEventConfiguration用!=0映射bool。正式导出核验55行通过。使用当前3个怪物的正式存档副本运行，确认三个怪物施放技能、逻辑打击帧、建筑扣血，冰雨保持手动；runs/20261214-monster-resume/result.txt=ALL。临时Editor探针清理，正式存档未修改。未改共享导出工具；未做Player构建。

### 2026-12-14 医院救援、招募与制药 — self-tested

59004 后接救援、招募石盾加伦、医院与商店修复、采购宁神花、制作微效药剂、治疗，之后继续旅店。详见 [模块说明](modules/rescue-production/README.md)。独立 SQL 档预置完成灭火，Unity Play Mode 验证导航、清障与救起表现、移动取消、重复提交、独立英雄、成本和产物、重登状态，结果 runs/20261214-rescue-production/result.txt 为 PASS ALL。正式档未重置。当前仅任务内配方，无自由生产队列与守村 AI。

### 2026-12-14 守村、狮鹫和旅店补给 — self-tested

加伦治疗后守村，狮鹫任务招募凯和托比，旅店补给后继续铁匠铺。支持重复购买、生产排队、在线和离线交付。Unity 独立档验证通过，见 [模块说明](modules/home-supply/README.md)。

### 2026-12-14 首次出征 — self-tested

旅店补给后从狮鹫编队进入 Home 村外战斗，通关后继续铁匠铺。独立旧档副本通过撤退、战败、胜利、重复提交和重登测试。见[首次出征](modules/expedition/README.md)。

### 2026-12-14 Mini Legion Warband HP — self-tested

新增怪物 28013 至 28020，配置角色、AI、名称、标准模型、动画与普攻帧。正式 Excel 重导数据一致，8 个模型通过 Unity Play Mode 加载检查。Home 刷怪池未调整。见[角色映射与验收](modules/warband/README.md)。

### 2026-12-14 Home 定时入侵切换至 Warband — self-tested

定时刷怪改用第 2 组，首次出征保留第 1 组。Unity 独立档验证定时触发、模型匹配、重登与攻击命中帧。见 [Warband](modules/warband/README.md)。

### 2026-12-14 Home 双入口围栏 — self-tested

旧工程 Art/Build/FBX/Props/Fence.fbx 的 78 段围栏合并为两个网格，共用棕色 URP 材质。HomeWorldGeometry/Decorations/VillageFence 下 15 个 HomeObstacle 碰撞体随 HomeGrid 烘焙。铁匠铺东侧和医院南侧各留一道常开门。8 个刷怪点分别验证单门连通、双门封闭与实际 A* 路径。独立测试档在 06:30 刷出 3 名怪物，重登后触发攻击命中帧。重建工具见 [FenceBuilder](../tools/home-ground/FenceBuilder.cs)，临时放入 Assets/Editor 后在 client/Library/FenceBuilder.request 写入 build，输出目录为 runs/20261214-fence。

### 2026-12-14 Home 单门围栏 — self-tested

按俯视标注外扩至西侧木桥、西北岩石和南侧树林。184 段栅栏仍合并为两个网格，只有铁匠铺旁 X=6.5、Z=29.5 至 35.5 开口。propWorldSpawn 两组的西侧和西北点移至 (-98,15)、(-68,58)。HomeGrid 重新烘焙，8 点路径均过此门，封门后全部隔离。独立档强制西侧出生并重登，观察到怪物经过门口并触发攻击命中。重建工具 [FenceBuilder](../tools/home-ground/FenceBuilder.cs) 输出到 runs/20261214-single-gate。

### 2026-12-14 Home 金矿与苦工 — self-tested

HomeWorldGeometry/Buildings/MiningStation 下的金矿位于 (-22, 29.5)，seam 和 drop 为作业、交货挂点。场景资源使用自建低模与现有 28019 苦工的工作动作。铁匠铺解锁且存活时，HomeMiner 按定点逻辑帧和共享寻路推进，HomeMineView 负责插值和背包矿石表现。收料箱仅显示本次进场前 3 趟矿石，不修改账户及配方。重烘 HomeGrid，独立档验证连续两次交付，工具见 tools/home-mine，记录与预览见 runs/20261214-mine。

### 2026-12-14 铁匠铺旁金矿解锁与招募 — self-tested

保留手调 GoldMine 位姿，移除树 1028、1178、880、937、938，恢复其余树木并重烘导航。GoldMine/seam 为工作挂点，propFacility 9 的 X、Z 为玩家交互点。章节顺序为 62005 修复铁匠铺 → 62008 开通金矿（2 秒）→ 59017 招募矿工（1 秒）→ 62006 珠宝店。两步免费，复用 TaskInteract 和 SQL 领取记录。矿工不进入英雄名单，重登恢复开工，矿石仍为场景表现。独立档 MineProbe 通过提前招募和远程开启拒绝、实际导航及点击、重登和两趟交货。证据在 runs/20261214-mine-site。

### 2026-12-14 铁匠铺修复阻挡与矿路 — self-tested

移除 bush_1015，金矿移至 (14.5,17.5)，矿口 (11.5,20.5)，交货点 (8.5,23.5)，玩家交互点 (9.5,19.5)。HomeBakeProfile 忽略 HomeRepairDebris 层。可移除木板使用 propFacility.RepairHidePaths 登记，逻辑按未解锁状态添加动态阻挡，解锁提交后移除。HomeGrid 保留永久建筑。MineProbe 实测 22 格释放，炉子仍阻挡，重登和两次交付通过。记录见 runs/20261214-forge-grid。

### 2026-12-14 Home 招募英雄巡逻与建筑支援 — self-tested

在村招募英雄按设施 ID 错开起点，轮巡已解锁且尚存的固定 NPC，停留 2 秒。敌人对 NPC 建筑实际造成伤害后，优先响应第一处警报，同一袭击者继续命中时刷新 10 秒时限。出征期间暂停。Unity Play Mode 使用独立存档，三人均访问多个 NPC。模拟两处建筑受击，确认三人赶往第一处并有英雄命中，移除首敌并再次触发第二处受击后三人转向第二处，移除敌人后恢复巡逻。记录见 runs/20261214-patrol/result.txt。

### 2026-12-14 Home 冲锋寻路 — self-tested

首条即时指令为 Path 的主动技能在施放前验证目标与路径，逻辑层按表中速度沿网格冲锋，接触后执行后续指令。11008 沿用 4–7 单位施放距离和 12 单位/秒。独立存档验证主角手动与自动施放，测试时自动选技仅启用冲锋。直线路径插入阻挡后由 5 单位绕行至 1.02 单位触发眩晕，无目标、重复施放、中断、退出检查通过。自动施放记录见 runs/20261214-charge/result.txt。

### 2026-12-14 Home 战斗与本地服务线程 — self-tested

新增单线程调试与默认工作线程调度，主线程按固定步授权，控制命令和显示帧按批次交接。本地会话串行处理协议和 SQLite 事务，回到主线程发出回复。三波入侵、805 帧有序交付、快捷键、存档重登、线程回收和最小世界双模式回放通过。测试范围及剩余性能问题见 [调度记录](modules/battle-thread/README.md)。
