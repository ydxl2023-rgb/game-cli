---
name: rpg3x-systems
description: RPG3X 项目中开发 GamePlugin、Launch、Login、Master、Home 等模块，审查生命周期、事件与原作排版。
---

# 业务系统与 C# 规范

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

先按 [系统流程](../system-development/SKILL.md)、[作者风格](../references/development/AUTHOR-STYLE.md) 和 [Core](../core/SKILL.md) 核对已有接口。用 LoginSystem 和 GamePlugin 对照一条从输入到结果的实际调用链。

## 实施

Plugin 负责模块装卸、协议注册与注销。System 编排事件，Entity 管数据，UI 发意图。用 XPluginUtility 派发。遵循框架 bool 回调语义，失败就近返回。控制体另起行，按业务步骤空行，英文 XML。避免重复状态、无需求的超时、请求代次和空包装。

## 验收

验证首次启用、关闭重开、加载中退出、重复登录无重复订阅。运行 CodeVerify 的 code 与 architecture 检查，人工复核职责。

按需查阅 [local-login](../../../examples/unitys/rpg3x/migration/modules/local-login/README.md)、[master-entity](../../../examples/unitys/rpg3x/migration/modules/master-entity/README.md)、[home-entry](../../../examples/unitys/rpg3x/migration/modules/home-entry/README.md)。
