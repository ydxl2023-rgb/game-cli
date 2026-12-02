# Unity 进度重置按钮

打开 Unity 菜单 **Miniwow → 进度重置**，点击 **重置全部进度并重新开始**，确认后执行重置。面板可以停靠在编辑器中，非运行状态和运行状态都可使用。这是编辑器调试入口，不属于原作游戏界面，也不打包进客户端。

复用 `MiniwowOpeningReset.Restart` 的停止 Play、等待域重载和配置场景启动流程。退出运行后先检查未保存场景，再通过 `MiniwowPrebattleProbe.PrepareReplay` 备份并清理剧情、任务、村庄三个正式 StorageKey；村庄包含建筑、英雄、库存、货币和探索等存档数据。旧入口只清理剧情及任务，本次修复村庄数据残留。

备份保存在 `client/Library/OpeningQA/ResetBackups/<时间戳>.json`。只清理 Miniwow 已确认的进度键，不调用 PlayerPrefs.DeleteAll。重建实体通过正常 App→Launch→Login 流程，避免活动实体在清空后将旧数据重新写回。

验证：development 索引 559 文件无漂移；新增及修改的两个编辑器文件 CodeVerify 无 error，中文 review 项属于编辑器工具文案，不是运行时语言表；Unity 编译检查通过。未为验证按钮而清空用户当前存档，实际确认重置由用户执行。
