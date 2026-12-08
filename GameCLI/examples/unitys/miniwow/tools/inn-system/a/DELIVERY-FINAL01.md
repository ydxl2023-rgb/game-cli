# MW-064：A 表现、资源与原生制作交付（final01）

状态：A 开发交付完成，正式候选已冻结；本报告不是独立验收签字，也不将 MW-064 标为 done。R 仍须签功能、原过程/UI 动态及代码规范。报告由只读已冻结正式资产、框架依赖及既存原始作者结果生成；没有操作 Unity、存档、用户进度或 computer-use。

## 候选与入口

- `client/Library/GameCLI/InnSystem/final01/manifest.json`：6710 个正式输入，SHA256 `1671865a09f472511caaeb8da4b060af0fca8811767179689b19fc8833b10f91`。
- `tools/inn-system/a/RESOURCE-GUID-INDEX-FINAL01.json`：100 个页面、世界、动画、图标及直接序列化依赖，含资产/Meta 哈希、GUID、Git HEAD GUID、候选逐文件核对、逐英雄 Body/Head 配置、作者原始结果哈希及 14 个正式源码哈希。82 个已存在 GUID 全部保留；18 个新资源；已索引正式资产及源码均与 final01 一致；直接 GUID 引用均解析为正式资源、目标包或 Unity 内建资源。
- `tools/inn-system/a/MECHANISMS.md`：原方法、目标框架实际重载/成功调用、所有者、提交边界及必要差异。`source-ui.json` 和 `ICON-SOURCES.json` 是已冻结作者输入，不在本次报告阶段刷新。
- `tools/inn-system/a/workspace/` 是早期分工草稿；正式 `client/Assets` 才是交付，不应以草稿覆盖已集成修改。

## 正式表现支持

| 范围 | 已交付行为及所有权 |
|---|---|
| 产品、原料、详情 | 按完整 Goods 顺序、稳定 productId 投影，显示真实库存、最终价格及配置详情，默认最后产品；支持六档图标。没有以全局制作数假称每种食物统计。 |
| 制作 | 成功经济提交后播放 3 秒制作与 0.5 秒飞料。手动仅限制本次产物材料卡，自动和其他配方独立；飞料按实际 productId 于布局完成后读取当前材料卡图标/坐标。表现不产生第二次经济提交。 |
| 自动开关 | 原 AutoCraftButton 图形及勾选投影真实持久开关。10 份目标、3 秒节拍、在线所有权由 Inn 业务持有；UI 不运行生产计时或离线追产。 |
| 服务身份 | 房间按真实 Dining 身份显示 BodyIcon、个人倒计时及进度；不使用同一主角 Spine 替代多人。手动选择器显示真实本人身份、状态与资格；GoingToWait/Waiting/GoingToRest 可取消，已付费不能取消。 |
| 导航与容量 | HomeInnRuntime 只投影真实访问，沿原 RestWaitPoint 随机等待点和 NavMesh 至 RestPoint；到达发送 visitId/heroId/phase 给 Inn 复核。世界不写库存、钱包或恢复。容量消费者由业务所有者真实服务。 |
| 进出店 | 仅 Dining 隐藏实体；GoingToRest 仍真实行走，Leaving 重新显示。恢复后沿原 Hotel 15 槽出口偏移；没有新增回走路线。重启付费访问从 RestPoint 恢复，不从招募/医院默认点伪装到店。 |
| 独立反馈 | 真实付款显示持久 paidGold；真实恢复显示 recoveredPower；收入领取成功结果才显示入账。MoneyFloat 原 in/in2 完整轨道与下一动作解耦，离店同帧释放服务；动画跟随既有实体且自然清理，Home 卸载统一释放。 |
| 收入领取 | 实际玩家进入原旅店范围，沿现有五币轨迹、0.1 秒错峰、0.25 秒二次飞行；0.5 秒表现回调才请求业务成交，0.75 秒完成清理。没有页面领取捷径。世界附件 routeOwner 由现 Home Ready 和实际对象引用校验。 |
| 现有系统仲裁 | 购装/税金读取逐英雄 IsInnServing；世界不新增英雄 AI。HomeOpeningScene 区分服务所有权与 paid Dining 隐藏，防止预留名额就隐藏实体。 |
| 升级与页面资源 | 保留既有 UIInn GUID 和原三层 Spine，复用已安装原升级 Glow/Commit 组件与资产并使用独立舞台；不引入升级规则。 |

