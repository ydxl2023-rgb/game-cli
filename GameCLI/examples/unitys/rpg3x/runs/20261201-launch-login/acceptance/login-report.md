# Login 独立验收

日期：2026-12-01。验收 agent：/root/acceptance，未参与实现。
结论：本地登录展示、选区与生命周期功能 passed；完整模板保真验收 incomplete，无已确认产品缺陷。可交付为已验证本地集成，不能宣称真实认证或严格全项验收通过。

## 范围与版本

Studio p-5ad999ec-60a7-4ffe-865d-68eee8a5c6c9 / Unity f07967e6-d02e-446b-a1da-374ec97b101c，绑定 verified；revision3，SvLogin v11 / T1T1Login0。哈希见 prefab-login.json、delivery-start-hashes.json、delivery-end-hashes.json。329冻结文件无变化。源码覆盖 LoginSystem、LoginEntity、UI、VM、GamePlugin、事件路由及 UISystem 异步请求关闭机制；资源覆盖主页面、ServerSelect及两类Fancy cell、CommonText/Language/LoginServer生成数据与引用。

契约为12个本地演示区服、选区保留、真实认证和其他服务待接；只安装Login，不恢复Master/Home/Notice，不造登录成功。recentServer与pid始终0。

## 用例与证据

| 项目 | 判定 | 实际结果及证据 |
| --- | --- | --- |
| 激活/重复激活 | passed | 页面唯一实例；7种事件各1监听，duplicate-activate.json、diagnostics-before/after-active/final.json |
| 停用/重开 | passed | 主页与选区全部关闭，重开恢复，deactivated/reactivated/selector-deactivated.json |
| 同帧加载后停用 | passed | Detive→Active→Detive；下一帧0页面，无迟到页面，same-frame-stop-after-frame.json。即时Destroy尚未完成的2实例不能误认泄漏。覆盖已预热本地加载，不代表任意网络延迟 |
| 实体边界 | passed | 返回快照修改不影响内部数据；重复ID与负ID输入拒绝且不改状态，runtime.jsonl；源码确认StorageKey反射及ServerState约束 |
| 主按钮 | passed | 实际EventSystem射线首命中后派发pointer事件，Enter显示登录待接提示，无pid/recent或成功事件，button-clicks/states.jsonl |
| 其他可见入口 | passed | 公告显示公告待接；用户中心/注销/清理/协议/适龄/退出显示功能待接；login.png提示完整可见。Friends按本次契约隐藏 |
| NoticeCN/Notice | passed | 中心被同源AgeIconBtn局部覆盖；边缘(.1,.1)、(.1,.9)、(.9,.9)首命中对应Button并有提示，extra-runtime.jsonl；保留模板布局 |
| 选区 | passed | 推荐1/2；1—10和11—20分组；选3维护→Enter禁用；选12正常；关闭/重开；滚轮到10区并真实首命中选择，selector-*、maintenance-*、last-server-selected.json、tenth-server.json |
| VM刷新及重复刷新 | passed | 名称状态随选择更新，重复刷新不重复请求；repeated-refresh-enter.json |
| 子页与cell | passed（专项） | ServerSelect 7字段、两cell类型引用与实际列表显示/复用点击均核对；主页面自动17字段passed。子页/cell没有独立Studio根，不能冒用根调用通用比较 |
| 启动最终交接 | passed | 原生1920×1080 login.png、selector-first-group.png；无Launch前景遮挡，真实控件射线可达 |
| 动画播放 | passed | 实际normalizedTime推进；全曲线等价仍未覆盖 |
| 配置 | passed | CommonText/Language/LoginServer源/导表/运行数据对应；12条演示区服、明确待接提示、中文无替换字符 |
| 编译Console及清理 | passed | final-compile/final-console/final-state.json：0错误，Edit状态；临时探针及meta已删除，329文件哈希不变 |

## 自动检查与人工复核

code-login.json 原始 exit1：5条OX007来自分析器未把 override Bind 识别为生命周期，人工按真实UIWidget.Ref初始化后调用Bind及规范顺序复核，不改代码迁就分析器。reviewRequired两项：LoginEntity.SetServers(null)明确定义false且不改变状态；GamePlugin非激活宏分支没有作为当前Editor编译通过证据，Player未测试。保留全部原始问题。architecture.json exit0。

prefab-login.json 原始 incomplete，differences=[]，bindings passed（1 Widget / 17字段）。102条 unverified：动画1、字体13、交互9、资源身份29、脚本契约1、导出诊断45、设计属性4。实际交互与运行专项补证覆盖上述功能，不证明所有字体/资源逐项身份或全部动画曲线等价，完整保真仍 incomplete。

## 限制与交付

使用真实EventSystem首命中与pointer事件派发，不是OS鼠标驱动；没有用仅调用VM委托冒充点击。没有真实服务认证、账号成功失败载荷、认证后交接、Player构建或跨分辨率验证；这些不在本次已确认范围。真实启动仅最终状态，未记录中间帧。测试早期探针序列化及滚轮距离不足是验收方法问题，修正后复测通过，不是产品缺陷。

已恢复初始选择1，recent/pid为0。无产品缺陷需返工；保真缺口须如实随交付说明。完整证据与可复查探针源码保存在本目录，Editor控制权交回实现 agent。
