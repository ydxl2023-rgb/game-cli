# ItemEntity 类型化成员修正（2026-12-04）

用户明确纠正：ItemEntity 业务状态必须使用直接成员或加密属性，不能以 JObject 为容器。本次采用普通类型化成员；未宣称已添加加密保护。

## 实现

ItemEntity 不引用 Newtonsoft，不持有 JObject/JToken，不再通过字符串字段名读写业务状态。guid、configurationId、number、level、quality、apparel 是明确的只读公开属性，内部命令修改对应成员。coreAttrs/mainAttrs/viceAttrs/backAttrs 是 ItemAttribute[]，slotAttrs 是 ItemSocket[]，skillAttrs 是 ItemSkillAttribute[]，resolvePrice 是可选 ItemResource。所有集合、元素和快照都深复制；Copy/Clone 不经过 JSON。

ItemAttribute 使用 attrId、ItemAttributeOperation、decimal value、可选 entryId/effectType。操作 enum 为 Add/Multiply/Set；旧 define.lua 的 ADD/MUL/SET 字符串只在存档转换中出现。decimal 保留已有词条数值，当前不执行装备对英雄的加成。ItemSkillAttribute 保留 effectType/entryId/skillId，ItemSocket 保留 type/value；资源奖励为 resourceId/number。

Capture 返回 ItemData，构造函数接收 ItemData；GetCoreAttributes/GetMainAttributes/GetViceAttributes/GetBackAttributes/GetSockets/GetSkillAttributes/GetResolvePrice 均返回类型化副本。删除 JSON 构造函数及 GetRolledData(string) 业务接口。Hero 持有 ItemEntity 的方式不变。

ItemSchema.Read/Write 专门负责与旧 JObject 存档转换，HeroData/HeroStore v1 继续使用原格式。旧缺失集合或 Lua 空 {} 规范化为 []，数量/等级/属性编号拒绝小数或字符串强制转换。未知嵌套词条结构明确拒绝，避免默默丢字段；未知顶层扩展仅以不可解释的字符串字典 legacyFields 留作存档往返，禁止承载、覆盖已定义业务成员，业务命令不读取它。已有 GUID、有效词条值和顶层自定义数据保留，JSON 缺省字段布局会规范化。

## 参考与测试修正

只读参考 programmer/code/Scripts/Game/Common/XItemFactory.lua：GenerateCoreAttrs/GenerateMainAttrs/ParseEntryEffectFunc/GenerateSlotAttrs/GenerateResolves；以及 config/common/define.lua AttrOp。此前测试把 skillAttrs 写成任意 JObject、backAttrs 写成数组元组，只能证明 JSON 透传，不能证明真实旧结构。本次改用生成器的对象数组结构，并保留旧37项Hero、2113项Unit回归。

## 验证

独立实际源码测试共3328项（37+2113+1178）通过，包含反射检查禁止JSON状态、类型化成员和元素隔离、旧存档/备份、全部三种操作、数值精度、无效词条和恢复原子性。证据 runs/20261204-item-members/acceptance。XEntity 生命周期/Unity Debug 为宿主替身，运行时另行验证。

静态代码检查无error，架构无issue。新增两个null检查review经人工确认：缺失旧集合规范化为空、必需词条数值缺失明确报错，均为存档解码边界语义；保留4个既有review。未做Player/手机验收。

Unity Home 回归 PASS ALL：存档创建三种子实体、查询隔离、登录进入/退出重进、移动动画、摇杆、分区导航。停止运行并清理临时验收脚本后编译通过，Console error 0。
