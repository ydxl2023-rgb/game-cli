# 铁匠铺烟囱烟雾

2026-12-11。修复后的forge prefab在MeshFilter节点下新增AmbientEffects/ChimneySmoke。烟口由完整网格最高层烟囱口边缘中心确定，保持原建筑、NPC、任务、导航位置不变。复用已迁移的smoke003_alpha材质、smoke003贴图与HC/AlphaBlend shader，不修改共享材质。

每秒6粒子，寿命3.2–4.5秒，最大40粒子；向上缓升、轻微水平漂移、逐渐膨胀淡出。单ParticleSystem，无灯光、碰撞、阴影或探针。没有性能基准测试，不宣称具体帧率提升。

FacilityRepairView只在Complete后实例化模型中的AmbientEffects。未修复和施工期间不显示，保存解锁重登后恢复；暂停/恢复由现有HomeDisplayWorld生命周期调用，Dispose及场景卸载释放。沿用公共表现生命周期，不硬编码铁匠ID，不增加服务器协议或业务计时。

资源由UnityEditor PrefabUtility/ParticleSystem API创建，不编辑资源YAML。authoring及PlayMode证据存放runs/20261211-forge-smoke，工具归档tools/facility-repair。未执行Player构建。

最终采用4×4序列图动画。运行证据focused-result.txt为专项PASS ALL：破损/施工无烟，完工粒子、4×4、暂停恢复、重复Complete无重复、Dispose释放、已完成保存态恢复及场景卸载通过。前置真实UI任务流程验证至铁匠成功，后续珠宝任务等待导航时主动结束，未宣称本次完整七任务通过。近景专项截图未隐藏独立旧木板（测试使用空remnants），正式流程仍按已验证RepairHidePaths隐藏。代码和架构检查零error，OX015为模型表现节点查找，非UI查找。

