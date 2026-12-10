# candidate02 主链原过程独立复验 R2

2026-12-09，R2仅审原件/源码/媒体，未操作Unity或修改实现。候选 `candidate02/manifest.json` SHA256 `ec3b0798d6e91e381a51b5ea86ed28732165fbd74c04537eb894bcc678f13cbb` 已独立核全部6819文件零漂移；本轮独立主链目录 `client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-195103-party-hospital-main`。输入仍为原真实首招checkpoint，SHA `66f99502f2ff062a66b2252b317dbc51e010f24801cacd63c154f1e8b83d1cfe`，无声明游戏字段；这是旧合法输入续跑，不是当前候选新开场全过程。

|片段|原MW024Visual源|核帧/全部文件|派生时长|MP4 SHA256|
|---|---|---|---|---|
|修复/缺料原泡/商人/制作|51f86766d19b40589fb9d9b6d5b79601|366/369|18.72秒|7caa46b4a9e26c7126b14a9b62bbeb3dadea11fc737173efe28886b6a777c260|
|主治疗/出院/首次探索|611e9ae4836e471c8767cfdbc70e189f|536/539|26.92秒|fadad6fff3356acf12f546ac6a4576ead277721a0348eef3d48fe15929e4c0d7|
|医院领取|d82e59ec96f243f9a1a65f904c04ebed|237/240|12.04秒|649472c932d8610f6d838316f0d0c3806cd257f1017866afef9931663f91ee2e|

1148个闭合源文件独立逐SHA全部匹配，done存在。派生 `client/Library/GameCLI/HospitalSystem/media-r2/candidate02-main`，沿既有TSV VFR concat、禁B帧、仅vflip纠正D3D方向，没有裁剪或省略时间。720×1280采样对应真实1080×1920；时间精度以源TSV为准。

每片scan一张全时间轴及txt，再inspect制作6.7–7.8、治疗3–5.8、领取10–12秒；为聚合图无法读清数值的具体缺口，各取治疗4.75秒、领取10.65秒一张完整帧。每片2张聚合图，只有后两片各1完整帧；缓存 `.ai-debug/video-analysis/candidate02-main-{production,heal-explore,collection}/quick`。

可见本候选真实修复医院、进入原牧师页面、缺料打开真实花材道具泡（图/名/拥有0/描述/原来源）、来源关闭医院并真实走商人、原市场购买确认、返回制药飞料与共享条。没有依赖candidate01片段证明本候选这些动作。

主治疗页显示实际本人BodyIcon与进度，结束患者移除后返回城镇，原主英雄模型与红心`+80%`在4.75秒完整帧实际可读，医院仍显示待收50。trace同visit `aa18a68c7ded41faa306d4f967c67e5c`：主125健康20→100、本人支付50、77101药1份、recoveredHealth80、支付deadline相差4秒、Complete。影片保留后续首探索真实行走/返回及任务完成/手领过程，原HerbPicking参数4由配置/功能trace核定，未把API参数称为视频文字。

领取片实际离开/返回医院范围，10–12秒可见原多枚金币飞向玩家；10.65秒完整帧玩家挂点原金币`+50`清晰可读。独立账本玩家18750→18800、医院50→0、collections0→1、唯一收据 `5e62b620e525432298a84faa882a84bc` 金额50；真实收据重放拒绝且live不变。该候选的R2-P01实际反馈缺口已关。

本轮主链相关原过程/UI子项 **passed**。本报告未签全部医院动态；带患者/活跃双飞料正常关闭显式解绑、多人/容量、自动、各画幅/安全区、高档来源锁定等须对应后续本候选原件，不能从此单主链外推。最终功能/恢复由R专证负责，人工代码规范和完整UI动态最终签字另页。
