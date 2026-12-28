# 15 全套回归与交付

制作期在第 14 步完成修正与复核。整套动作通过后运行 `node $cli deliver --project ID`，从整套动画副本发布 delivery/character.json、character.atlas、全部 PNG 和独立 preview.html。随后 `node $cli compare 15 --project ID` 回读动作及全部有向切换，覆盖硬切、0.12 秒混合和非循环回待机。

未命中的切换按批并行检查，workers 为实际使用的检查线程数。所有组合检查状态恢复、网格与接触。换层、换件和姿势风险等混合及确定性抽样追加像素检查，严重异常全帧检查。tests[].detail 是像素采样下标，空数组表示仅基础检查。reused 统计复用的组合，依赖变化后再检查受影响组合。

检查 15/review.json、15/compare.png 和播放器。观察急停、跳起与落地、死亡后切换、工具恢复、换脸、尘土、鱼线与水波残留。seams 给出循环、同前缀相邻编号段和整段重播的首尾差，visible 为可见变化，hidden 为两端均不可见的变化。按实际播放关系核对，编号仅用于筛选。混合结束状态正确仍需看混合初段。换工具时观察附件是否先于手切换、变形件是否缩小，必要时明确建议跨装备硬切，并记录未通过的混合情况。报告的 alerts 需看实图，errors 不允许通过。修正后从 13 重新编译和对照。实际看过本版后用 `node $cli compare 15 --project ID --status approved --notes '实际观察结论'` 或 rejected 记录结论。交付链接同时包含 animation/compare.html。

逐项区分造型差异、参考原有问题与新增缺陷。即使状态恢复零错误，目标使用方式下仍有可见错配或不连续也应记录 rejected，说明失败的动作、时间和可用范围。硬切或分段播放建议仅覆盖已验证的使用方式，不代表其他方式已通过。
