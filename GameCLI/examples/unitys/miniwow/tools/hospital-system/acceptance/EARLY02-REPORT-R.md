# early02 非主真实治疗链：独立运行结果

R `/root/hospital_acceptance_r`，2026-12-09。**早期非主关键链运行通过；完整MW-065未签收。** 主Agent后续仍需补齐已明确UI原过程差距并冻结完整候选；最终主自然链、容量、全档、自动/边界/生命周期/适配/规范仍按48项矩阵独立执行，不能拿本报告代签。原过程视频交独立R2审查，未将运行正确当作全部视觉正确。

## 候选、实际输入与操作

- early02：`client/Library/GameCLI/HospitalSystem/early02/manifest.json`，6795文件，SHA `cef68ef8dcd8811468b7bc835bcf4aead48d31ab62ba83ad2c79a96d528ca6e0`；运行后零漂移。
- 真实输入为已交付六章检查点 `337-60756-claimed-natural-preferences.json`，SHA `b2373e00a48897b89fed51726c7cd239ead2fcc9ad7dd9b6e1f97e06fbd7d425`，原有花50、鱼48、129本人500087、真实归属/地区/任务/种子。未给钱、药、食物、收据或到达结果。
- 实际普通指针步行至医院，原EnterClick开页；先读 `MiniwowHospitalSystemSetup.InspectLists`、bound recipe及顶层射线。真实材料Select制药77101三批，逐次即时1:1和计数正确，表现没有再次扣发；之后真实走旅店、鱼制餐八批，沿已交付旅店使129付费恢复行动力并真实探索。
- 在129真实Moving/stamina2时仅声明 `recruit.health[129]=50`，完整前后JSON diff只含该字段。它是获准的最小伤员消费者输入，**不是自然狩猎伤员**。随后继续原探索直到真实回城，等待/到达/付费/恢复/出院，再沿真实旅店恢复后再次探索。

## 业务与真实世界核对

1148条原始世界样本完整观察到 `GoingToWait → Waiting → GoingToHealing → Healing → Leaving → Complete`；每阶段保留本人Actor、世界路线、位置、模型可见性和实际动画时钟。治疗ID `025e377a9faf49ad9405c27eb1405fd0`，hero129，药77101；付款UTC ticks `639324117910308654`，截止 `639324117950308654`，恰4秒。

|观察点|129健康|129本人币|药77101|医院待收|
|---|---:|---:|---:|---:|
|初始合法输入|100|500087|0|0|
|真实制作三批后|100|500087|3|0|
|既有旅店首餐真实付费后|100|500070|3|0|
|唯一声明伤员输入|50|500070|3|0|
|真实医院到达提交|50|500020|2|50|
|原截止完成|100|500020|2|50|
|出院后既有旅店第二餐|100|500003|2|50|

医院实际增量+50%，恢复效果100%但按上限只增加50，唯一treatmentReceipt；未到院不扣药/本人钱。最终129真实dispatch为Departing/stamina5，保留真实新dispatchId，不是写阶段或重建补满。鱼、草等期间仍可能有原探索合法产出，均保留实际来源和trace，不以整档任意变化豁免医院账本。

原始run：`client/Library/GameCLI/MultiPartyBattle/acceptance/20261209-191435-party-hospital-early/`。关键原件为 `unity.jsonl`、`actual-hospital-world-frames.jsonl`、`minimal-declared-health-input.json`、`early-real-nonprimary-chain-result.json`及三个分段raw-source/raw-manifest。独立汇总 `client/Library/GameCLI/HospitalSystem/acceptance/early02-independent-trace-audit.json`逐阶段列实际帧/时钟/Actor及经济变化；没有只凭任务数字判通过。

## 原档、Console与限制

本run正常Return/业务停用/持久化，恢复**最新110704Z本轮保护**，未使用旅店或历史用户档。R另外离线独立解码最终native并核双副本：完整7项名称/类型/值相同、typed3项原值完全相同、archive/native/typed镜像字节及SHA全相等；canonical source/actual均 `6349b6d1dc7514ccb55e3eaeac48f5bf1fdeb947cfde99bbf6c83ee25ee6f6ea`，无activeBackup，Stopped/unpaused/无transition。原件 `early02-restoration-audit-r.json`，停止UTC `2026-12-09T11:16:53.3708306Z`；本轮真实Play Console0。

医院列表此前early01确实空白不可制作，见HOSPITAL-R01；early02已实际可见并可射线点击三批，旧失败原件保留。R2继续独立审修复后的原过程和动态，原GameView JPG的D3D纵向问题只在派生审片视频vflip纠正，原始源/TSV不改；视频720宽，不冒称原生1080。当前只覆盖1920关键链，不签容量3+1、全部档位、自动、边界、完整重启或全部适配。医院UI独立飞料/缺料来源泡等已退开发项仍未被本次早期链通过豁免。
