# 旧登录 UI 横版迁移独立验收

2026-12-01；reviewer /root/acceptance，未参与产品实现。

本轮 v3 功能复验 passed；发现的两处交互缺陷均由实现者修复后重冻复验。Studio revision7 补证后，通用比较仅剩2项已定位的比较器能力限制，原始status仍为failed；不能声称整体工具验证全通过。

## 范围

以旧 UILogin.lua / UILogin.prefab 的登录 Button + 服务器 Dropdown 为依据，迁入当前 C# 框架并适配1920×1080横版。保留12条本地演示区服、选择保存、维护禁用、登录待接提示。不涉及旧BGM、真实认证、战斗或完整产品迁移。

## 结果与证据

| 检查 | 结果 | 证据 |
| --- | --- | --- |
| 旧图片来源 | passed | resource-hashes.json：5张原图与目标文件SHA256逐一相同 |
| 登录入口唯一 | passed | 关闭态只有Enter Button与Dropdown；展开时新增Blocker为UGUI关闭基础设施，不是额外产品入口 |
| 正常启动 | passed | 通过Play正常入口，域重载后仅ResumeFrames临时允许后台帧；未调用业务Startup。1920×1080、Login实例1 |
| 登录点击 | passed | Enter真实EventSystem首命中，显示登录服务待接；pid/recent始终0 |
| Dropdown展开/选择/滚动 | passed | v3-open.json、v3-scroll-raw.json、v3-select12-raw.json：真实指针和滚轮事件，末项12区可首命中并选择 |
| 维护区 | passed | 选择3区，Enter禁用，点击不产生登录结果；maintenance*.json |
| 保存重进 | passed | 3区、12区均经历退出Play再正常启动后恢复；v3-initial-persisted.json、v3-persisted12.json |
| 外部关闭 | passed | 屏幕(100,100)首命中Blocker并关闭，runtime.jsonl；淡出延迟后final-runtime.json无Toggle残留 |
| 激活/清理 | passed | 重复Active保持1实例；展开时Detive清除页面/列表/Blocker；重开恢复；同帧停用激活停用下一帧0实例，v3-off/reopen/cycle/final.json |
| 横版视觉 | passed（本次适配） | final-login.png、final-dropdown.png为原生1920×1080；Logo居中，旧背景/按钮，列表在屏幕内向上展开 |
| 编译和Console | passed | final-compile.json、final-console.json：编译完成，0 errors |
| 清理/冻结 | passed | 双方探针及meta通过AssetDatabase删除；final-state.json为Edit；cleanup-hashes.json：197份v3冻结文件无变化 |

## 缺陷及复验

1. v1 Dropdown底图和选项底图raycastTarget=false，中心无命中。实现者改为true，v2/v3真实射线展开及选择通过。
2. v2 Template向下展开越屏，滚到底12区中心y=2。实现者改为向上锚定，v3屏内展开、滚动末项真实命中通过。

start-hashes.json、v2-start-hashes.json、v3-start-hashes.json区分交付；runtime.jsonl保留原始失败。探针参数类型不匹配、Blocker中心被列表覆盖属于验收方法问题，已改正确字符串参数与外部坐标后通过。

## 自动检查边界

prefab.json（Studio revision6）原始failed、21 differences、34 unverified保留。实现者仅更新Studio至revision7，补齐可表达的实际布局/caption/背景信息，未修改Unity冻结交付；因此未重复运行功能测试。

最终 prefab-v7.json：revision7、exit1、status=failed、2 differences、35 unverified；bindings passed（1 Widget、3字段）。仅剩ServerDropdown与ItemBackground的raycastTarget期望false、实际true。已核实 integrations/codex/shared/prefab-verification.mjs:81 将期望值硬编码为 n.type==='Button'；Image节点后来装配原生Dropdown/Toggle必须启用射线。此前真实故障及修复后的指针命中复验充分证明true是正确运行要求，不能为通过工具而关闭或将设计节点伪改为Button。此两项属于比较器未表达原生交互契约的限制，无新增产品缺陷。

35项unverified仍按原始报告保留；动画、字体、自定义组件等全量等价未由本轮工具充分证明。功能补证不抹掉原始failed，也不将图片哈希和截图扩大为全部曲线或跨分辨率保真证明。
独立审查未修改业务源码/资产；修复由实现agent完成。已恢复选择1区、停止Play、移除LegacyLoginProbe和LegacyAcceptanceProbe，并交还Editor控制权。可按本轮横版登录功能复验通过交付，同时保留通用比较差异和未覆盖说明。

