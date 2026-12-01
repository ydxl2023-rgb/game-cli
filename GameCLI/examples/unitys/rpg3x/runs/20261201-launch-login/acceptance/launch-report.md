# Launch 独立验收

日期：2026-12-01。验收 agent：/root/acceptance，未参与实现。
结论：限定本地运行接口与启动最终状态 passed；完整模板保真验收 incomplete，无已确认产品缺陷。不能标为全部验收通过。

## 范围与版本

目标 client；Studio p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9 / Unity f07967e6-d02e-446b-a1da-374ec97b101c，绑定 verified；Studio revision 3，SvStart v7 / T1T2Start0。基线 SHA256 见 prefab-launch.json。实际源码覆盖 XLauncher、XApp、GamePlugin；资源覆盖 Launch.prefab、启动场景、序列化入口引用、动画及真实运行控件。开始/结束 329 文件哈希完全一致，见 delivery-*-hashes.json 与 cleanup-and-hash.json。

## 用例与证据

| 项目 | 判定 | 实际结果及证据 |
| --- | --- | --- |
| 真实入口引用 | passed | XApp.launcher 指向当前 Launch；根 anchors [0,0]—[1,1]，diagnostics-before.json |
| 加载进度接口 | passed | 0/.375/1/-0.5/1.5/NaN → 0/38/100/0/100/0%，launch-progress.jsonl；真实文字与水平fill/handle均核对，垂直布局未变 |
| 更新进度接口 | passed | 同上六种输入；ShowUpdate面板切换正确。仅模拟调用方进度，不代表真实下载 |
| 显隐接口 | passed | Hide、Show、ShowBackground 状态符合契约，背景模式两个前景面板关闭，launch-visibility.jsonl |
| 本地启动最终交接 | passed | 实际 Play 后 Login 唯一实例出现、无双层加载或射线遮挡，initial-state.json、login.png |
| 真实启动中间阶段 | incomplete | 未捕获启动中间帧，接口测试不能替代启动时序；本次本地配置同步加载，无真实下载服务，不人为延时 |
| 动画播放 | passed | 实际 Animator normalizedTime 连续推进，diagnostics-before/after-active/final.json |
| 全量动画曲线与模板保真 | incomplete | 通用检查不支持全部动画、字体、资源身份与设计属性，未把播放证据扩大为逐曲线等价 |
| 编译及Console | passed | final-compile.json，final-console.json：0 errors |
| Entity/Widget自动绑定 | not-applicable | Launch是普通组件，无业务实体/Widget；工具0字段passed不证明引用正确，引用已专项检查 |

## 原始自动检查与边界

prefab-launch.json 原始 status=incomplete，differences=[]，bindings=passed（0 Widget / 0字段）。34条 unverified：animation-evidence 1、font-contract 3、resource-hash 7、script-binding 1、unity-export 16、unsupported-design 6。保留原始状态，不以专项检查篡改。XLauncher/XApp 不在 verify code 系统目录覆盖范围，采用源码人工审查；architecture.json 自动 passed。

无真实认证、网络下载、Player构建/发布测试；这些不属于本次本地集成范围。完整模板身份/曲线比对仍未覆盖。无缺陷返工项；缺口如要获得严格整体 passed，需后续补证。原始命令中首次 Launch 参数类型不匹配属于验收探针调用问题，后续使用字符串参数完成全部输入，不是产品故障。

## 清理

已退出 Play，final-state.json isPlaying=false。临时探针与meta均删除，仅保留 Rpg3xAcceptanceProbe.cs.txt 供审计。没有保存运行时场景修改；329份冻结文件未变化。Editor控制权交回实现 agent。
