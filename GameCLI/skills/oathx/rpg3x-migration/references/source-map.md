# 已核实的旧工程导航

2026-12-01 初次源码盘点；这是定位和抽样阅读，**尚未运行旧 DEMO，也未证明全量行为**。

| 范围 | 相对旧根的真实位置 | 用途 |
| --- | --- | --- |
| Unity | client/client | ProjectVersion 为 2021.3.43f1；目标为 2022.3.62f2 |
| 启动 | programmer/code/Scripts/Application.lua、requires.lua、Core/XRootContext.lua | include、启动、实体/系统装配 |
| 主业务 | programmer/code/Scripts/Game | System、Entity、UI、Fight、AI、Common |
| 旧 C# 桥接 | programmer/code/Sources | 按实际依赖查阅，不能整套迁入当前框架 |
| 页面注册 | programmer/code/Scripts/Game/UI/UIConfigure.lua | UIStyle、prefab路径、层级、缓存、异步及销毁策略 |
| 原生 UI | client/client/Assets/Resources/Widgets | 已找到 UILogin.prefab、UIFight.prefab；不是仅有脚本的空壳工程 |
| 美术 | client/client/Assets/Art 与 Assets/Resources | UI、模型、特效、音频、动画、材质等；按资源引用闭包导入 |
| 配置源 | design/config | 大量 prop*.xls；有角色、掉落、技能、天赋、商店、玩法、关卡和语言 |
| 生成配置 | design/config/data、programmer/config/{client,common,server} | 先核对导表链路，不能把所有目录都视为同一权威源 |
| 服务端源码 | server/project/server/{app,core,etc,resmng} | 后续接入；本地阶段仅按需查业务规则，不启动旧服务或读取输出密钥 |

`client/client/Assets/Code` 是指向 `programmer/code` 的 Junction；`Assets/Config` 指向 `design/config/data`。只读真实来源，禁止复建这些链接到新项目或递归复制其缓存。旧根 `initlink.bat` 含链接创建命令。

## 已读到的关键行为

- Application.main 清理 LuaTimer、设置随机种子、require 模块，然后 XRootContext.Startup 与 XPrefs.Load。
- XLoginSystem.RequestHost/TryReqHost 请求 host；OnHost 运行服务端 patch.text 的 loadstring，再登录和加载玩家数据；Successful 发 LoginSuccess。
- XControllerSystem.OnLoginSuccess 卸载 Login 并装配 Fight。主流程是进入战斗，不能凭标准模板擅自新增 Home 大厅。
- XMasterEntity 集中管理资源、英雄和章节；Grab/Cost 同时更新资源、触发旧事件并发 RPC。C# 迁移需拆分业务所有权和通信编排，防止先扣资源后请求失败、重复领奖或负余额。
- 已列出 5 个 System 文件：Controller、Fight、Guide、Login、Remind。它们不等于只有 5 个业务模块，其他规则散落在 Entity、UI 和 Fight。
- UI 列表包含角色/背包/详情、技能/天赋、商店/抽取、无尽/挑战/副本、匹配、引导/设置及公共浮层。不能仅按文件名前缀判定完成度。

后续每个模块必须继续阅读其具体方法、真实 prefab 组件与配置引用，必要时在隔离旧工程副本运行以取得视觉/行为基线。未经验证的源码推断明确标注；不要为了取证让 Unity 升级或重写原工程。
