# 角色窗口

从 Home 底部英雄按钮打开 UICharacter。技能学习沿用 UISkill，使用当前预览的英雄。切换英雄不改变玩家操控的角色。窗口显示期间隐藏摇杆，Home 时间和自动战斗继续。

## 预制与职责

- 原版源文件位于 client/client/Assets/Resources/Widgets 下的 UICharacter、Msic/Character、Msic/Hero、Msic/Slot、Msic/Model 和 Pages/Bag。角色与背包分别由 UICharacterInfo 和 UICharacterBag 显示。沿用旧预制的嵌套结构、锚点、图标和九宫格。保留原来的 13 个装备槽、五维图、英雄列表、每行 8 格的背包和 5 个扩容位。五个页签依次为装备、食物、药品、宝石、杂物。装备支持整理、分解、扩容。食物和药品按配方展示成品及原料，共用原料读取同一份库存。宝石显示分解所得晶石。杂物显示已持有的松树种子、卷轴、金色护盾等。道具在 propItem.xlsx 的 BagCategory 列配置，0 为不进入背包的货币，1 至 5 依次为装备、食物、药品、宝石、杂物。Type 和 Effects 继续决定原有道具行为。左侧蓝色 UC_COLLECT 打开技能学习，右侧红色 UC_WORKSHOP 打开当前英雄的天赋页。物品详情沿用现有点击弹窗，不启用拖拽或广告。
- 角色预览 UIModel 单独持有相机及 RenderTexture。ActorShapeFactory.LoadPreview 复用换装装配，跳过战斗特效、音频和地面阴影。头像复用 UISkillHero。ItemSlot 复用 development 的 UIItemSlot 和 VMItemSlot，使用原版 Slot 的图标、九宫格及九项绑定。
- MasterSystem 管理角色窗口和技能入口。MasterEntity 持有英雄和共享 BagEntity。EquipmentSystem 计算职业、互斥部位与主副属性及插槽评分。BagSystem 处理背包操作及服务器回执。操作经生成的 Rpc.ChangeBag 发送到 LocalServer。协议和数据结构在 Protocols.cs。
- 展示层不直接改存档。DataBaseService 的版本 13 迁移保留原装备、属性、技能、插槽和扩展行。hero_items 中 hero_id 为空且 part 为 0 表示背包物品，正数表示已安装的扩容包位置。背包整理只更改显示顺序。服务器按版本、英雄和 GUID 校验整批请求。分解保留扩容包和穿戴中的装备。

## 初始数据与操作

propConst.xlsx 中 CONST_STARTER_BAG 的每一对数值为道具 ID 和防御加值。只有首次建档发放，已有存档不补发。初始容量来自 CONST_MAXBAGSLOT。扩容包容量来自 propItem.Value，安装后占用原版五个扩容位之一。新手装备分解按品质发放 CONST_DISMANTLE_RESOURCE 指定的晶石。

测试时先切换英雄，再切回主角。点击扩容包并确认，32 格变为 40 格。一键穿戴后两条腰带保留评分较高者，主角防御由 18 变为 39。点击穿戴中的腰带可卸下，点击背包物品可穿戴。进入分解模式，选择物品后确认。重登检查物品、装备与晶石。已穿戴和重复 GUID 应被服务器拒绝。
