# MW-077 第二轮独立复核

独立复核人 Codex /root/quality。candidate02.json 共 11832 文件，SHA256 为 fa8448f4fbc57d5d2e348f14a4a657bd7400c4af3b3b6af688a04d6858ebd499，与 handoff.json 一致。只读复核统一批输出，未重跑、未操作 Unity 或存档。

**规范、静态架构和原生资源分项通过。Q01 关闭，发现显示差异 Q02。**

1. 与 candidate01 逐项比对，client/Assets 有 9 处文件变化。运行时代码限于 UIBlacksmithConfirm，制作脚本为 MiniwowForgeCatalogSetup、MiniwowForgeDealSetup、MiniwowMarketSetup。预制体为 UIBlacksmith、UIBlacksmithConfirm、UIBlacksmithMaterial、UIShop、UIShopListing。业务实体、战斗输入和任务持久化文件未变。
2. standards/exit.json 和 resources/exit.json 均为 0。standards/raw 中 code.json 374 文件、65741 行、7792/7792 成员注释，editor.json 9 文件、4709 行、192/192 成员注释。11 加 5 项人工复核记录与第一轮逐项相同，沿用第一轮判断。复查有变更的 MiniwowMarketSetup 第 545 行，无模板时返回已初始化的 ScrollRect。architecture.json 374 文件、14 系统，naming.json 对应 4839 项，两者 issues 为空。resources/raw/native.json 报 changed 514、named 11263、images 511，issues 为空。
3. DELIVERY.md 第 13 行现指向 UIDecomposeView，与原类第 49、97 行过滤已预约或锁定装备和提交分解一致。Q01 已关闭。
4. UIBlacksmithMaterial 的 Amount 已开启富文本，库存颜色和斜线位置符合原 UIForgeView 第 122–123 行。原入口用 UIUtils.FormatNum 格式化两端，见 UIUtils.cs 第 205–239 行和 research/language.json 的 Res_wan、Res_yi、Res_zhao。当前 UIBlacksmithConfirm.cs 第 103 行直接拼入两个 long。由代码推导，库存 12345、需求 10 时原文 1.2万/10，本地 12345/10。Q02 退回开发，需按原规则处理万、亿、兆门槛并保留一位向下截取的小数。库存和扣料计算仍使用原值。

本签署仅覆盖上述分项，保留显示差异 Q02。
