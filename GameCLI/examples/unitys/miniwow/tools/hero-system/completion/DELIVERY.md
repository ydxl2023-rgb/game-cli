# MW-070 英雄基础机制交付索引

当前状态：**done，英雄基础机制按本次必需范围收口**。独立55项复核全部通过；最终仅执行B09死亡、B12真实返回及Q06/Q07收尾，51项直接复用。原始脚本状态、后续离线签字及跨case证据分别保留，不将待签/未执行当通过。

HEAD仍为`5c5f169683c589ac7d577e80be03ddfeaff31ad4`，唯一Unity为产品`client`。正式产品候选自总5后未变：9429项，SHA256 `68751ecfda81265715c84f648ce664a0e775443246af781ce4037f46da13b0bb`。未提交、推送、发布或启动MW-071。

## 机制与契约

- [最终111规则类型及7组播放矩阵](MECHANISM-COVERAGE-TOTAL06.md)、[原ID机器全集](MECHANISM-COVERAGE-TOTAL06.json)：57人1368星级映射、582含委托技能/729效果/575Buff闭包，类型数值/语义及必需原生消费者均有实际代表证据；不等于57人资产齐全。
- [招募/经验/链接/资格基础契约](CONTRACTS.md)、[招募原作及本地规则](RECRUIT.md)、[真实经验与门槛](EXPERIENCE.md)、[委托/播放原依据](DELEGATE.md)。复用MW-069合成、升星、技能属性、页面、保存恢复；没有另做一套升级器或合成器。
- 原方法、原表、FGUI/动画/资源、目标框架与成功调用方按实现及独立验收实读；新续做漂移检查为stale，559个文件中196变更，未用`--write`刷新基线。检查器通过不被描述为全337文件逐行人工审查。

批准本地差异：原等级Drop/池Probability生成3不同候选、品质权重抽取；1/3倍同英雄价值；续招固定80%不复合，每次成功计1次、经验加倍率。北京时间每日免费3次、付费50钻、到期1800秒、自动每日最多10次、离线只追一次，未展示付费结果不覆盖。真实狩猎Exp0时以原HeroExpAddValue1=60为本地数值来源，经验/HP/等级/收据原子提交；60023 Lv1映射村庄门槛并保留原字段及HeroMaxLevel，未知建筑条件阻止升级；新OrderVersion5在回合起点按基础速度和速度加成稳定排序。上述不冒称原服服务端算法，旧档、旧pending、旧冻结报告和既有服务规则保留。

技能说明保留原href语言键，实际词段点击经原UIUtils说明机制显示Common气泡；Buff_9不被当作战斗实例ID。合成只用专属碎片；升星专属优先，勾选通用后1:1补差，原069规则继续有效。

## 独立验收与原档

[最终独立功能/规范审查](acceptance/REVIEW-TOTAL06.md) · [判定](acceptance/VERDICT-TOTAL06.json) · [55项账本](acceptance/REVIEWED-CASES-TOTAL06.json) · [原过程/UI动态签字](acceptance/UI-DYNAMIC-TOTAL06.md) · [代码规范签字](acceptance/CONVENTIONS-TOTAL06.json) · [证据索引](acceptance/EVIDENCE-INDEX-TOTAL06.json)。

129合法14胜累计840经验、升2级，实际HP480保留而max490；本人属性82/490/41、部署新战斗、结算返回、Buff说明及完整重启通过。145实际本尊合成/部署/集结/技能/返回/探索及医院、旅店、铁匠消费者通过。152/158隐藏时段、真实隐藏关闭、同owner重用与原怪真实致死，153/161真实链及飞行中断，现存冻结Curve/Scattered、实际音频输出生命周期，157原子技能/精灵/两速同报/实际返回均有精确代表证据。

最终唯一运行输出为`client/Library/GameCLI/MultiPartyBattle/acceptance/20261213-173609-party-hero-completion-batch`。最新保护为HospitalSystem/`20261213-093525Z-current-user-protected/protection.json`；完整7值及typed双镜像精确恢复，canonical SHA256 `5673146a0d715304f30a472fa503448073eaa3dda85cb1204c0a958deb50c100`。最终Stopped/unpaused、无活动backup、Console0、9429项逐文件无漂移；未恢复较早用户档覆盖后来进度。

技术验证原始Console4条previous-domain GC记录原样保留；实际native堆栈在EnterPlayMode清理UnityWebRequest/协程，独立判为未阻断已证入口的Editor旧域诊断，不冒写该原记录为0，也不豁免最终新错误。最终真实Console为0。Q06原始incomplete是媒体签字落盘时序，最终三签通过后仅离线终审关闭，不重跑或修改原始记录。

## 历史与资源边界

[轮次及追加授权台账](rounds.json)永久保留原069三轮及8份历史hash、第4/5轮失败原文、用户要求的Editor重启诊断和本次追加授权。155828非法工具输入、160735完整收集及170359按用户要求安全停止均保留原记录；按最新总账复用有效项，经一次集中工具核修及唯一有上限技术验证后，只执行一次最终剩余批。[总5交付原文快照](DELIVERY-TOTAL05-SNAPSHOT.md)、[原总5矩阵](MECHANISM-COVERAGE-FINAL.md)仍保留。

当前业务资源为原7人及145；另7名代表只作明确隔离播放，不因此取得业务资格。所有权、业务资格、资源就绪分别判断，无英雄ID专用业务分支，不借其他模型冒名。34目录/267项原生装配读回和实际代表消费者共同提供证据。

其余42名Hero ModelSkill和74项原Hero SkillPlay尚未逐项正式资源接入；没有声称源资源缺失或57人资源齐全。已实现类型后续只需源配置、自己的模型/骨骼/动画/材质/图像/声音/特效、原生目录装配及消费者验证。任何新随机、结算、升级、目标、效果/触发/叠层/互斥/驱散/到期、委托、播放或交互代码仍归基础机制，不移交配表。MW-071与下个系统未启动，交付后停止。
