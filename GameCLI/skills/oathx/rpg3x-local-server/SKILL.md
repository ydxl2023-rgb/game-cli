---
name: rpg3x-local-server
description: RPG3X 项目中开发 LocalServer、登录全量下发、离线会话和 DataBaseService 业务读写。
---

# 本地服务器与登录

以 `examples/unitys/rpg3x` 为产品根。先读 [工程约定](../../../examples/unitys/rpg3x/AGENTS.md)，涉及 C# 时遵守 [开发规范](../development-rules/SKILL.md)。旧 Lua 工程只读。历史记录与当前实现冲突时，按用户最新约定和实际源码核对。

## 定位

对照 [RPC 协议](../rpc-protocol/SKILL.md) 追踪 Host、Login、进入 Home。GamePlugin 管 LocalServer 生命周期，LocalServer 持有并释放 DataBaseService，安装阶段不创建 HeroEntity。

## 实施

LocalServer 实现协议，数据服务负责建库、迁移和查询。用生成的 Rpc 入口和现有会话路由，HTTP/TCP 标签可以绑定本地会话。回复经 Rpc 投递。避免新建 XRpc、Repository 或重复调度层。

新增 SQL 迁移时同步更新最高支持版本，历史迁移编号保持不变。验收必须关闭数据库后用新的 DataBaseService 重开同一存档，并验证更高版本的存档仍会被拒绝。

## 验收

在隔离库验证首次建号、旧档登录、完整英雄列表与任务下发、重复请求和退出重进。区分本地会话验证与真实远程链路。

按需查阅 [local-server-simplify](../../../examples/unitys/rpg3x/migration/modules/local-server-simplify/README.md)、[server-initialization](../../../examples/unitys/rpg3x/migration/modules/server-initialization/README.md)、[login-hero-data](../../../examples/unitys/rpg3x/migration/modules/login-hero-data/README.md)。
