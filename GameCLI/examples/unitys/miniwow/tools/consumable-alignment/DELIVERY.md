# 旅店与医院物品对齐增量交付

2026-12-10。已按原作规则修正两页面的成品/原料对齐，独立增量验收10/10通过，覆盖30个真实布局/尺寸用例，无本轮开放缺陷。

[最终独立报告](acceptance/FINAL-ACCEPTANCE-R.md) · [独立媒体签署](acceptance/media-r2/FINAL-UI-SIGNOFF-R2.md) · [矩阵](acceptance/MATRIX-R.json) · [53项证据索引](acceptance/EVIDENCE-INDEX-R.json)。

## 实际行为与改动

- 不足一排时整排水平居中，适用于单项及任意可容纳的多项。
- 成品垂直顶部、间距7.5；原料可容纳时垂直居中、间距15，超高时保持顶部。对应原始间距5/10乘当前1.5画布单位。
- 六成品超宽时从左端开始，实际横拖到末项、制作和库存刷新后保持滚动位置。六原料总宽1047仍小于1060可见区，继续居中，不按数量硬切左对齐。

复用原生双HorizontalLayoutGroup，让Content至少等于可见区和卡片总最小尺寸，卡片保原尺寸，移除争用尺寸的ContentSizeFitter。新工具仅在Editor制作，两旧作者以后重建也调用同一Configure；未新增自有运行时脚本、VM或数据账本。机制与原包证据见[README](README.md)和[原列表配置](ORIGINAL-LIST-RULES.json)。

只窄改两主Prefab的四个列表，各6个Content/Viewport共有record改变、移除2个CSF/新增2个原生外布局。Inn606、Hospital480个其他record原文不变，两主GUID、模板、Metadata、Room、场景及安全区保留。Assets/Scripts、Excel与导出、图像、cell及bubble均未改。

## 候选与验证

候选`client/Library/GameCLI/ConsumableAlignment/candidate01/manifest.json`，6795文件/8规范依赖，SHA256 `cb6f7274eb329e6ff7f31c62745d3c981e27d0e0af13095dab92d206be8f4dc4`。最终独立报告SHA256 `43dac918a34d202f7e21def989a36c01d99dbdeee0cf6e64d0af53fd331c89a0`。

两系统1/2/6项均实际验证1920full/safe→2400full/safe→1920full、中心/固定卡尺寸/间距和真实点击。医院双材料从当前居中源同时起飞，活动中关闭后7旧引用VM为空、订阅/句柄0，4秒后无二次产出；缺料泡和live safe clamp/关闭通过。实际媒体由R2独立scan/inspect。

共4个有效实跑和3个前置/观察工具无效轮次，均保留原件。自然用餐消耗导致Empty、观察时飞料已自然结束等不冒签后续不可见pointer或活动关闭；最终以真实稳定库存和轻量观察补齐。等级11/51是UI边界输入，未来药材77002×1明确声明；成品均真实制作，无赠币/赠成品或修改行动力/时钟。

编译和Console0、全项目代码/架构检查通过。首次并发检查占用共享CodeVerify构建文件属工具失败，串行重试通过。新增helper及医院作者额外规范0error；旅店作者原8error/1review与before逐项相同，详见独立代码报告，不冒签旧作者全规范0error。

## 最新原档与范围

测试前新保护`HospitalSystem/20261210-021951Z-current-user-protected/protection.json`及镜像，canonical SHA256 `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`，与昨日保护不同。全部7轮正常退出后恢复此最新保护，native7名称/类型/值、typed3和镜像字节/hash完全一致。最终Stopped、未暂停、无activeBackup。

主Agent在R归还租约后直接只读Registry、typed、三组镜像、6795+8冻结文件及实际Editor status，全部通过，未重新Play。原件`client/Library/GameCLI/ConsumableAlignment/final-root-audit.json`，SHA256 `975d668c6c19c1c65747248b86241903e6eaba5f1d866ac6fe2a3d35429395b7`。

旧旅店1920安全区卡价/币被详情背景遮盖、选择箭头位于旧264高viewport外，以及单飞料语义均保持原边界，本轮不宣称修复。历史医院/旅店完整系统签字及旧62轮不改写；其他会话探索规划保留。Player/真机未测，本次为实际Unity Editor/Game View增量验收。
