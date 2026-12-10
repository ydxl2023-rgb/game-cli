# candidate01 独立阶段报告

2026-12-09，R。此报告不签完整 MW-065，最终候选改为 candidate02 后还须同候选主/非主及完整矩阵。candidate01 manifest SHA `cd9bd3062cec9c1cbdbdaf03c088451ad39b270076d04c18c7e53330d1fafafa`，6819文件；六个 policyDependencies 各自 bytes/SHA 独立全核相符。

## 实际主自然链

run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-194455-party-hospital-main`，exit0、当前Console0。

输入是 HomeStructure 实际旧首招检查点，SHA `66f99502f2ff062a66b2252b317dbc51e010f24801cacd63c154f1e8b83d1cfe`；本轮从该字节原件继续，无声明业务字段。它不是当前候选从零开场录像。

实际操作：医院修复扣280；零草点击原材料泡且无经济变化；真实商人来源导航、offer6001确认购草；药草→77101一批即时1:1；主125真实等候及到院，本人500000→499950、药1→0、收入0→50；visit `0961548db14d4d9fae618c2cdfbb7e3d`，start `639324135413802865`、end `639324135453802865`，4秒原deadline；健康20→100，实际恢复80，唯一完成收据。1151个trace样本看到 GoingToWait/Waiting/GoingToHealing/Healing/Complete，短暂Leaving未被本轮50ms抽样捕获，不伪称逐阶段均有样本。

真实手领60103/60104，真实首journey完成，`counts[4]=1`，60105实际手领。任务观察原件记录60104 Active0→Completed1→Claimed1、60105同样0→1/手领；不是强写任务。随后真实离开医院再入，原飞币完成后医院收入50→0，玩家币+50、collection+1；真实收据重放被拒且完整业务状态不变；世界独立浮字自然释放。对应 `primary-natural-scope-result.json`、`independent-main-trace-audit-r.json`、`actual-hospital-income-receipt-and-duplicate-result.json`。

三段原帧源分别 `client/Library/MW024Visual/f456df2becbd4518b0833e04f5ba8abe`、`321406c3bfb44b2db348d53a5e47dadb`、`d98d305fa7984367b6281eb624f6171d`，run下003/022/031 raw-manifest逐文件SHA和frames.tsv；独立R2审片另签。

## detached 与工具失败

- `20261209-194050-party-hospital-boundary`：实际领域方法29/29 detached边界通过，live全值不变。含0/80/81/100、非主首次例外拒绝、未拥有/重复/旅店占用、未付取消、真实领域事务边界、截止一次、过期visit、缺最终价/库存race、5/15/50/80/100效果、旧付费/旧crafts迁移、自动顺序/3秒/10及手动竞争。虚拟时钟、库存、到达只在脱离live的候选对象，不代替实际3+1、真实自动、UI或世界运行。
- `20261209-194130-party-hospital-boundary`：1050报价7条±1差异，保留为工具期待失败。Python逐步强制float32与Native Mono原式中间精度不同，不能据此改产品公式。candidate02另用原表基价/百分比在Unity运行原Mathf公式独立核对。
- `20261209-194308-party-hospital-main`：实际已购草/制药/付款，R observer将已改为property的FloatVisual.caption当field读，引发7条明确observer栈错误，后半无效。R仅改外部观察器为GetProperty，未改产品；完整194455重跑通过。失败媒体/Console/trace保留。
- 离线preview编译及Python期待字段误放等工具失败原件保留在Library；不列产品缺陷或通过项。

四轮结束均正常停用并恢复110704Z本轮最新保护。每轮另运行纯离线 `audit_restoration.py`：全namespace7项名称/类型/原值，typed3解码实际类型/值、三组双副本字节/hash相等；canonical `6349b6d1dc7514ccb55e3eaeac48f5bf1fdeb947cfde99bbf6c83ee25ee6f6ea`、activeBackup=false、Stopped/unpaused/no transition、候选零漂移。原件各run的 `independent-restoration-audit-r02.json`。

## MW-019 与 MW-020 各自范围

这不是数据库状态更新，最终候选仍需复验并独立按条签。

|旧工单及条目|candidate01独立结论|直接证据|
|---|---|---|
|MW-019 不足不能产|实际功能通过，原泡动态由R2另核|194455零草真实材料pointer前后items/crafts不变、原泡/来源与购草|
|MW-019 正确累计一次及产物|实际功能通过|同run草−1/77101+1、crafts与hospital.crafts[77101]=1，60103观察Completed1/手领|
|MW-019 中断恢复无丢失/重复|待完整中断实跑，不签|candidate02 presentation/automatic/paid_unload范围预备；正常关页后无再扣发不足以代全部中断|
|MW-020 可观察加伦治疗及探索|实际功能通过，原过程媒体独立另核|125健康20→100、本人付50/耗药/4秒；首journey真实出发/返回counts4=1及60105手领|
|MW-020 一次UseCostItem60018|实际功能通过|唯一treatmentReceipts与treatments=1；60104 Active0→Completed1→Claimed1；HospitalSystem通用UseCostItem param1=60018 value=treatments|
|MW-020 AdventureEventTimes参数4语义|已核当前定义及实际条件|原事件枚举HerbPicking=4，当前ExploreEventKind保留值，ExploreSystem按counts.Key报告AdventureEventTimes；Task60105 Param1=4/FinishValue1，与实际counts4=1和手领一致|

医院不替代完整区域探索或真实狩猎伤害/死亡，也不能以旧报告代这六条独立证据。MW-019三项尚未全通过，MW-020完整签字等待最终候选和R2本轮媒体。
