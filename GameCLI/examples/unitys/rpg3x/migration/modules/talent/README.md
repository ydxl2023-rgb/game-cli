# 英雄天赋

角色页右侧红色 UC_WORKSHOP 打开当前选中英雄的天赋页，左侧蓝色按钮仍为技能。关闭后保留英雄选择。

## 来源和规则

- 旧工程 Resources/Widgets/UITalent、Msic/TalentSlot 保留 28 个槽位、连线、底板与按钮。复用 Skill/Icons，圆角裁剪和等级字宽适配 1080×1920。
- 对照 UI/UITalentPage.lua、Entity/XUnitEntity.lua、Common/XCondition.lua。propCharacter.Talents 可为稀疏映射或列表，TalentLinks 仅连接外观。propTalent.Condition 当前使用 AND、属性大于等于，属性 8 为等级，56 按已投入点数计算。propTalentAttr 按 AttrId × 100 + 等级取当前效果。
- 新增点数规则由 propConst 中 CONST_TALENT_INITIAL、CONST_TALENT_PER_LEVEL、CONST_TALENT_COST 控制，均默认为 1。余额按初始值加升级所得减去已投入计算。重置二次确认后按当前配置退还。修改价格会影响已有存档的计算。
- TalentSystem 通过 Rpc.ChangeTalent 调用 LocalServer。DataBaseService 在同一事务校验英雄、版本、条件与上限，写回 hero_ranks 和 revision。HeroEntity 恢复属性，独有的 AddSkill 随等级写入或移除。Home 在模拟批次之间刷新，保留当前生命、魔法和武器。
- 11001 至 11017 缺少对应的等级效果，显示灰色和横线，点击提示未开放且不消耗点数。没有给该组代填其他职业的效果。

## 编辑器自测

在独立临时数据库登录，打开英雄、红色天赋按钮。学习盾牌专精后确认格挡同步，取消再确认重置。学习嘲讽后检查 11009 的授予，切换英雄、重开、重置后检查撤回。重新读取 SQL 登录结果。验证过期版本、点数不足、越级及跨职业请求被拒。测试库调整为 19 级后逐级解锁 17 节点，校验 11 个技能、重置返还 19 点。

证据保存在 runs/20261215-talent。未逐个验证被动触发、其他分辨率、独立 Player 和独立验收。全工程 code、architecture 检查仍存在错误，详见运行目录中的报告。
