# MW-059 资源身份独立复核

2026-12-04，R，候选01。新增图标映射为 `tools/multi-party-battle/RESOURCE-MAP-recruit.json`；独立核验原始结果在 `client/Library/GameCLI/MultiPartyBattle/acceptance/resource-059-audit.json`。

|本次新增对象|原包身份|当前使用|独立结果|
|---|---|---|---|
|127个人碎片图标|CommonIcon包p5rgfp2d、FGUI q63lbk34im；确切源路径及atlas矩形/offset/original_size见映射|ResultPieceIcon按实际结果读取|源PNG、目标PNG与登记SHA256相同，目标meta GUID匹配|
|139个人碎片图标|同包q63lbk34in|真实重复139结果的31139图标|源PNG、目标PNG与登记SHA256相同，目标meta GUID匹配；当前画面确认对应139|
|143个人碎片图标|同包q63lbk34i6|143结果个人碎片图标|源PNG、目标PNG与登记SHA256相同，目标meta GUID匹配；当前143结果画面已确认|

映射逐项包括源assetId/sourceId/parentAssetId、包itemID及裁剪、`DefaultPackage_106.202611191278`、manifest SHA `eaa96b988119465bf172a0527f3317897e44348f53c03c4461aefb1d831996c7`、原bundle大小/MD5/CRC/SHA、serialized CAB及PathID、导出SHA与Unity GUID。R本次独立重新计算了导出与目标内容/GUID；复用了已安装/原始导出，不重新下载或重提取全原包。原bundle哈希/CRC为已有来源记录，不冒称本次重新读取原bundle字节计算过CRC。

此前正式21条招募导入记录 `tools/chapter-two/imports.json` 也逐项核对源内容→目标内容→登记SHA，21/21一致；独立原始表在 `resource-059-reused-audit.json`。包括三候选Calling的原裁剪/留边约定和人物资源，未用同名近似对象覆盖。场景/模型/材质/效果的大范围新增不属于059，本轮未宣称多人战斗所需依赖通过。

UI原分区、独立图块、结果职业和碎片绑定与当前画面共同复核，见UI-REVIEW-059.md。运行中无粉材质或缺图标，127/143/139身份与对应业务结果一致；仅导出存在不作为UI通过依据。

结论：059本次所需新增3图标与21项已安装复用资源身份检查通过。完整本批RESOURCE-MAP及多人角色、敌人、技能效果依赖仍待060/063候选，不因本结论视为全批资源验收完成。
