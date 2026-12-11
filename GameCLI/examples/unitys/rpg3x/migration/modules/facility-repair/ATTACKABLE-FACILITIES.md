# 火堆与修复设施的可攻击接入

2026-12-11。用户指定火堆、铁匠铺、珠宝店、裁缝店可攻击。

原BuildingConfig已有铁匠99999、珠宝99995、裁缝99994，本次验证修复后的完整模型仍使用同一Actor与形状。新增火堆99993，世界1/阵营1/生命1000/防御10，与其他建筑一致。propBuilding源表增量导出JSON两处、JS；原8行不变。

fire_850移入HomeWorldGeometry/Buildings，世界变换、石圈、火焰和灯光保持。PrepareBuildings只采集MeshRenderer，粒子不参与逻辑攻击包围盒。建筑不注册动态导航代理；死亡保留原障碍与损毁暗色外观。

BuildingShape创建BuildingEffects容器，将火堆表现放入其中，Health0关闭整个容器。FacilityRepairView在同一容器下创建常驻烟雾；死亡后再切完整模型不能恢复烟雾，存档重入仍由逻辑Health0关闭。粒子材质不参与建筑变暗，原近远程伤害、死亡帧序、检查点与SQL协议复用。NPC仍属于设施表现，不改为战斗单位。

测试使用GUID隔离数据库，不改用户存档。每目标覆盖真实战士/弓手AI索敌和伤害、弹道命中、边缘站位、唯一死亡帧、停止攻击、保持导航/变换、保存SQL重开与外观恢复。证据runs/20261211-attackable-facilities及-config。临时测试工具归档后移除；未执行Player构建。

验收结果：99993、99999、99995、99994四组全部PASS ALL，独立复核通过。代码/架构检查无error；临时Editor脚本已清理。

