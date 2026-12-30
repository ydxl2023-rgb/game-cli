# R1 退回修复与复验

R1 候选于 19:37:16 冻结，19:44:28 双单未过，未签收。原始视频与账本未变，R1 哈希变化文件原件按文件名留在 reviews/product-R1 和 reviews/frozen-R1。R1 主审、审片及审计报告见同目录 ACCEPTANCE-R1、MEDIA-R1、reviews/audit-R1。首次自测的记录仍见 DELIVERY.md。以下为补测。

- 竞技场制作器 MiniwowArenaSetup.Card 按 Draw 已登记的原 HeroMainCom.n39 节点取 alpha。一次性脚本 terminal/ArenaShadeRun.cs 由 Unity Editor 空闲时保存并回读原生 UIArenaHero，临时脚本与 meta 已移出工程。shade.txt 核依赖 22 项无变化，预制单行色值 1→0.5。竞技攻防共用模板，塔、秘境、战役实例原有同值覆盖不变。未改运行代码、绑定、资源或打包关系。verify-R2.log 通过，沿用原五组运行时条件检查。主版本前滚使用 .NET 10。
- 以 R1.json 已冻结的 190628-f44c4090 和 190519-b2630f99 各自 ledger-01-before.json 原样隔离，见 shade.json、guided.json。分别重新启动，两个分支与 R1 分开统计。194613-0aabd66a 登录，194633-7a643136 取消无扣无计。194646-2dbfa782 清空、切职业、点 135，10.8 秒选中，13 秒取消，15.5 秒复选，卡面可辨、勾随选中；准备与切换进度仍 1，arena:9 实败 18 动作后 1→2，70042×20、190003×4。194751-d5ce6ccf 登录，194807-2883bb2d 从任务跳转，五次连续选人及确认共十步指引，arena:8 实胜 27 动作后 0→1，70042×30、190003×6。两支均有退出及确认，奖励收据未增。共 73 段、398 请求、272 账本，新增的 5 段见索引末尾。安全区分别以 R1 审片中已打开的章节页及主城为准。
- 修复 mw080/check_business.py 对 113→114→0 双端断言，六组直接复跑见 audit/recheck-R2.txt，递归快照 audit/revised，80 前置仅待 053。签收工具 sign.mjs 改为深比完整历史证据和追加列表，057 锁内再核全部前置和最新审计。第二次恢复使用 stopped-R2.json，进程 16920，无隔离变量，未进 Play。原生会话两项恢复后完整命名空间无差异，双镜像与 SQLite 校验一致。
