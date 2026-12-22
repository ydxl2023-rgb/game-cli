# 旅店后方农田

HomeWorldGeometry/Buildings/Farm 位于水井以南，六块可步行的田按近井一排、远井一排编号。开局每块田都是废墟。点击井身，村长走到井旁打水并背上木桶。点击损毁地块浇水，消耗一桶水和一份可用木材修复。点击湿润的田地播种，点击幼苗查看剩余时间，点击成熟的麦穗收获。收获后田埂保留，再次播种前只用浇水。手动移动或更改目的地会取消原来的操作。

## 配置与存档

修改 propConst.xlsx 的 CONST_HOME_FARM，再经 e2cs 导出。plots 的顺序与 Plot1 至 Plot6 的存档编号对应。已有地块保留编号，移动地块时同步修改场景和配置。小麦资源 78105 存入 master_resources。默认免费播种，360 游戏分钟后成熟，单次产出 3 份。成熟按 Home 的游戏时钟计算，退出游戏不会按现实时间额外推进。

复用 TaskInteract 的 DrawWater、WaterPlot、Sow 和 Harvest。水桶容量为一桶，水资源 78106 存入 master_resources。wellId 对应水井建筑，wellX 和 wellZ 为可达的取水点。repairWood 为首次修复成本，drawSeconds 和 pourSeconds 是打水和浇灌动作的秒数。

沿用 SQL 第 27 版的 town_crop 表，主键为 plot_id。缺行是废墟，ready_minute 为 -1 表示干田，0 表示湿田，正值为成熟时间。已种下的小麦保留，以前没有记录的地块按废墟处理。首次修复在同一事务中扣木材、耗水、写湿田状态，收获同步写入干田和小麦库存。暂未自动消耗库存，也没有接入旅店食谱。

## 取水救火

医院、旅店和商店的 propTask 灭火任务沿用 ExtinguishFire。设置 useBucket 为 true，保留 facilityId 和后续任务，移除 skillId。任务与浇地共用同一桶水，空桶引导到水井，满桶引导到火场。在建筑附近点击任务条或屋顶的灭火按钮开始泼水。服务端校验任务、建筑、位置、时长和库存，完成时扣一桶水。移动中断保留水，重复请求不再扣水。冰雨仍可独立施放。

## 场景维护

工作区中的 Home 场景与网格可以直接使用。需要重建时，先保存场景并确认东南侧围栏顶点与工具一致。将 FenceBuilder.cs、FarmBuilder.cs 和 FarmWaterBuilder.cs 一同临时放入 client/Assets/Editor，在非播放状态完成编译，写入 client/Library/FenceBuilder.request，内容为 farm。此命令会重建东南侧围栏和六块田、绘制田间土路、烘焙导航并保存 Home。检查 runs/20261221-farm/result.txt 中的田块可达性与单门路径。单独刷新残骸和木桶模型时可使用 farm-art 命令，不改变网格或地形。完成后移除临时编辑器脚本。
