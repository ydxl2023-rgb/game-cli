# MW-066 显式死亡子依赖：灵魂圣所60005

此文为候选冻结前的开发子交付记录；最终签收状态以[探索交付页](../DELIVERY.md)及其 R 同候选报告为准。此文不改变MW-066任务状态，不把开发原生/Metadata/Console证据写成独立运行通过。

## 产物与边界

- `client/Assets/Scripts/Systems/Graveyard`：GraveyardSave/Entity/System、五类原UI/私有VM、世界点/行为泡、按实际HP投影的Ghost和精确原Normal shader。
- `Home/HomeGraveyardRuntime.cs`：现有ActorEntity实际到达、原五个RebirthPoints、原出场偏移与路线归属。
- `Home/HomeVillageEntity.Graveyard.cs`：唯一村庄Snapshot/Commit事务桥接；不单独写PlayerPrefs。
- `client/Assets/Editor/MiniwowGraveyardSetup.cs`：仅原生AssetDatabase/PrefabUtility/SerializedObject作者；不包含Play控制、业务存档注入或手写meta/YAML。
- 本目录：同版静态资源恢复、原FUI/属性/图像制作输入、原compiled shader、方法/配置映射与当前开发证据。

共享的HomeVillageSave.graveyard、实际HP迁移/消费者仲裁、FunctionSystem10013、Home场景与相机转发、配置Excel/生成物由主集成维护。独立系统不引用别的具体System；输入/结果用现IEvent和Runtime桥接。主英雄与非主英雄0HP都进入同一真实恢复机制；0HP不会由医院或旅店变成活人。

## 可复现来源制作

从产品根目录执行以下Python脚本只准备来源证据和图像，不写Unity资产：

```text
python tools/explore-system/graveyard/recover_sources.py
python tools/explore-system/graveyard/collect_sources.py
python tools/explore-system/graveyard/prepare_art.py
python tools/explore-system/graveyard/extract_ghost.py
```

现有输入都已准备。Graveyard包按同版manifest真实静态包名定位，恢复脚本沿用既有MD5/CRC/size校验；原始下载在忽略的recovery下隔离。`ui-source.json`包括68张精确图/scale9/offset、实际组件和GLabel/GButton实例属性。Ghost原Normal程序2634bytes的SHA为`2ca6c2b35e0ea357cf7485bc05b4d93fe4644c008c2ccd710743c83fc12c65e5`，可由`source-ghost/index.json`追到源Shader和Material。

## 集成独占Editor原生顺序

运行前核当前产品身份文件、Editor stopped、无编译/更新/Play。全部Editor操作只能主集成执行；先完成最新用户存档的native/typed双保护，拒绝使用旧回滚覆盖新资产。作者不处理玩家档案。

队列路径（相对Unity项目）：`Library/GameCLI/ExploreSystem/graveyard-setup.request.json`。每次写一个请求并等其完整result，scope不能并发；示例：

```json
{"scope":"world","dryRun":true,"resultPath":"Library/GameCLI/ExploreSystem/graveyard-world-planNN.json"}
```

1. 正式配置增量由既有Excel CLI导出并编译，确保60005十级、GoldID70001/SpeedUpCost81/MoveSpeedTimes1和CommonText全部存在。
2. `world,true` →核真实GraveyardPoint/5RebirthPoints/collider/相机handle.parent/7英雄renderer/GUID；再`world,false`写原生序列化引用。
3. `prefabs,true` → `prefabs,false`。此scope包含Entry/Main/Hero/Upgrade/Info，不需另跑entry。只缺失的Sprite执行导入；已有原Sprite不重设导入器。
4. 先给`UIGraveyardHero/VMGraveyardHero`生成Metadata，再给主界面及其余页面。每项先dry-run再正式应用；随后`--validate-existing`核真实serialized references。
5. Compile/Console；全部通过后冻结精确manifest，独立R方可开始真实输入行为验收。任何后续源码/资产修改都产生新候选与对应证据，不能沿用旧通过。

正式Metadata命令模板：

