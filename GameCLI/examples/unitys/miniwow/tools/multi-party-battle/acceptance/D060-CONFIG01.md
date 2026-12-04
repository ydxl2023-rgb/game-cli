# D060-CONFIG01：正式战斗配置将文本True导为false

P1，MW-060，B05/U1/U3。独立只读补证，未运行Unity，未改源表/产品。候选01manifest SHA `e541a2bf68a7e73e1dada81bf5d76000d025985c7ab292273eabdc572e4603b6`。原三缺陷报告保持封存；此为归还Unity后新增缺陷。

原/开发约定143技能为75%治疗活伤员，129/127状态技能后有普通攻击，50002为Boss、30013/30014为精英。B source-table-request-060与resolver-check输入均保留相应true。但正式propFight.xlsx这些格为字符串`True`，正式FightModelConfig.bytes和R实际candidate01被冻结runtime.models中均false：129.SkillAddAttack(S5)、127.SkillAddAttack(S12)、143.SkillHeals(R14)、30013.IsElite(M18)、30014.IsElite(M19)、50002.IsBoss(K20)。

实际Exporter工具`tools/e2cs/Utility.cs`的TryParseNumber对字符串仅查consts及int.TryParse，否则0；原生CellType.Boolean才返回1/0。故字符串True不会按布尔解析。已有原生布尔true的旧50001等不在本次六项错误内。无需修改框架Exporter来掩盖源表类型；修复由M审查源表输入并正式导出，不手改生成C#/bytes。

实际FightResolver.TakeTurn仅model.SkillHeals时进入友方治疗；错误false使143进入对敌伤害分支；SkillAddAttack=false也跳过状态后普攻。CompleteCombatant把IsBoss/IsElite冻结到participant供播放，因此Boss原标记结构也失效。开发21项使用独立JSON正确bool，不能证明正式输入一致。

精确源表cell/type、正式导出、实际runtime值及各文件SHA见D060-CONFIG01-evidence.json，SHA `74cca6194f70f95e149c9a3ac9a5b1823d4d9bf2ca08e3779e123ebfc9a73c6c`。新候选须六项逐值核对及实际runtime核对；重新跑受影响战报/技能、Boss状态/表现、两组真实胜败和最终自然I01。候选01局部胜利不能复用为规则修复后胜败通过。

扩展扫描全部config/*.xlsx中有正式导出且以ID为键的sheet/bool列后，同根因另有FightPlay.HitAtFeet四项：30012(U5)、8000001(U11)、2002901(U12)、2004301(U20)。正式输出均false，原命中特效脚底锚点会变。总10处；余表此扫描未发现同类错配。完整证据D060-CONFIG01-all-bools.json SHA `ad255a284b9477bb9700821cd2f5986fc7a77724d11eb2765638c33f59cfbcb6`。新候选须检查Model与Play全部布尔对齐，读取实际冻结playback.HitAtFeet并实跑原命中位置；不只修Model六项。
