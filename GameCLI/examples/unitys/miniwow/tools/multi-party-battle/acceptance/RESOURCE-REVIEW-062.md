# MW-062 冻结资源核对

R独立只读核查候选02，32/32来源输出内容、目标文件SHA、注册SHA、目标meta GUID与台账一致；版本、manifest、包、序列化CAB/PathID、FGUI item及Unity路径/GUID字段齐备。原始逐项hash见 `client/Library/GameCLI/MultiPartyBattle/acceptance/candidate02-difference-resource-review.json`。候选01的31项资源审计及UI缺口保留，不改写历史。

Common透明原画布另存common_bg21_native，未覆盖旧packed资产；NPC依据CharacterIcon原item/atlas/crop/offset还原padding，原头像/品质/职业/空武器图均依实际控制页。根pivot以原组件block0字节核对，未将子pivot冒充根pivot。

本轮没有重下载或重新提取已存在的精确资源。包CRC为来源台账记录，本轮未重新从原bundle计算CRC。新增第32项是精确Common/shop_title_1、item zp4obk34j2、已安装GUID ab3395ea95ec16c4caaa93983f889482。独立实际运行读取已确认该背景被ItemTier按源嵌套消费，层级在文本之前、文案完整10级，因此D062-UI01关闭。资源审计与实际U1结构/画面分别核证。