```text
widget-metadata UIGraveyardHero --vm VMGraveyardHero --prefab Assets/Data/Widgets/Graveyard/UIGraveyardHero.prefab --dry-run
widget-metadata UIGraveyardHero --vm VMGraveyardHero --prefab Assets/Data/Widgets/Graveyard/UIGraveyardHero.prefab
widget-metadata UIGraveyardHero --vm VMGraveyardHero --prefab Assets/Data/Widgets/Graveyard/UIGraveyardHero.prefab --validate-existing
```

其余精确UI/VM对：`UIGraveyard/VMGraveyard`、`UIGraveyardEntry/VMGraveyardEntry`、`UIGraveyardUpgrade/VMGraveyardOverlay`、`UIGraveyardInfo/VMGraveyardInfo`。升级页不能按类名猜VMGraveyardUpgrade。作者不手写Metadata，根和原型均由正式工具处理。

## 业务转换与提交

|触发|纯业务条件与实际结果|失败、重复和关闭|
|---|---|---|
|真实0HP且在Home|GoingToGraveyard持久意图，未建成也不偷开计时|未领60101/未建成可等待，无实际变化时NeedsUpdate不clone全村庄|
|原Actor走到真实最后导航角|校验当前runtime附件、hero/visit/phase及arrived，提交Waiting|失败/过期/旧runtime消息不推进；无原点不假定到达|
|实际空位|队列顺序入Reviving，冻结start/end/recoveryPercent|只本级10..19容量；产品固定编队不冒充原临时Group例外|
|deadline到期|同Snapshot/Commit写实际满HP、Leaving、completedTicks和永久receipt|不扣金币，关页/重启不改deadline；完成receipt重复不再恢复或扣费|
|真实加速按钮|当前原visit+Reviving+未截止+玩家金币≥81，同事务扣70001×81、满实际HP、receipt、Leaving|不足不改币/HP；陈旧或重复不扣；截止已到按免费完成；本人金币/钻石不付此费|
|真实出场|原GraveyardPoint+原入口偏移、移除泡，认证该visit到达后Complete|Leaving期间仍阻其它行动，Complete后现Home仲裁重新选行动|
|普通返回/说明关闭|解除动态row/捕获Texture，主页面关闭恢复相机/输入/主控|普通关页不取消复活；说明关闭不关闭底页|
|系统卸载/场景关闭|停clock、清私有材质/泡/旧路线、Runtime attachment gate关闭|持久visit/deadline/receipt保留；下一帧不会重建卸载资源；重装后才重建|

## 开发证据与尚需独立验证

主集成已保留`Library/GameCLI/ExploreSystem/graveyard-world-native03.json`：原scene GUID `e16c68617223c404ca3f8004f6872337`、真实5子点、7个hero/actor/renderer引用。五页Metadata validate01均无missing reference；compile-development10/console-development10显示该轮真实编译结束、Console无error。此后标题/费用原控制器色修正必须以prefabs02及新Metadata/compile证据替换对应旧候选。

开发失败原件不删除：entry-native01语言标量错误；early01实例ID4查配置错误；console-development09七个Mono构造期native block错误；code-development04成员顺序失败；Upgrade首次误猜VM的Metadata失败。修复说明见[MECHANISMS.md](MECHANISMS.md)。

R还必须在最终候选核：自然合法主/非主死亡与原点移动/灰色ghost/原泡；真实建造升级至10与原费用/条件/容量；10秒免费和81加速（不足/重复/临界截止）；关页/卸载/重启同deadline和receipt；主/非主0HP不能医院复活；Leaving行动仲裁；全部widget/路线/临时材质/截图Texture归零；1080×1920及非同宽比例安全区、上下端点与中间列表滚动、相机/输入/主UI还原。容量大于自然阵容的验证可用明示夹具，不能伪称自然解锁。

原60005无InitialModelPath/十级ModelPath，且Model原无Renderer；原SwitchModel对空路径不加载模型。保持真实源空模型和既有地形，验建造通过实际level/金币/入口/容量，不凭空造墓地外观。
