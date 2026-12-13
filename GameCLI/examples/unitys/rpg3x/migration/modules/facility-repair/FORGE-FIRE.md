# 熔炉小火焰

修复后forge prefab的MeshFilter/AmbientEffects新增FurnaceFire和FurnaceGlow，保留ChimneySmoke。复用旧fire045_4x4材质与4×4动画；14粒子/秒，最多16，尺寸0.55–0.8，寿命0.45–0.75秒。暖色点光range2.5/intensity1.5，无实时阴影。

沿用FacilityRepairView.Complete安装、SetPaused暂停恢复、Dispose释放和BuildingEffects的HP可见性，不增加运行时管理类。火焰局部点(-0.142,-0.65,1.1)，在炉口内；不改模型、NPC位置、任务、伤害或导航。

实际登录已解锁存档，夜景火焰10粒子、暂停/恢复及父级禁用检查通过。截图runs/20261211-forge-fire/clean.png为运行Camera.Render无Gizmo取证；play.txt为结果。Console零错误。未重跑完整修复任务链和真实攻击死亡回归；复用原有生命周期，测试覆盖实例父级关闭。

作者工具tools/facility-repair/ForgeFireSetup.cs，测试ForgeFireProbe.cs；临时Editor脚本已移除。
