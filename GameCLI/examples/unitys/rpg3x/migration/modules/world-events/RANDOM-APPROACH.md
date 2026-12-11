# 周边刷怪与显形

用户要求怪物刷新复用NPC显形效果，并从村庄周边随机点位入侵。

## 配置与逻辑

propWorldSpawn.xlsx新增Points字符串列，值为[[x,z],...]。组1八个点围绕实际建筑范围x[-36.5,7.3]、z[-14.9,44.8]配置：(-14,65)、(22,58)、(30,15)、(20,-30)、(-14,-38)、(-52,-30)、(-62,15)、(-52,58)。每波只选一个方向；职业仍从五种无放回随机选三种。

HomeVirtualWorld.SpawnGroup沿用WorldSpawnRandom的存档状态，用试算随机序列排列候选点，尝试整波可行走占位；占位失败释放预留并换点，全部失败不提交随机状态。成功再抽取职业并提交同一随机流。现有AI全局选敌并追向角色或建筑，无需另建入侵AI。

沿用BuildSpawnGroups导表映射、TryReserveMonsterSpawn的导航占位、HomeVirtualWorld帧命令及HomeDisplayWorld.Apply，不引入Unity随机或渲染决定逻辑。

## 表现

HomeDisplayWorld处理完整Spawn/Pose帧后，给新怪物播放原NpcArrival prefab，0.2秒显形、0.9秒销毁。共享NPC资源加载及列表生命周期；恢复存档的初始tick0不播放，目标提前销毁可安全清理。显形不改变逻辑AI或战斗时间。

修正共享prefab中上升粒子的velocity X/Y/Z曲线模式一致，避免Unity Particle Velocity curves报错。未添加灯光。

## 验证

runs/20261211-monster-arrival为Unity隔离SQL存档探针：逐点导航连通、每点整波三怪、先隐藏后显形、资源清理、多波随机方向、主动移动、退出与重登不重播。探针直接调用SpawnGroup验证生成机制，不重复测试三小时调度条件。玩家真实存档未修改。

runs/20261211-random-directions为确定性随机单元测试；配置源与导出比对见runs/20261211-three-hour-config/spawn-validation.json。生产代码CodeVerify无错误，架构检查无问题；原有两条文案/UI lookup review保持原分类。
