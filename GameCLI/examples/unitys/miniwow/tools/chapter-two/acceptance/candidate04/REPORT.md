# MW-026 candidate04 最终独立验收

**29/29通过，passed=true；0 failed、0 incomplete。** 候选SHA `38ae05b2cb677b06118f3205b3c9591138b8b75ce985c9fc2bdf3ace77e17653`，5691文件。实现者与验收者独立，未修改产品来消缺。

本轮B01使用真正同一新档，无checkpoint导入：开场实际Skip→可见Confirm后，自然完成首章18任务、第二章5任务，到chapter3/task60321并完整Stop/Play恢复。包含真实修复、购买、制作、治疗、探索、付费影片、免费英雄、旅店、首关101001实际通关，以及第二章医院收入、3032对话、哨子、139常规招募、原Calling自然结束、101002有效集结及Member0/HeroSwap。101002仍没有通关/战斗结算，未执行第三章玩法。

此前60112视频阻塞在本次Editor后台启动条件下出现；用户同意并保持Unity前台后，同一原片恢复真实播放，无产品或视频改动。独立新档实际记录frame26/time1.083/Playing=true后执行完整Stop/Play；付费状态恢复后原片自然结束、自动领取60112，没有再次扣83010，也未调用Play/Seek/影片完成或隐藏Skip。该观察限于本次Editor，不外推其他平台。用户随后释放前台要求，本轮helper改为只读观察，不再主动激活窗口。

两份同档经济核账均通过：首章按导出配置逐项核对奖励、修复/购买/制作/治疗/用餐/影片成本及首关首次奖励，章2入口金币19110、81001×3；第二章19110+实际医院50+任务2040=21200，哨子奖励+1和常规招募-1相抵，81001仍3。所有首章18及第二章5任务实际Claimed，任务60321在重启后保持。

另外28项继续沿用同一冻结04的独立结论：当前候选保留档续玩、首章受影响事件/免费英雄/旅店医院真实关开、1920/2400全屏与safe端点截图及真实返回、中间2160/2340快速几何均通过。R02 Mesh身份及R03返回截断/R04长屏断带均已关闭。03的Calling24步12.451秒、skip/Return/fullStop/lifecycle及边界按精确无运行时代码/配置/framework差异复用；01的未变Entity/战斗边界保留原候选来源。没有新增逐像素或8组完整业务验收要求。

核心证据：`candidate04/fresh-final-01/scoped-result.json`、`paid-horn-actual-frames-before-interruption.json`、`auto-claimed-60112.json`、`natural-economy-audit.json`、`second-economy-audit.json`、`third-chapter-boundary-after-restart.json`、原始unity.jsonl及录制清单；逐项证据及SHA见同目录SUMMARY.json。

最后终检通过：Studio/Unity身份一致；原用户native SHA `f815e600d6a4e48ba3f1c9c80545ccc74913c35ee588cbfe0e68ccf25f85da5c`恢复一致；5691文件changed[]；Console0；无活动备份；Unity两Play旗false，已明确交回开发。未更新数据库/提交/推送/发布，未刷新源码基线。见 `candidate04/final-integrity-after-fresh/final-integrity.json`。

历史完整保留：此前28/29见 `candidate04/SUMMARY-before-fresh-final.json`、`REPORT-before-fresh-final.md`；候选01最终历史见 `SUMMARY-candidate01-final.json`、`REPORT-candidate01-final.md`；候选02/03缺陷、两次验收脚本错误期望及修正依据仍在原目录。最终通过不改写此前真实失败或待验观察。
