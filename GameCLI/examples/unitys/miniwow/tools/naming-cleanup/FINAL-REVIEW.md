# 剩余命名整理最终审查

结论：本轮命名与职责整理通过。唯一实现者为 home_migration 子Agent，主会话只进行最终审查、证据核验与签署。本次未提交或推送 Git。

## 候选与范围

- 基线：a23204ff99799285f8f2d7fff0190585dea3831e。
- FINAL-CANDIDATE.json SHA256：684273eb9201e7a313a5ed53efddbd2712c64b6189a65274947ab9806af11f9d。主会话重新核对其中 100 个正式现存或删除路径，全部匹配；此审查文档不属于运行候选。
- 医院页面、VM、预制统一为 UIHospital/VMHospital，5 个请求统一 ReqHospital；Repair 请求归属医院。24 个 VM 字段、绑定和 classGuid 保持，预制正文仅根名称和 Metadata.className 改变。
- 9 个 Home/Explore partial 文件改为“所属类.职责.cs”；全部 27 个相关 partial 文件已核对。九份迁移文件的正文在换行归一后相等。
- 原 HomeFacilityEvents 的 14 个声明按职责落入 5 个文件：会话 3、设施 2、导航 3、集结 3、医院 3。主会话独立逐一比较声明 token，事件名称、载荷均相等。
- 12 项原生源码或资源改名的原 GUID 全部保留。空 Scripts/Systems/Town 与无有效调用方的旧 home-runtime 作者迁移入口清理；实际 Data/Scenes/Town 资源保留。
- 共享 BuildingService 已在基线中完成，本轮无须重复改名。生成配置 Config.HomeHospitalSetting、存档字段及既有业务契约保留。

## 退修与规范

初次实现扩大替换到历史冻结快照，审查退回实现者修复。实现者记录恢复 397 项、未解决 0 项，主会话复核相关历史差异已从 Git diff 消失，并针对正式变更及当前工具核对；不将此表述为主会话独立逐项核验全部 397 项。当前执行工具适配收敛为 36 项，记录见 HISTORY-RESTORATION.json 与 TOOL-EDITS.json。

实现者的 SOURCE-EQUIVALENCE.json 记录 266 份原 Scripts 正文在批准更名、请求搬移下等价；主会话独立检查关键正文、全部 14 个事件声明、12 项 GUID 及变更文件标识符。源码漂移检查仍为 stale（559 个引用、196 项变化），未刷新基线；已结合相关实际方法、框架重载和调用方审查本轮机械迁移，不宣称完成所有参考源码审阅。

## 检查与运行证据

最终有效代码检查为 final2-code.json（220 sources），架构检查为 final-architecture.json（271 sources），均通过；主会话核对两份报告所列源文件 SHA 与当前代码相等。首次并行检查器构建占用失败保留，不能作为通过证据。Unity 原生编译通过；最终只读复核 Stopped、unpaused、无待切换 Play，Console error 为 0，见 FINAL-REVIEW-STATE.json。

使用既有真实合法检查点，运行覆盖医院真实场景点击、导航、页面加载、制作、关闭和重开，以及旅店入口开关、集结 Ready 后返回及会话正常清理。医院制作药草 52→51、药品 0→1、crafts 1→2；实际 Metadata 为 VMHospital、24 字段绑定一致、missing scripts 为 0。集结三个事件各观察到一次，返回后 FightRuntime 清理，会话关闭后 Runtime 注册清空。原始 CLI、实体快照与结果由 EVIDENCE-INDEX.json 索引。

主会话按 analyze-video 技能先 scan，再阅读两段选取视频的聚合图和时间索引，与业务快照互证。医院视频覆盖进店、制作与页面开关，第二段主要覆盖集结准备与取消；旅店打开由原始早段帧与运行证据支持，不以第二段短片冒充视觉证明。逻辑分辨率 1080×1920/2400，录制输出分别为 720×1280/1600。未见需要进一步逐帧排查的疑点。

本次为命名和职责机械整理的定向回归，复用未受影响的上一轮业务验收；未重跑完整治疗、首招或长开场链，不将静态检查或定向运行扩称为所有玩法重新验收。

## 用户原档

本轮保护及镜像各有完整 native 7 项、typed 3 项，主会话独立比较备份字节、哈希及实时注册表，逐值相等；最后只读核对再次相等，无活动 MW024 备份。canonical SHA256：a653acdb0d3d6956ae4b9b879275261cb99a6e76880a0d768e8e85bb2bc9e6ca。

实现者按正常 Return、Runtime 清空、恢复、Save、Stop 顺序完成收尾。恢复后未再次 Play。全部检查产物留在 Library 或既有忽略位置，不作为正式运行源码交付。
