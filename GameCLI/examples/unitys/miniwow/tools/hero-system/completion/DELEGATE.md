# 157委托代表与旧命中特效的来源

2026-12-13；只读源码/原字段/资源身份核查，未操作Unity、Assets或Excel，不代独立验收签字。委托桥、原分支和070必要代表边界见 [机制矩阵](MECHANISM-TYPES.md#157委托桥的必要代表边界)。157配置/资源增量脚本只生成Library输入，主Agent统一集成；主Agent回报已原生绑定、高度实量1.43349636，这不作为本研究者运行验收。

## `ef_yx_1_attack_hit` 复用依据

本次157普攻原Play2005702的 `HitParticle.Name=ef_yx_1_attack_hit`。复用身份依据是以下完整来源链，不是仅按同名查找：

|环节|实际核对|
|---|---|
|原资源包|`assets_data_effects_prefabs_ef_yx_1_attack_hit_2e22f72486484eaf97ef1ac2b4abf370.bundle`；原manifest中MD5=`2e22f72486484eaf97ef1ac2b4abf370`、文件CRC=`b14776c7`、UnityCRC=1806798013、大小29174；manifest SHA256=`eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`|
|原Container/对象|`assets/data/effects/prefabs/ef_yx_1_attack_hit.prefab`，原GameObject PathID=`1104296130648809991`，Transform PathID=`-8293295854524757929`；`extracted-resources/path-manifest.json`以`unity_container`记录到该bundle，非由文件名猜测|
|原导出保全|该bundle关联34个已保存导出文件，本次逐个实际SHA256重算全部等于原manifest；根GameObject原serialized SHA256=`6b500b82e6d7ec32fcf7d76e80158852554309be97dc1d91ce2345bece2e2b20`，JSON SHA256=`61160b6b1a275d72d618cfe6483737855358c0b9832b7496de5c57a6d3ad1e98`|
|正式作者输入|`tools/first-battle/fidelity/strict/build-effects.py`按原manifest/Container/Transform和组件PathID取对象，产物`strict/effects.json`的该行保留原bundle、5节点、3原ParticleSystem、renderer/material/texture引用；该文件SHA256=`d9715c2258c6c8d5a45b442480df79cc9e35a9873a0a6c015b3181730b394300`|
|成功作者入口|`MiniwowBattleFidelitySetup.RestoreEffects()`读取上述strict输入，按原节点TRS和组件/引用恢复，`PrefabUtility.SaveAsPrefabAsset`写入`Assets/Data/Scenes/FirstBattle/Effects/`；`client/Library/fidelity-effects-import.json`保留该项5节点/3粒子结果（SHA256=`1997fc05c3ea64382479b1442b4f7bed4af0643b259aa2ef6fb4a447497347b9`）|
|现已装Prefab|`Assets/Data/Scenes/FirstBattle/Effects/ef_yx_1_attack_hit.prefab`本次实读SHA256=`cd4f0a8828cbfa54356b8dafe2996536f3115c547686491f741fcc6080462ae8`；meta SHA256=`4fd1fbf44d9812d249cf910ff9350c898ded6b1135f271b5cb0aae515691590b`；两者分别与旧`exact/CANDIDATE-native-final19.json`对应项完全一致|
|原贴图依赖|ef_tex_shuibing_01、ef_tex_aperture_06、ef_tex_strike_02三项现已装贴图的SHA256逐项等于strict作者输入，具体路径与哈希见下方机器索引|

逐项原路径、原asset/export ID、34文件实读哈希、三贴图、现Prefab/meta和旧候选对照已追加 [机器来源索引](delegate-reused-hit-source.json)（SHA256=`c735672572ef21bfe9f0079227cc5034879fc07450afc0847a0bd973b4594a54`）。因此主Agent可使用 `report.reusedEffects` 的明确资产路径+哈希复用，保留原source key；无需重复导入同一特效。

边界：历史 `game-cache/StreamingAssets` 压缩bundle在当前旧缓存路径已不存在，本次未重新下载或声称重新计算其压缩包SHA；实际重算的是34个保全原导出文件、三已装原贴图和历史候选完全未变的Prefab/meta。旧候选索引包含更大范围的历史未完成项，不能据此签整包视觉/当前157过程验收；当前实际委托选择、精灵切换、命中特效、返回重放仍由本轮独立运行取证。

## 总第4轮后的既有代表基础闭包修复

主Agent已宣布补齐第1轮/英雄总第4轮整批结束failed，以下准备属于集中修复，不另启轮次或57人资源铺量。既有8名代表维持132/145/152/153/155/157/158/161，业务资格仍只接145；其余用于明确隔离的原机制播放消费者。发现六代表原模型虽已原生装载，但正式FightModel/FightModelSkill及五普攻Play未补，不能通过替换model125或只播放主动技能掩盖。

`prepare_representative_basics.py`只生成 `client/Library/GameCLI/HeroSystem/completion/fixes/representative-basics/config-plan.json`：6原FightModel+6原FightModelSkill、5原普攻FightPlay、2原FightProjectile。各原Hero的职业/列、原CD/InitCD/主动技能、原初始星图、原Speed分别投影；通用旧shortcut列使用中性值，实际属性由本人的HeroAttributes读取，不借别人的数值。未更改HeroResource或业务就绪开关。

|原英雄|原普攻Play|已成功原生报告的DisplayHeight|正式映射待补|
|---|---:|---:|---|
|132|30012（原已装）|1.33605587|Model/ModelSkill|
|152|2005202|1.42872393|Model/ModelSkill/Play|
|153|2005302|1.26949656|Model/ModelSkill/Play|
|155|2005502|1.17432714|Model/ModelSkill/Play/NormalProjectile|
|158|2005802|1.46087766|Model/ModelSkill/Play|
|161|2006102|1.72743928|Model/ModelSkill/Play/CurveProjectile|

几何取主Agent的成功 `resources-delegate-apply-02.json`，该作者以原Skeleton setup-pose bounds×原renderer scale量得；脚本逐个核现Skeleton.meta GUID一致，保留原模型bundle SHA/Container和报告SHA。原152/153 cast `ef_yx_1_attack`、hit `ef_yx_1_attack_hit` 已在FirstBattle；原155 hit `skill/e_skill_ms_pugong_mingzhong_1`、bullet `skill/e_skill_njjl_pugong_feixing_1` 已在RecoveredSkills。四复用项精确路径/prefab和meta SHA随资源request/delta记录，其中155两个原Container/CAB/GO/hash身份可在既有 `completion/resources/effects-source.json` 对应sourceIdentity复核。

仅缺的四原特效为158 `skill/e_skill_hero_20058_attack_01`、`skill/e_skill_hero_20058_attack_hit`，161 `skill/e_skill_hero_20061_attack_01`、`skill/e_skill_hero_20061_attack_hit`。使用原recover-assets/collect-effects、既有缓存和最小 `--request` 输入实际恢复4 bundle、29依赖到Library staging，无模型重采；尺寸/MD5/CRC/UnityCRC/bundle及source/import SHA全部保存在上述fixes目录的 `resources-delta.json`（SHA256=`b326978b93b38b30f5c936c30dfc088c3619a1171136b67f061bb5642caf3a51`），effects-source SHA256=`d87d27df1071caf1257a9a9741c564fbd91c1d9fba3a24e46e33251e2c084dc3`。计划准备未写Assets/Unity/Excel/共享representative-resources.json，由主Agent增量集成并保留其他consumer字段；修复仍须总第5轮正式复验。
