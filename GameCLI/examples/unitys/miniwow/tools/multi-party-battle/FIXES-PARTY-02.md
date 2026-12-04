# 候选02修复与定向复验

5/5项完成集成；以下M记录不等于R签收。R已取得候选02独占权并开始从原60321字节重新执行最终自然I01。

|项|实际变更|M验证|R状态|
|---|---|---|---|
|D063-UI01|只给原Heroes列表增加继承Relayout的尺寸消费者，原生替换组件及两Metadata引用；Scroller/模板/分数尺寸不变|2400→1920及2160/2340循环后真实139中心射线入驻通过|待候选02多尺寸/两行/安全区复验|
|D-INTEGRATION-02|源表补83008/76002/81005显示定义，原生刷新现有奖励数组；仅新导入81005原图，其余精确复用|四项实际任务奖励配置/Sprite/GUID绑定齐全；10010完整队列与Console0通过|60329真实队列及清理待最终自然复验|
|用户批准10010|配置ConstructionTaskID；真实合法修复或旧已修复入口派发并观察实际Lv1，现HUD手领原双奖，原收据去重|真实1100修复→Completed→手领碎片10/会长经验100→关开/完整重启不重复通过|未开放/失败/旧档/收据边界及最终自然待验|
|D060-UI02|仅三RouteDetail局部替为原heroInfoCom结构，15成员绑定，姓名/BodyIcon/等级/队长/本人HP；移除聚合血量消费，保留world bar|原生15项/12资源身份通过；实际两人HUD可见，完整101002/双奖/回城重启Console0|个人HP动态/死亡/尺寸/结构由R独立复验|
|D060-CONFIG01|配置工具将bool按真实e2cs契约写1/0，正式源表重写、导表；不改Exporter或生成文件|整propFight87个bool源格/正式bytes一致；M按修后配置重新实际101002胜利|全部技能/HitAtFeet/Boss/胜败/倍速及最终自然须重验，不复用旧错误规则战斗|

## 冻结与原始证据

- `client/Library/GameCLI/MultiPartyBattle/s5-party-candidate-02/manifest.json`：6091文件，SHA256 `c58c2e86d72a57e1deb53449d7728d0a7c5d746e31fca4312723ae4ccc544aa3`。
- `party01-to-party02.json`：新增31、变更25、删除0；资源/Shader未变部分只能按此差异复用。
- `development/20261204-172934-party/result.json`：尺寸与真实10010定向业务通过，使用声明的设施系统边界，不冒称最终自然入口。
- `development/20261204-174802-party/result.json`：修后实际多人101002完整胜利、两项首通、回城及完整重启通过；地图使用系统边界。
- 两运行的业务/停止Console0、S0用户原档恢复，SHA256 `4da8d0d36b789cd7faca4b27b40f45179880845c7113bce8d9e42f5245af2096`。
- `code-s5-joint-02.json`、`architecture-s5-joint-02.json`通过，保留静态覆盖限制。

## 原生制作错误与窄修复

HUD首次原生制作30条MissingComponentException原样保留于Library的`member-hud-initial-native-errors.json`，并非编译通过就UI通过。实际UGUI Graphic只声明RectTransform，Image另声明CanvasRenderer；自定义BattleMemberMask补同等依赖。`native-member-mask-preview/repair.json`精确检查15个本批mask并原生保存依赖，未重建15HUD或重导资源；后续新Play及完整退出Console0。已记录制作阶段错误只在新业务开始前按已知原堆栈分类保存/清理，不吞新业务错误。详见B的MASK-RENDERER-NATIVE-DEFECT-v2.md。

首轮导表被历史医院物品清单的严格行数检查拦住，未安装该轮输出；M保留原manifest和hash，仅追加三项已核原物品及ConstructionTaskID到各自验证清单，既有行不变，原验证规则不放宽。随后正式完整导表通过。空的81005描述按原NoEffect/空描述保留为空文本，不编造说明。M未修改用户的三份UI经验文档；检测到16:25的并行修订后重新阅读并保留最新内容，另列文档基线，不误报原哈希仍相同。

## 必要产品差异

10010的本地派发时机经用户单独批准，未声称原服务器时机一致；原完整奖励保存在既有库存，81005不转为未知会长成长/QuestValue。HUD士气无本批权威输入，原节点保留且隐藏，不填假满条；5人drawer等比fit仅未来几何兼容，当前真实总容量4、同路最多2。没有实施058、整套委托或父章节。
