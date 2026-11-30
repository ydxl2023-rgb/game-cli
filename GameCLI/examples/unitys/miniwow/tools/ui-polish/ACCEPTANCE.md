# UI 修复验收记录

日期：2026-11-27。环境：Miniwow Unity Editor，1080×1920，原生 UnityCLI；未提交、未推送。

## 本次结果

|检查|实际结果|证据|
|---|---|---|
|业务源码规范|92 文件，0 error；7 项已有人工 review 提示，未宣称为 0 issue|`code-report.json`|
|新增编辑器工具规范|MiniwowUiPolishSetup/Probe，0 error|`editor-code-report.json`|
|架构规则|129 文件、11 系统，0 issue；源码符号检查，不替代运行测试|`architecture-report.json`|
|原始九宫格|54 张资源导入边距逐项一致|`border-report.json`、`verify-borders.py`|
|资源引用|13 份布局的 usedBy 节点和导入路径均存在|`manifest-report.json`|
|语言与配置|8 项语言源表更新，经正式 e2cs 导出；配置往返和引用校验通过|`languages.json`；现有各配置目录导表报告|
|最终运行|Console error 0|`console-report.json`|
|原存档恢复|退出 Home 后恢复，全部原始键逐项比较为 True|`save-restore-report.json`|

代码 CLI 的联网入口被自动审批拒绝，因为它会连接配置中的 SSH 地址。本轮使用同一 CodeVerify.dll 本地检查器及同一 oathx-code/9 规则执行，未绕过审批发送代码。Unity 序列化 prefab 中的空 YAML 字段存在工具生成的行尾空白，未为消除此格式提示手写 YAML；业务源码、编辑器源码与工具的 git diff --check 通过。

## 真实交互

- 登录按钮进入 Home，完整右侧原图入口正常；移除额外 DEMO 文本和重复覆盖文字。
- 交易行点击真实商品 6006 打开购买；滑块点击 0.5 对应数量 50；重置、+10、取消均通过真实 GraphicRaycaster 检查。截图显示总价 500（测试状态中的真实价格计算）。未通过修改 VM 伪造数量。
- 医院通过场景牧师入口和导航进入；制作药剂、选择产品、打开/关闭说明通过。测试原料 51→50、成品 0→1。升级位置显示配置中的 280，下一等级加价提示 +3%。原存档最终恢复。
- 旅店制作食物、产品详情、说明开关通过；测试鱼 50→49、食物 0→1。已取消制作后常驻的自创“食物制作完成”文本，制作中使用原进度条。
- 铁匠首次冷启动打开配方 110001，3 张材料卡均加载真实 sprite：material_76001、material_76002、big_gold；宽度 181.5，默认方正字体。数量 1→6 后需求由 12/5/67 变为 72/30/402，卡片数量仍为 3。关闭重开保持 3 张，最大按钮在独立测试夹具中得到 10。
- 首关 StageClick 可打开关卡列表；首区域 12 个名称来自原配置，显示锁和选中状态。未宣称后续关卡或战斗已运行。
- 招募逐字与跳过代码经独立生命周期复核；Unref 和 Deactive 均停止逐字表现。当前未重新完整回放所有招募分支，不能将静态复核写成全分支运行验收。

## 修复过程中发现并消除的回归

1. 铁匠材料列表初版根锚点为整页 Stretch，造成跨屏；已固定子预制与 content 尺寸、使用真实 LayoutGroup 和裁切。
2. 材料列表初版每次刷新 Clear/Add，旧 Image 销毁后异步 SyncSprite 仍回调，产生 MissingReferenceException 和首次图标为空。现在保留已有 VM，仅更新数量和图标；冷启动、改数量及关闭重开复测均通过，最终 Console 0 error。
3. Slider.fillRect 放在整条 Slider 下，原生 Slider 更新会拉伸到整个控件高度。现在填充区是独立窄父节点，handle 不叠加父高度。
4. 重新 UGUI 导入清除了新增图的边距，而旧重建器只恢复旧清单。Shop/Hospital/Inn/Blacksmith 已按完整原始路径清单恢复，新增 54 图逐项校验。
5. 已绑定 Spine 的页面含重复 Renderer0 名称。Consumable 绑定现在仅从正式布局名称中解析 authored 节点，不将 Spine 内部渲染节点放入业务节点字典。

## 截图与原始日志

以下在 `client/Library/OpeningQA/`，属于本机验收证据，不提交 Unity 临时目录：

- `ui-polish-home-final.png`
- `ui-polish-purchase-final.png`（最终 15:55:33；旧 15:51/15:54 图不作为通过依据）
- `ui-polish-hospital-product-final.png`（最终字号与染色）
- `ui-polish-hospital-help-final.png`
- `ui-polish-inn-product-final.png`（最终字号、制作完成无额外常驻文本）
- `ui-polish-inn-help-final.png`
- `ui-polish-forge-catalog-final.png`
- `ui-polish-forge-confirm-final.png`（材料实例复用及滑条修复后）
- `ui-polish-battle.png`
- `ui-polish-evidence.jsonl`（包含失败探测和修复后的复测，不删除失败历史）

独立只读复核已检查最终铁匠、医院、旅店和购买截图；购买最终标题、数量、快捷按钮和总价完整可读，切片与材料卡已无本轮发现的拉伸/错位。

## 未满足的完整还原范围

本轮不是“全产品 UI 100% 一致”验收。铁匠推荐英雄、完整交易/拆解/扩容页，多英雄队列，高等级和运营活动状态、完整探索地图等仍存在原作差异。见 [README.md](README.md) 的范围清单。当前等级、金币、商品和任务状态与参考截图不同，属于真实配置/存档差异，不应改成截图中的固定数字。
