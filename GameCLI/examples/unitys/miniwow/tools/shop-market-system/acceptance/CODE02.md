# MW-075 第 2 轮独立规范验收

2026-12-14，review_code 独立签署。**代码、架构、配置引用和静态绑定通过**。只读检查产品，未启动 Unity。候选 candidate02.json，观察器 review02，SHA-256 为 95c013b73dc58c7da1fbbd29e685782ed46c9d1e7d3714042930a2efd7da5a40。独立逐文件复算 10837 项，差异 0。下述原件以 client/Library/GameCLI/ShopMarket 为根。

## 差异与复验

- 对比 candidate01.json 和 candidate02.json，产品改动仅 MiniwowMarketSetup.cs 和六份预制体。内存中仅把 Info 方法创建 VerticalLayoutGroup 及其三行赋值还原成原来单行创建，按 CRLF 计算 SHA-256 得 f26656273381e749e1dc1183fad642a13d3a93f55af1322ee6852d2f1daafadb，精确命中首轮生成器。改动只作用于 InfoScroll.content。核 UIMarketShop.prefab 序列化值，子项宽高控制均为 1，强制撑高为 0，垂直尺寸采用 PreferredSize。由文本首选高度驱动说明滚动内容，未改商品网格、购买、资源飞行或输入逻辑。
- UIMarketShop、UIMarketList、UIMarketOffer、UIShop、UIShopPurchase、UIShopLog 六份均按重新装配处理。比较 apply-114651.json 和 apply-115505.json 的 14 项 dry-run 和实绑，UI、VM、预制路径、字段数和目标数逐项一致，无 issues。独立解析第二轮预制，对应字段为 32、1、14、18、16、1，另有字节未变的 UIShopOffer 7 项。合计 89 个字段及 178 个目标与组件引用均能在各自文件解析。没有声称六份预制字节一致。
- client/Library/MW075/build02.json 已等待编译完成，editor-check.json 仅保留原 542 行 OX020，说明文字不需列表项，沿用首轮判断。runs/20261214-035614-837650-round2 下 032-material-console.json、059-information-console.json 错误数均为 0。终态 Console 与还档由总交接核定。

## 复用边界

运行时、其他 Editor、配置源表、导出、资源和 meta 哈希未变，复用 CODE01.md 所列运行时、架构、命名、源表、机制消费者和导出核对。生成器和绑定以上述本轮检查为准。观察器、runner.py、cases.py 为验收侧变更，功能、说明页实际可读和滚动、其他画面、时序、原档恢复均不由本签代判。
