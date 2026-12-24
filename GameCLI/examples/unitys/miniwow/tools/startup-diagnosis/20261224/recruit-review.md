# 招募表现复审修复

## 修复后进入大厅计时

2026-12-24 在同一 Unity 编辑器中使用同一进度的独立副本，每轮重新进入 Play。登录页按钮可交互后触发 EnterClick 的 onClick，计到大厅首次持续允许输入的时刻。确认稳定的 250 毫秒和进入 Play 的时间均不计入。六轮分别为 1184、1284、1249、1202、1287、1196 毫秒，平均 1234 毫秒，后五轮中位数 1249 毫秒。未清空缓存，不能推断冷启动或真机表现。

## 复审与验证

2026-12-24。两个制作入口共用 MiniwowRecruitSetup.BindRecruitActors。按配置顺序建立角色绑定，预检现有独立资源，重建时保留 prefab。没有独立表现的新角色可沿用内嵌制作后再执行提取。

沿用 development 和 Miniwow 的 XRes.LoadAsync<T> 及现有 ReturnToLogin.failed 处理。漂移检查仍 stale，未刷新基线。HomeRecruitRuntime 在已有表现就绪后才发起入场。独立复审补查派遣路线和 Waiting 来源，补齐 HomeExploreDispatchRuntime 的路线与到达检查，招募通知只接受当前招募路线。最终独立静态复核通过。

Unity 开发验证使用 client/Library/RecruitReviewFix 中的隔离副本。initial-events.jsonl 记录在未保存的加法场景中对两种角色绑定各预检一次和执行两次，56 个独立表现，62 条逻辑绑定。没有运行会保存场景及重导其他 NPC 的完整制作命令。entry-events.jsonl、dispatch-events.jsonl 和 events.jsonl 记录运行验证。测试临时替换内存中的英雄归属或派遣数据，退出作用域即恢复。覆盖加载未完成、就绪后启动、返程与召回、旧 Waiting 不误报、正常到达、注入缺失路径后返回登录并重进。预期错误见对应 expected.log。临时脚本已从 Assets 删除，实际源码保留于同一 Library 目录。

正式数据库、Home 场景和已有英雄 prefab 与 meta 的文件哈希未变化。Unity 编译和代码检查通过，最终 Console 错误为零。架构检查仍有与上轮完全相同的 11 项问题。无新构建，保留隔离副本与验证记录，未清理其他批次，释放 0 字节。D 盘余约 119 GiB。
