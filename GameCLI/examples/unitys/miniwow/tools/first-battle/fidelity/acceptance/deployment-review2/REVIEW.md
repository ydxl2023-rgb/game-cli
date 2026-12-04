# MW-024 编队修复与结算底纹复核

本轮暂为只读审查，未进入Play、未操作存档、未改交付。审核root返还后的源码修复，不覆盖deployment-review1历史结果。

## 编队修复源码

passed（源码对应，尚待本轮实机）。FightRuleSnapshot在初次Resolve时对生成配置Rule/Lane/Wave/Model/Play做JSON深拷贝，生成类带JsonProperty，嵌套List也由反序列化复制。Resolve的inputs重载只查询本场inputs，未再读取Config.Excel计算。BattleDeploymentEntity.Swap使用相同inputs，并保留attemptId。report.inputs为internal且JsonIgnore，不写入旧报告格式。未换位者arrived=true、保持原idle。ChangeDeployment异常由Runtime发owner-checked FightClosed退场，部分UI状态不会继续成为活跃场次。此前返回的三项源码缺陷已修。

DeploymentFreeze探针在相同初场生成expected和actual，修改当前wave.Health[0]+999、model.Power+999、rule.Version+100后比较整个可序列化结果，且检查原报告不变、attempt保留，并在finally恢复三项。该探针尚待独立执行。

## 撤回“结算底纹缩放异常”的视觉概述

进一步按原片306、306.25、306.5、306.75、307秒同一首卡crop(15,896,228,156)与final实录68.98214秒比较。见card-time-comparison.jpg以及独立保存的源视频裁窗PNG。样式在原片五个时点都稳定。

在纹样与边框的固定窗口，相关峰0.996865发生于dx=-1,dy=0。没有证据表明纹样存在垂直缩放或整体错位。避开footer后的纯纹样窗（原屏x37..220,y968..991）RGB均值：原192.57/159.36/119.45，新193.32/160.83/120.66，差约+0.75/+1.47/+1.21（8-bit）。标准差3.45/3.42/3.99→3.71/3.90/5.00。视频压缩与取样足以影响这种低对比细纹，不能据此调整alpha。原纹理228×289、九宫格[0,140,228,9]对应当前border[0,140,0,140]，绘制目标228×476、ppuMultiplier2/3的屏幕映射也对应。先前“更显”观察不支持额外美术修改，撤回其作为未解决缺陷的地位。

本轮保留card-measurements.json中的方法和数值，没有伪造视频RGBA；视频只有RGB证据，无法直接反推原材质alpha。
