# 第二轮开发交接（Q08、Q12、Q15）

2026-12-15。以下为静态开发检查和主控提供的原生回读。独立运行验收另记。本轮未自行操作 Unity、数据库或编辑 YAML。

## Q08 首开过渡

accept-w1.md 记录第一轮 20.125、20.167 秒先露空场景，20.208 秒三卡同现，重启后 113.208 至 113.250 秒复现。原版 UIEquipmentShopView.cs 164–197 先初始化界面再切主场景展示。产品原先资源准备完成后就先隐藏 HUD，首次打开窗口仍需异步加载预制。BlacksmithSystem.OnBlacksmithOpened 225–245 现在校验当前请求和实际窗口，刷新后才在同一回调发 HomeFacilityPresentationChanged(10008, true)，保留引导结果通知、失败及取消路径。未加延时或遮罩。复验时需逐帧看冷开和重启首开，确认 HUD 到三卡直接切换，图文同步，关闭恢复。

## Q12 五张原图切片

从 extracted-resources/assets/data/ui/atlas/common/common_fui.bytes 以 tools/opening/audit_original_ui.package 读取原始 scale9Grid。按左、下、右、上换算为 x、H−y−h、W−x−w、y，逐项与 tools/ui-polish/slice-borders.json 一致。

|Assets/Data/Widgets 下的图片|切片|SHA256 前 12 位|
|---|---|---|
|Hospital/Resources/common_bg_13_2.png|34 34 33 31|dcb8dfd48175|
|Hospital/Resources/common_bg_6_6.png|30 32 15 15|736f6cf77885|
|Hospital/Resources/common_bg_5.png|51 0 38 0|bf416ccfe97e|
|Blacksmith/Images/common_bg_11.png|75 60 68 56|a5e99be93f4a|
|Blacksmith/Images/common_bg_6.png|27 32 35 29|420ea8848e38|

MiniwowUiPolishSetup.ReviewBorders 在停播状态读取 Library/GameCLI/Quality/borders-request.txt，校验项目与五项唯一匹配，仅 apply 对差异 Sprite 单图调用 TextureImporter.spriteBorder 和 SaveAndReimport。独立入口不执行 RestoreHome 和全量导入。读取主控保存的 client/Library/GameCLI/Quality/borders-{preview,apply,verify}.json，三次 ok 均为 true，changed 分别 0、5、0。预览五项失配，应用与复核的 importer、实际 Sprite 均五项匹配。需独立复看共用图片在各处拉伸效果。

## Q15 预约提示

原版 UIEquipmentDealView.cs 346–376 直接构造休息、治疗两句。原有 92130115 仅表达正在前往，未找到既有整句。BlacksmithSystem.ExecuteAction 在出售预约成功后，按选中买家或当前英雄调用 IsInnServing、IsHospitalServing，沿用 HomeEquipmentPurchaseRuntime.Tick 的占用判据。无服务时仍显示正在前往，失败仍透传原返回码。未动预约、收费、死亡限制、自动出发、存档及释放。

|CommonText 别名|NumID|Language ID|原文|
|---|---|---|---|
|TEXT_BLACKSMITH_RESTING|4200121|1138702692|英雄正在休息，稍后会自动前往|
|TEXT_BLACKSMITH_HEALING|4200122|1300820000|英雄正在治疗，稍后会自动前往|

1. 主控通过 feedback.ps1 调 UnityCLI excel insert，在 client/Library/GameCLI/Quality/Q15/input 的 propCommonText.xlsx 副本中逐条 dry-run、apply，证据为 Q15 下各别名的 preview、apply JSON。插入第 3615、3616 行。该脚本为本次增量操作留证，不应在产品已更新后重放。
2. 沿用 config/bin/Debug/net8.0/e2cs.exe -i 输入目录 -o 输出目录 -f Config，分别于 Q15/basein → baseout、input → output 暂存。单独导 CommonText 会漏旧语言项，故两边都带相同只读副本 propHero、propScene、propTask、propVillage。propLanguage.xlsx 由原导出器生成。基线四产物逐字节等同产品。
3. 发布前以只读方式重扫表格实际单元格。CommonText 的既有工作表维度缓存偏小，使用 reset_dimensions 读取所有行，未改表头或缓存。两表旧行和值完整相同，分别 3614 → 3616、3559 → 3561 行。两份 bytes 解为 JSON 核对全体键值，CommonText 3585 → 3587、Language 3556 → 3558。仅增加上述两组映射。两份 C# 逐行比较各只插入一个连续区块，分别 2 行别名和 10 行语言常量及注释。
4. 只复制 config/propCommonText.xlsx、config/propLanguage.xlsx、client/Assets/Scripts/Config 下 client/CommonTextConfig.cs 与 language/LanguageConfig.cs、client/Assets/Data/Jsons/Excels 下两份对应 .bytes。逐文件回读 SHA256，详见 Q15/delta.json、backup、basein.log 和 input.log。未发布其余配置。

GameCLI verify code 返回 passed，见 client/Library/GameCLI/Quality/codeR2-trade.json。git diff --check 对变更代码无错误。仍需独立复验休息和治疗中各自的提示内容、完整显示、服务结束后的自动前往和单次结算，以及空闲与失败分支。
