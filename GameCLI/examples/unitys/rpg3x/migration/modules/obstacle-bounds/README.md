# 障碍包围盒与精确层

状态：self-tested；独立静态审查完成。用户要求普通物体通过世界包围盒高于地面阈值阻挡，Layer可忽略，拱门等保留精确碰撞。旧按模型名称排除木板等逻辑已删除；无需重新生成普通物体Collider。

GridBakeSettings/Profile/Window 新增 Minimum Obstacle Height（默认0.05）、Ignore Obstacle Layers、Precise Obstacle Layers。普通 Renderer/非Trigger Collider 按AABB栅格化；顶部高出当地采样地面严格大于阈值且进入角色净空才阻挡。精确层使用实际Collider；忽略层优先。Maximum Step仍仅检查地面高差。精确物体的Renderer与Collider均需选择精确层，父/兄弟普通Renderer不会自动改成精确；共享PhysicsScene的加载场景共同参与扫描。

Home已经通过Unity API更新Profile并重烘焙完整1024×1024网格：1045539可走，3037阻挡，比之前新增211阻挡格。保留物体布局和已有碰撞体；HomeObstacle层为精确层，所有非HomeGround层参与，Ignore为Nothing。

验证：普通无Collider物体、等于/高于阈值、埋地、头顶净空、复合门洞/柱体、精确层缺Collider报错、忽略优先和取消全部通过。真实Home木板184次覆盖格检查均阻挡，门洞短路径可达，出生点可达四角。实际登录、摇杆直移、连续转弯、松手停止、输入切换、退出重进、角色抵达远端全部通过。100次Home导航查询全部成功，Editor平均0.903ms/P95 1.487ms。

第一次复用旧运行用例指定的短途终点因新增障碍已不可走；保留失败原始报告，随后仅修改测试选择四向可达终点，未放宽生产阻挡规则。独立静态审查和运行日志见 ../../../runs/20261203-obstacle-bounds。未做Player或手机验证。

编辑入口：Rpg3x/Home/Inspect Navigation。修改参数后 Bake Preview，再 Save Grid Asset；需复用参数时保存Profile。普通物体不再按名字或手动标记排除。

最终验证：Unity编译完成，退出Play Mode后Console错误0。代码检查error为0，保留1个OX020 review：ContainsMap允许未选择Terrain并返回false，属于明确的可选输入语义；架构检查0问题。临时验收脚本已从Assets移出并归档。
