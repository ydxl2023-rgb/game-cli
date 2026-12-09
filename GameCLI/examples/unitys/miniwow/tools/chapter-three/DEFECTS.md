# 本批集中缺陷记录

状态由独立验收结果闭合，开发自测不代替签收。

|ID|发现候选与证据|原因与修复|影响及复验|
|---|---|---|---|
|D01|候选01，R自然run `20261205-172249-party-chapter3-natural/actual-created-report.json`与failure.json；动作lane/wave/伤害变0，阻断C05/C08/S01|规范修正构造参数名时漏掉Newtonsoft名字契约。候选02为FightAction八构造参数加原属性名JsonProperty映射|新增S01，总分母15。A离线负/正对照；M候选02旧完整存档/全Report往返通过；R须真正候选02独立S01及60321→60432完整自然链，不拼旧前缀|
|D02|候选01，R规则run `20261205-172718-party-chapter3-rules-boundaries/U01-result-loading-return-returned-original-play-console.json`，原Play两条MissingReferenceException|结果加载中Return销毁主晋升页后，SyncSprite迟到回调仍写Image。候选02在原共享回调中检查Unity对象存活后赋图|U01/C09加载中退出及自然各页面图显示；M候选02同路径原Play即时/延后Console0；R按影响独立复验，不以重启清Console隐藏错误|
|D03|候选02，R对照PlayerProxy.GetConditionDesc(PassedBoss)发现晋升3级条件仍显示raw ID|候选03以源HomeSettlement.RequiredBossConditionTextID关联原SceneName+BattleName+通关完整句；37原Boss条件/39映射，无新战斗接入|原2→3条件“霍尔山3.碎石坡通关”，成功3级后下一条件“霍尔山4.林间岔路通关”；新候选独立显示与完整自然链复验|

非产品失败的工具记录：首次M观察器把Rect直接JSON序列化导致循环引用，未执行业务；已改数值快照。第二次M自然前缀已到60329 Completed，脚本漏关真实铁匠锁定Notice造成后续点击被遮挡；已补真实CloseFeedbackClick。录屏器Begin固定当前RT尺寸，R将多尺寸片段在切换前End/切换后Begin重录，原1920自然前缀保留。原始失败记录均未删除。

候选01 SHA `23f00862a6c8dfdca852f2addb06d4fbd81ebd750dfde316cf70e94f09548ae6`；候选02 SHA `bca9edc64efe5231896ae47ca87c2115558691ca7abbb789841fdb276195fa14`。精确差异只有FightReport.cs及目标独立包MetadataSyncFactory.cs；原始清单/差异保留client/Library/GameCLI/ChapterThree/candidate-02/。

独立R候选02闭合：D01已通过真正编译程序集的两动作八字段及完整Report JSON深等值、最新用户原战报全量恢复、原自然输入v2的56动作×8标量保持，以及`20261205-175049-party-chapter3-natural`的真实101002逐动作账本和完整60321→60432/重启。D02已通过`20261205-180436-party-chapter3-pending-result-lifecycle`：实际结果loadingMap请求→正常Return→清理→原Play即时与延后Console0→重开输入/等级/一次扣费保持，停止后Console0。原错误日志仍保留。D03及最终新候选C08尚待后续独立签收。

独立R最终候选03闭合：D03实际源Excel/导出39映射和37原句逐项一致，原单元格保持；真实2级及规则3级分别显示原“霍尔山3.碎石坡通关”和“霍尔山4.林间岔路通关”。最终同一候选03、同一原60321字节的`20261205-181753-party-chapter3-natural`连续四项手领、真实101002、自然章4/HUD60432及完整Stop/Play通过，未拼旧候选前缀。最终12段视频scan图/索引与2段inspect通过。D01/D02未变修复按精确候选哈希及当前自然重跑复核有效；D01/D02/D03均closed。独立矩阵15/15、MW-058 8/8、MW-027 11/11；原档typed与完整native7值精确恢复，最终无漂移，正式结论见acceptance/SUMMARY-058.json与SUMMARY-027.json。