## 原生作者及资源身份

`Assets/Editor/MiniwowInnSystemSetup.cs` 在停止 Editor 中消费明确队列 `Library/GameCLI/InnSystem/setup.request`，world/page 均先 dry 再 apply。资产使用 AssetDatabase、PrefabUtility、EditorSceneManager，Metadata 使用目标 `WidgetMetadataPrefabGenerator.GenerateAt`；没有手写 YAML 或生成 C#。

原生作者是当前完整 `MiniwowInnSystemSetup`。旧 `MiniwowInnSetup` 会还原首档页面，不应再次运行。此前 MECHANISMS 中“可由 UnityCLI 调静态作者方法”的宽泛表述以本报告为准：当前 UnityCLI `call` 有 Play 限制，正式作者实际使用停止 Editor 队列；不要为作者进入 Play。

| 关键资源 | GUID |
|---|---|
| UIInn.prefab | `9b7528150acee9f4d93f37830e94f51d` |
| UIHomeHospitalEntry.prefab | `12d9c39ef2501f240b1ec87f12a0ab23` |
| Home.unity | `e16c68617223c404ca3f8004f6872337` |
| InnIncomeIn.anim | `0c14de1b4e92ffd489e3d8ef2d62fabf` |
| InnRecoveryIn.anim | `93a43bd138ce9ff4fb60c43a1689d157` |

12 张 ApMaterial/ApItem 1～6 图标逐字节等于原提取文件，各有独立 GUID；Function_25、倒计时背景/填充、自动开关勾选与背景、实际 Home 七身份的 Body/Head 和升级依赖见资源索引。Home 作者只绑定 Village 主英雄及当前 RecruitHero 六身份 `[125,129,133,143,127,139,138]` 的真实 ActorShape，不遍历 57 条展示配置。

## 原始制作证据与已知工具记录

`client/Library/GameCLI/InnSystem/complete-presentation02/` 下 world-dry/apply、page-dry/apply 均 `ok:true`。原世界位置 Rest `[-19.59,35.3,-5.33]`，Wait `[-20.08,35.3,-4.33]`，收入 PeopleBubble 的 GlobalObjectId 被原始报告记录。

`metadata-evidence.jsonl` 最后 12 条为本次六范围 dry/write，issues 均为空：Home 16/16；Product 7/7；Material 7/7；Diner 3/3；Hero 7/7；Inn 40/40；合计 80/80。

布局采用 `build_rules.py --asset UIInn` 窄生成，其他 31 项规则保持；正式队列 `inn-dry-run`/`inn-apply` 仅处理 UIInn 与现 Home 标记。`complete-presentation02/inn-apply.json` 记录 Home 1 rect/0 safe，Inn 25 rect/20 safe。

保留的失败记录包括：complete-presentation01 作者误遍历 57 条展示英雄后查不到 RecruitHero，已改为任何写入前预检实际七身份，失败未保存场景；complete-presentation02/layout-console.json 记录一次作者请求写入与 Poll 读取冲突。随后布局已成功应用，final-console.json 为 0 error。以上属于开发制作记录，不把“清过 Console”作为运行功能验收。

## 验收与后续接入

R 已提出的 R01 重启位置、R02 退出所有权集合、R03 下一动作被动画阻塞均完成实现修复，须由 R 在冻结候选按影响复验。本报告不代签长屏/安全区真实射线、原动画可见性、容量与等待唤醒、自动制作并发、自然主/非主英雄付费链、deadline/旧档迁移、原档精确恢复或 Console 运行结果。

继续复用 M 的逐英雄恢复接口与 HomeVillage Snapshot/Commit；Explore 读取唯一行动力，实际路线只发布当前附件拥有的到达事件。新增食材/食物通过配置接口和正式导表进入现完整列表；不在 UI 增加钱包、库存或恢复时钟。六档高等级修正、自动补至10及非主恢复取整是已批准本地规则，不冒称原服算法。未来地区内容的夹具验证和自然取得必须在 R 报告中区分。本次不启动探索或任何下一系统。
