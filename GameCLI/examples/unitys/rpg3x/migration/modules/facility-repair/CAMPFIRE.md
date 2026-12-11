# 中央火堆火焰与夜间照明

2026-12-11。用户输入按“夜晚的时候照亮一定范围”理解，不添加伤害逻辑。

Home场景fire_850节点新增CampfireEffects，保留原模型和位置。复用fire045_4x4材质与序列贴图，持续10粒子/秒、上限24；附加暖色Point Light，Range6、夜间强度3、无实时阴影。参数可在场景CampfireEffects/CampfireView及NightLight中调整。

CampfireView仅负责表现引用，HomeDaylight根据已有逻辑时间的daylight权重平滑开关夜光，无独立时间或MonoBehaviour.Update。HomeDisplayWorld Run/Pause控制火焰，场景卸载释放，无新增战斗规则、协议或存档。

当前URP-HighFidelity支持逐像素附加灯；没有更改项目质量设置。URP-Performant当前禁用附加灯，其档位不显示真实局部照明；此次验证当前实际使用的HighFidelity，不宣称所有质量档或移动设备性能通过。

验证：源码基线559文件current；三修改脚本代码检查零error，专项架构检查通过。PlayMode在真实Home场景以HomeDaylight验证白天无灯/有火、夜间灯亮、回到白天关闭、暂停恢复、卸载释放，PASS ALL。night.png/night-no-light.png同视角对照证明石圈和地面受暖光，独立验收通过。最终编译成功；未执行Player构建或性能基准。证据runs/20261211-campfire，制作及验证工具tools/facility-repair/CampfireSetup.cs，临时Editor脚本已删除。

用户要求熊熊烈火后（2026-12-11）：仅调场景表现参数，粒子尺寸2.4–3.4、22粒子/秒、上限48、上升速度1.35；灯光半径14、夜间强度18、高2.4，暖色(1,.55,.2)。覆盖此前6半径/强度3参数。保留无实时阴影，运行证据runs/20261211-campfire-large。


大范围补光试做（2026-12-11）：用户批准新增NightFillLight，位于火堆上方10单位，Spot外角110°/内角75°、range24、强度100、暖色(1,.78,.5)、不投射阴影。CampfireView序列化fillLight/fillIntensity，按同一昼夜权重控制，不改变原点光源或火焰。真实Home日夜开关/暂停/卸载PASS ALL，night与night-no-fill对照有明显大范围地面照明。证据runs/20261211-campfire-fill，制作工具CampfireFillSetup.cs；若重新运行旧CampfireSetup重建火堆，必须再运行FillSetup补全绑定。未测GPU耗时，不承诺帧率。

