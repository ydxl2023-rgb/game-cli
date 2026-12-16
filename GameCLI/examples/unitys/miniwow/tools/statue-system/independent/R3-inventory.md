# MW-044 / MW-045 共享 R3 库存媒体复验

2026-12-16。**本次媒体复验 3/3 通过**。[R2 的材料说明小字问题](R2-inventory.md)已修复，关闭返回和重启重入未见新的可见缺陷。只读核查，无 Unity 操作。仅覆盖这三项，不作经济、持久化或整批业务签收。

## 原始证据

- [R3 清单](../candidates/R3.json) SHA-256 为 `8725ff24cb259373ba8910f054822878f56f1e5ecbf32766c51d449ec232f00f`，360 项逐文件比对无差异。source.json 指向 statue-R2-inventory/20261216-110443-6a36d91f/checkpoints/00007.json，实算 `05e54a6cad10a57956f48a16eb89daef469db5729a32560f1efacd14b8d0aaa2` 匹配。
- 产品目录下 `client/Library/GameCLI/Continuous/statue-R3-refund/20261216-111334-ec7619bd/`。核 actions.jsonl 的实际派发及命中、recordings-000001/timeline.jsonl 和 video-index.json（SHA-256 `bd2126bfc666bf58f56e8e72286b8627ab148028ec4aa3d379694ed50dcf2213`）。clip-000001/window-video/capture.mp4 实算 `6fac2dd4d419dc6ad79a0aae079579b5a86482f69c49af8c583a6f09c50f7cb4`，原片及 video-timestamps.tsv 均匹配索引，末 PTS 36.720703 秒。
- 聚合图与同名时间索引在仓库根 .ai-debug/video-analysis/statue-R3-refund。下列为单片本地 PTS 近似取样，输入按事件顺序核对，落盘时间与画面有帧差。

## 逐项结果

1. **材料说明通过。** 11.100 奖励起显，11.644 稳定。InspectClick 命中后，event-atlas-0012300-0014200ms #03–11（12.548–13.539）气泡指向天工凿。refund-material.png 中名称、拥有数量 208 清楚，tbitem 70043 的 35 字说明完整分两行，第一行止于“继承在”，第二行止于“丢失”。字高与数量近似，无截字、叠字或溢出，符合原 CommonItemBubble.descTxt 允许换行的布局。R2 片 1 的 30.250 单行缩字未复现。
2. **关闭返回通过。** PreviewClose 命中后 #12–13（13.663–13.787）仅气泡消失，原奖励卡保留。CloseClick 后 #14–16（13.911–14.158）返回空分解页。14.646 对应 007、returns.png，已选 0/100，预计材料 0。Leave、BackClick 分别返回空背包和主城，见 timeline-atlas-01 #20–22（15.200–16.634）。无遮罩残留。
3. **重启重入通过。** timeline 的 restart-begin 约 17.378，before-domain 19.959，after-domain 26.958，restart-verified 27.050。原片可见登录及主城恢复。timeline-atlas-02 #14–18（29.000–31.689）经 OpenClick、Enter 再入，014、restored-bag.png 显示左侧两件一阶一级圣印，背包显示“暂无圣印”，未重现奖励弹层或分解选择。BackClick 可再次返城。

未按此片推断重复结算、余额正确性、其他分辨率或升品表现。此前其他状态的观察保留在原轮次报告。
