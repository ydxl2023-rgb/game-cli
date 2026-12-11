# 水井与废墟交互NPC

2026-12-10 self-tested。

用户要求 rubble_building-60016-6034b8473a1e7dfc69d3 可交互，wellrim配置交互NPC。水井保留既有建筑99998；废墟新增建筑99995，沿用HP1000、防御10、友方1的既有建筑规则。废墟从Decorations/rubble移到Buildings，Unity API保持世界矩阵，删除迁移后空分组。

Facility新增6水井（角色25001，站位-14/0/18）和7废墟（角色21001，站位-9/0/38），Yaw0、Radius2.5、UnlockTask0。0表示无需任务默认开放，登录事务INSERT OR IGNORE提交永久解锁，新旧本地存档都适用。既有五任务及用户配置/场景中未同步的站位编辑保持，不自动将其重新导表。

两建筑各新增EditorOnly NpcAnchor，可继续用NPC站位编辑器调整。游戏读取已导出配置；场景编辑要点击同步按钮后生效。本次交互沿用既有点击反馈，不额外实现取水、清理废墟、修复或经营功能。

证据runs/20261210-extra-facilities。源码/配置只读独立复核通过，Unity PASS ALL：新增BuildingActor注册、七位置导航可达、两个NPC显示和射线识别/交互、既有五任务、暂停/销毁、SQL重开、旧存档升级与7个解锁恢复，全程Error/Exception0。截图按Game角度检查新增NPC无遮挡。code passed、独立审查通过，临时探针归档并通过AssetDatabase移除；未做Player构建。

