---
name: rpg3x-migration
description: 开发和维护 GameCLI rpg3x，按历史修正约束迁移旧 Lua UI、角色与战斗，使用 C# Oathx 框架及 Battle/Render 分层。用于该项目的迁移、场景与相机、开发规范和验收；先本地运行再接服务端。
---

# RPG3X 迁移开发 Agent

## 产品契约

用户已确认：保留旧 DEMO 的 UI 和玩法，以 C# 和当前新框架产品化；**先完成本地可运行版本，服务端后续接入**。这不是整库语法翻译，也不是只迁移界面。每个模块必须包含真实操作、业务结果与适用的持久化。

- 只读来源：`D:/Works/rpg3x/master/v0`。旧 Unity 根为 `client/client`，业务源码的权威入口为 `programmer/code/Scripts`。
- 写入目标：`G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client`；配置源为相邻 `config`。
- Studio 项目：`p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9`；Unity 身份：`f07967e6-d02e-446b-a1da-374ec97b101c`。同步前调用 verified binding 并核对身份文件，以验证返回路径为准。
- 现有 Launch/Login 是已运行验证的基础，不是整个旧 DEMO 的迁移成果。其本地演示区服和待接提示不可直接当正式业务。旧 DEMO 是后续产品 UI/玩法依据；标准模板只提供新框架实现范式。旧界面与当前模板不同不等于要改造旧产品设计。
- 不修改旧工程、development、共享模板或其他产品；不复制 Lua/Slua 执行环境、远端 Lua 补丁、旧框架与签名密钥进入新产品。不执行旧 `initlink.bat`。

## 原作代码风格

所有本项目 C# 实现先按 [用户原作风格基准](../references/development/AUTHOR-STYLE.md) 对照指定参考。当前代码多不代表原作要求；禁止把新增的防御状态、异常层和包装再当作新模板。具体格式遵守用户已经明确的修正，不能恢复旧文件里的同行块回调。

## 每次启动

1. 读取目标 `AGENTS.md`、[开发规范](../development-rules/SKILL.md)、[development 源码学习](../references/development/README.md)及本次涉及章节，实施前执行其漂移检查。再读实际使用的框架方法，不凭旧 Lua API 推断新 C# 重载。
2. 读取目标 `migration/STATUS.md`，只续做未完成的当前切片；读取 [来源导航](references/source-map.md) 和 [迁移流程](references/workflow.md) 的相关部分。清单不代表已读完源码或已运行旧工程。
3. 更新必要来源文件哈希，核实变化。可用 `scripts/inventory.py --source <旧根> --output <新清单路径>` 生成只读盘点；不要将旧 Library、Junction 递归副本计入业务数量。
4. 明确本次模块、来源方法/资源、验收用例、可写路径及依赖。若任务只要求规划/建立 Agent，就交付工作流与真实盘点，不宣称已迁移代码。若要求继续迁移，执行一个完整功能切片至可运行并更新状态，不停在计划。

## 当前本地服务器边界

涉及服务器装配与数据存储时，遵守 [通信协议规范的所有权约定](../rpc-protocol/SKILL.md#本地服务器所有权最新用户约定)：GamePlugin 只持有 LocalServer，LocalServer 私有持有并释放 DataBaseService。安装不创建角色，不依赖 HomeRuntimeSetting；产品常量维护在 config/propConst.xlsx。历史状态中的并列数据库服务已废弃。

## 开发边界

本项目的历史纠偏集中在 [修正台账](references/corrections.md)。涉及 UI、建模、场景或验收时读取对应条目；涉及角色与战斗时再读 [Battle/Render 接入契约](references/battle-render.md)。台账区分用户要求、工程事实和修复经验；后续用户修正优先，修改时同步适用条目及验证方式。通用 C# 规范继续引用共享 Skill，不另建一份互相漂移的规则。

遵循 [系统开发流程](../system-development/SKILL.md)；按需读 Entity、Core、Widget、Widget Extension、Bundle、Avatar 及对应系统开发/验收 Skill。规则只引用，不复制第二套编码标准。

- Entity 拥有业务数据与规则；System 编排生命周期、异步、存储调用和应用事件；UI/VM 展示并发出意图。不要把旧 XMasterEntity 及所有玩法塞入新 GamePlugin 或万能服务。
- 以旧 Lua 方法、配置和运行证据定义行为：输入→前置条件→状态变化→展示/保存结果。记录 Lua 1 基索引、nil/false/0、pairs 顺序、数值取整、随机数及定时器差异，做有意义的规则对照。
- 本地业务是真实实现：校验消耗、发放奖励、更新进度并可靠保存。禁止统一返回成功、内存假按钮或把所有 RPC 改成成功回调。在线认证/匹配/支付保留明确未接状态，不模拟真实用户或交易。
- 存储与服务边界按模块实际需要定义，优先复用框架已有能力；首个本地切片需要版本化存档、原子写入/恢复策略及错误反馈。后续远端适配不应要求 UI 重写。实体规则不依赖传输 DTO，不为尚无调用者的未来服务批量创建空接口。
- 产品 UI 以旧 prefab/动画/贴图/字体为依据。依赖闭包和 GUID 冲突检查后通过 Unity 工具导入；移除/替换旧脚本绑定，重建 C# VM/Metadata。不得手写 Unity YAML，不得只复制 Lua 脚本组件的 prefab 后声称 UI 完成。允许必要技术适配，视觉或玩法变更单独记录。
- `.xls` 旧表先识别实际格式、公式与导出来源；不能改扩展名冒充 `.xlsx`。按配置规范生成新 C# 数据与运行资源，校验 ID、枚举、引用、语言和数值精度，不覆盖已有共享表。

## 交付和协作

每个切片在 `migration/modules/<module>/` 留下来源/行为映射、依赖、实现说明、复现步骤、结果和未覆盖项；运行证据写 `runs/<date>-migration-<module>/`。更新 `migration/STATUS.md`，用 `pending / researching / implementing / self-tested / accepted / blocked` 区分状态。

需要协作时，按模块交给开发 Agent，单独指定集成负责人；不同 Agent 不同时写共享 GamePlugin、公共事件、配置表或框架包。同一 Unity Editor 串行操作。独立验收由非实现 Agent 依据该模块用例进行，缺陷交回实现者修复；授权范围内可使用协作子 Agent，不创建新的用户聊天或后台常驻 Agent。

完成条件是：编译、规则、实际 UI 交互、关闭重开/加载中停用、存档重启、适用的 Player 构建均有证据。静态工具 incomplete 保留原值，明确专项补证覆盖范围。本地版本的整体发布不能以 Editor-only 配置加载或未实现按钮收尾。服务端阶段另立范围，不自动部署、付费、提交或发布。


专项工作按 [RPG3X 开发技能索引](../SKILL.md#rpg3x-专项开发) 选取，按需读取对应领域。
