# 主界面数量文案配置化

日期：2026-12-09。基线：`9cb57a5a`。关闭原始代码质量审查第七项。

## 改动

UIHome.FormatAmount 通过 CommonText.Get(Config.Excel.TEXT_EXPLORE_NUMBER_WAN) 取得完整格式，再代入原数值字符串，移除硬编码中文后缀。现有 propCommonText.xlsx/CommonText 已有稳定 ID 92130157、完整源文案 `{0}万`，导出 CommonTextConfig 与 LanguageConfig 也已包含该条。因此复用既有配置，不新增重复文案、不修改或重新导出源表与生成文件。

只改这一处显示调用。保留 amount>=10000 的阈值、InvariantCulture 的 `0.#` 数字格式及较小/负数的原显示规则。复用同一文案不会引入 Explore 系统类型依赖，也不采用 ExploreNumberText 的截断和亿/兆阈值规则。

## 依据与验证

遵循 development-rules、产品 Skill 与实际 CommonText 方法。development CommonText.Get 接受格式参数，目标产品只有 Get(int)；沿用目标 UIHome 已有的 string.Format(CommonText.Get(...), value) 方式，不扩展公共帮助类。核对实际 propCommonTextById、propLanguageById 和 GamePlugin.ReadConfigFiles 的生成表装配机制。源码漂移检查仍 stale（559索引），未刷新基线。

原始证据：Miniwow `.ai-debug/amount-text-20261209/`。

|检查|结果|
|---|---|
|源表读取|UnityCLI 查询确认原始完整格式 `{0}万`，生成别名与导出语言映射相符|
|全项目代码 / Home代码 / 架构|均通过，226 / 44 / 277份来源；最终报告 sources 哈希与当前源码匹配|
|Unity 原生编译|完成，isCompiling=false|
|Play Mode 实际格式化|通过原生配置加载和实际 UIHome.FormatAmount 检查8个值：-10000、0、9999、10000、12345、19999、100000、100000000；结果分别为 -10000、0、9999、1万、1.2万、2万、10万、10000万|
|Console / 差异|Console error总数0；git diff --check通过|

只进入登录配置就绪阶段，没有进入玩家主城或注入存档。运行结束已停止 Play Mode；本次是格式化及配置读取的局部验证，没有重新进行整页视觉或完整业务验收。没有新增测试框架、持久化状态、缓存或运行时探针。
