# MW-062 冻结资源核对

R独立只读核查候选01，31/31来源输出内容、目标文件SHA、注册SHA、目标meta GUID与台账一致；版本、manifest、包、序列化CAB/PathID、FGUI item及Unity路径/GUID字段齐备。原始逐项hash见 `client/Library/GameCLI/MultiPartyBattle/acceptance/resource-062-frozen-01-audit.json`。

Common透明原画布另存common_bg21_native，未覆盖旧packed资产；NPC依据CharacterIcon原item/atlas/crop/offset还原padding，原头像/品质/职业/空武器图均依实际控制页。根pivot以原组件block0字节核对，未将子pivot冒充根pivot。

本轮没有重下载或重新提取已存在的精确资源。包CRC为来源台账记录，本轮未重新从原bundle计算CRC。资源31项成功不证明完整UI来源结构：已独立发现ItemTier的shop_title_1底图未被目标结构消费，故U1失败，需开发按原对象补齐并更新新候选资源map。
