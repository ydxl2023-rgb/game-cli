# candidate04 圣所入口退回

R，2026-12-10。manifest SHA `6edcb2a1ad6e3ada7d46a4c52f17967745d3b7ddf844fdd55f159599bd090e6a`。与candidate02的7789个client/源Excel文件逐字相同；34政策文本按明确逻辑映射冻结。没有修改产品。

## D02 / P1：圣所主页内容落在视口右上之外

真实玩家沿原导航到60005，点击实际Entry.RepairClick后UIGraveyard成功打开；1080×1920视口内仅右上部分列表与Close可见，标题、建造和Info控件不在视口。真实window MP4的世界HUD和移动此前均完整可见，能排除统一录屏裁剪偏移。

原始run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261210-142649-party-explore-early`，明确window后端。004闭段manifest保完整MP4/PTS/哈希，无JPG替换；实际显示采集390×662，不冒称原生1080像素。独立辅助`visual-r04`校核945帧与PTS并scan→inspect，从约7.4秒到末尾39.38秒持续重现。

同帧实际Page/最上层射线几何来自原始unity.jsonl（UIGraveyard Page，共61份）：

| 控件 | 1080×1920实际坐标 | 原生状态 |
| --- | --- | --- |
| Title | y2436..2509.5 | active，超视口 |
| Repair | 中心1467.9,2479.2 | active/interactable；无top hit |
| Info | 中心1530,2343.75 | active/interactable；无top hit |
| Close | 中心606.75,1086 | active且ownsTopRaycast=true |

`natural-arrival-60005.png`、实际原生入口指针007、失败状态、完整世界trace及录像均保留；未建造、未扣1100。开发须核SourceCanvas/页面根/零尺寸Widget父的实际坐标机制，保持原布局比例和身份。修后重新实际打开/建造/Info/升级及两端尺寸、动态列表和生命周期；R不修产品。

## T03：验收脚本用了VM字段名寻找原生按钮

独立脚本等待UIGraveyard/RepairClick，实际GameObject名为Repair；Info/Close同样不带Click。此等待超时是工具错误，不能借它单独判产品点击失败。R已根据实际Page和原生作者绑定纠正自有脚本，未改产品或绕过最上层射线。D02另由真实窗口录像及上述几何确证，纠正名字也无法让屏外Repair成为合法点击目标。

外部observer另备PageRoots只读诊断，可捕获原生Root/SourceCanvas/Panel/祖先Rect的尺寸、锚点、pivot、位置/旋转/尺度和screen corners；工具已编译，尚未对这个候选运行，不把它写成已有证据。没有为已确证D02再跑完整业务。

## 恢复与未签范围

本轮正常finally：native7逐值exact，activeBackup=false，Stopped/unpaused/无转换；候选8074及22个Python执行源前后零漂移。独立typed3/双副本复核另留preparation审计。唯一恢复源20261210-025628Z，canonical `d178954ffc8a07005ee1f177930c5b2886963179f27dfebc243eab754252e83c`。

圣所建造/普通10秒/81加速/真实死亡复活/Grv规则组均尚未执行，不给通过。地区2选择亦尚未触发。本轮不改变已有效candidate02自然用餐核心和六组脱离规则的精确实现字节证据，完整61项及三签仍未完成。
