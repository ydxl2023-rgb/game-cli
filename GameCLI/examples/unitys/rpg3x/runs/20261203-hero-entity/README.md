# HeroEntity 验收（2026-12-03）

- acceptance/results.txt：独立验收 37 项断言通过，使用实际生产代码和部署配置；XEntity stub 限定为框架外业务测试。
- unity-edit.txt / unity-play.txt：真实 Unity XEntity、五个英雄配置、身份、经验升级、文件重载、快照隔离和销毁通过。探针按 GamePlugin 的 IConfigData/Excel 字段映射读取部署配置，不代表已接入游戏入口或英雄 UI。
- HeroEntityProbe.cs.txt：临时 Unity 验收源码归档，已从 Assets 移除。unity-*.json 是验收专用英雄快照，不是产品账号存档。
- unity-compile.json / unity-console.json：清理探针后的最终编译通过，Console error 0。
- code-report.json / architecture-report.json：本次两个生产文件均 0 issues。
- project-code-report.json：全项目 30 个手写文件，0 errors、7 条既有 review；project-architecture-report.json 为 0 issues。Config 生成代码排除，框架包不在该产品检查范围。规则 SHA256 已记录。
- source-sha256.csv：本轮核心旧源码只读基线。

实现与边界见 ../../migration/modules/hero-entity/README.md。没有修改配置、GamePlugin、启动流程、场景或 Battle；没有提交推送。未验收 Player/IL2CPP，未迁移账号英雄集合、背包事务、装备/天赋效果与战斗转换。
