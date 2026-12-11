# early01 医院失败媒体独立复核 R2

2026-12-09，R2 独立于实现者；没有操作 Unity、修改产品、Excel 或资源。本段结论为 **失败，退开发**。只确认已发生的入口与空列表现象，不签完整医院功能或完整原过程。

## 输入与保留链

- 候选：`client/Library/GameCLI/HospitalSystem/early01/manifest.json`，SHA256 `ec0279c6b032ecfa625d24e3405bdd6d8a144f2c3d0a39fcec749e6cdba4e31a`，6793 文件；这是早期候选。
- 实跑目录：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-185839-party-hospital-early`。合法第六章输入 `337-60756-claimed-natural-preferences.json`，SHA256 `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`。本段发生在声明的非主伤员注入之前；没有本段制作或付款成功。
- 闭合原帧源：`client/Library/MW024Visual/0c458a5783cb419c9093cd4c78a38aa1`，347 帧，存在 `done`；`frames.tsv` SHA256 `05c29104b40236fcd6b823a76b5bd01a9681737787bf772b435a7262197710cf`。原采样时间 0.0128622055–40.07154 秒。
- 派生目录：`client/Library/GameCLI/HospitalSystem/media-r2/early01-ui-blocked`。复用既有 `home-structure/encode_video.py` 的 TSV 时间差 VFR concat 机制，禁用 B 帧，没有新建或修改录屏器。未校正 MP4 SHA256 `d3a72ab5da101e3c080cdf8e71b8ec621f4b478d309bb796af380bbb7277a888`，40.08 秒、720×1280。准确时间以 TSV 为准，MP4 有 JPEG demuxer 1/25 秒量化。

## 方向核对与分析方法

首次 scan 两张时间轴、inspect 5.8–9.4 秒及 35–37.5 秒，共四张聚合图。出现房间似在底部的疑点后，读取一张原帧 `00310.jpg`，并对照现有 `mandatory-restoration-native-window.png`：原 JPG 整幅垂直翻转，原生窗口方向正常。该疑点归类为捕获方向问题，撤回产品布局疑点，保留首次派生和缓存。

只在派生 `early01-ui-blocked-oriented.mp4` 应用 ffmpeg `vflip`，没有改原帧、裁切、重排、补帧或删时段。校正后重新 scan 两张时间轴，再 inspect 35–37.5 秒一张聚合图；两版合计七张聚合图、一张视频原单帧。缓存分别为仓库根 `.ai-debug/video-analysis/early01-ui-blocked/quick` 与 `early01-ui-blocked-oriented/quick`，每张均读取对应 txt 时间索引。原生窗口截图用于独立方向对照，不替代过程录像。

## 可见事实与 API 旁证

| 时间 | 视频目视 | 结论边界 |
|---|---|---|
| 0–6.237 秒 | 城镇中玩家真实移动，医院入口附近停靠 | 已有世界导航过程；不从画面推断经济状态 |
| 6.468 秒起 | 从城镇切入医院，顶部原牧师房间、柜台、医院标题和底部返回按钮可见 | 入口确实开页，房间位置与原顶部 scene 一致 |
| 7.203–40.08 秒 | 成品区显示无商品提示；原材料标题下持续空白，没有可用材料卡；牧师和房间仍有动画 | 页面不是整页冻结，制药交互入口缺失 |
| 35–37.5 秒细查 | 原材料区保持空白，无材料飞行、生产条或成品落位 | 未发生可签收的合法制药成功 |

独立查看原生窗口截图，也显示上述空原材料区。R 的 pointer 观察另报告 productId 77101 绑定单元 active/interactable，而中心 (646,331.75) 连续 frame353–603 顶层命中只有 PageBackground/PageBase，没有点击 handler；`original-hospital-run-failure.json` 保留等待该真实 raycast 超时的原 traceback。这是 API 旁证，未称为视频看到了 handler。

失败保存状态 frame612、1080×1920、safeArea 全画幅、paused=false；`saved.hospital.visits` 为空、治疗和领取收据为空、没有进行中 work；主角健康100、heroGold499922、医院待收0。历史 crafts[77101]=1、treatments=1 来自输入/迁移，不能用作本轮制药/治疗完成。恢复汇总声明 native7 精确恢复，由 R 的恢复专证签署；本报告不代签其完整恢复逐键检查。

## 退回与签字

缺陷 R2-M01：医院可见材料列表空白且合法材料单元无法真实命中，阻断制药，需修复后重跑完整主链。原失败、原帧清单、traceback 和方向校正记录均保留。

本段可确认原牧师三层场景与医院标题存在、入口切页及房间动画可见。尚未验证材料/产品多项选择、3秒材料飞行/0.5秒并发生产条、本人患者和冻结治疗条、真实付款/出院/收入金币与玩家浮字。原过程/UI动态签字：**未通过**。人工完整原作风格与代码规范签字：**待最终候选，不以静态检查替代**。
