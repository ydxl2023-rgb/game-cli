# MW-079 抽取提交后异常退出开发自测

2026-12-30，离线生产程序集自测通过。未启动 Unity，未运行独立验收或验证界面动画。故障点在交易已提交、展示尚未确认时，事务写入期间的中断不在本次覆盖范围。

在 Miniwow 工程根目录运行 pwsh.exe -NoProfile -File tools/relic-system/closeout/recovery/Run.ps1 可复测。每次新建独立目录，只用项目已有 stage 工具导入已核验的原始第 113 章检查点，保存阶段全部通过生产 API。未改动玩家存档、源检查点、白名单或收据，未调用 GM，未设置随机种子。

原始证据位于 client/Library/GameCLI/RelicSystem/recovery-7b8cdb09230e4866849bc929230bf987/。result.json 记录进程状态、输入和快照哈希。provenance.json 记录隔离路径与源文件校验值。生产 Assembly-CSharp.dll 的 MVID 为 c2a761f1-651a-41e3-878a-b34aed4ce1d4。

1. draw.log 中首次十连通过 TryDrawRelic 提交。卷轴 21 降至 11，10 项结果包含 4 件新增藏品。按结果逐项重算 98 种库存及所有权，全部相符。CaptureRelicDraw 与持久化结果一致。子进程发出 READY_TO_INTERRUPT 并停在展示确认前，监督器仅通过该子进程的句柄终止它，退出码 1，未执行正常关闭。
2. resume.log 中首次重启恢复相同待展示结果。拒绝旧版重抽、当前版本新抽和旧版确认。committed.json、restored.json、blocked.json 字节相同。当前版本确认成功一次，立即重试被拒。确认前后只改变 pending。
3. verify.log 中再次重启无待展示结果，重复确认及旧版重抽均失败。acknowledged.json 与 final.json 字节相同，卷轴保持 11，抽取次数保持 10，修订号保持 1。两次重启均正常关闭。
