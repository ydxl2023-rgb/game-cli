# Q24 技能标题品质及断句 · 第五轮开发交接

## 依据与范围

- 重读项目规则、配置章节并复跑 development 索引。559 文件 stale，未更新基线。复核 development GamePlugin.ReadConfigFiles 按资源名反序列化、Excel 字段索引及本地 SyncText.Sync 只赋 Text.text 的契约。复用 UIRecruitCall 的原有品质色板、MiniwowRecruitCompletionSetup.BindCandidateNames 的原生字体与描边装配、MiniwowHeroPageSetup.Bubbles 的共用详情。未改框架、存档、招募时序、英雄持有或经济行为。
- 原 Zombie/UISkillDetailCom.Refresh 以 TbHeroSkill.Data(skillId).Quality−1 选择质量页，设置名称和等级。用 first-battle/fidelity/exact/decode_ui.py 直接解析原 hero_fui.bytes。SkillDetailCom 的名称 n3_qoak，其 GearColor 为控制器 0、kind 4，五页 0–4 依序为 #fff5e4、#4fec18、#01d0ff、#fe4ef1、#ffa627，描边均黑。原字形 HanYiJingKai、字号 36、描边 2。颜色与既有招募姓名五项逐字节相同。沿用已有有效的标题宽度，所有名称最多四字，恢复原字形、字号 54 和黑描边距离 3。
- 原 tbheroskill.Quality 的数值必须读 value，不能从枚举名字 Quality3 等取尾数。570 个导出技能版本按实际质量 2–5 依次 206、70、119、175。当前招募池 41 人的 123 个最高星槽为 51 绿、20 蓝、34 紫、18 橙。没有第 1 品质实用例，仍保留原页。

## 配置与验证

1. 主控执行 tools/quality-01-14/skill-config.py，在 Library/GameCLI/Quality/Q24/input 副本仅追加 HeroAbility.Quality 的 int 列。沿用 multi-party-battle/configure.extend_schema 的三行表头操作，改为一次整表回读。原生 UnityCliExcelService.DoSet 每次仅修改首个匹配，故使用同一 pwsh.exe 加载本项目 UnityCLI.dll、按 ExcelCommand 的 CLIClient.SendAsync /excel 逐稳定 ID 操作。plan.json 保留原件哈希、颜色及 ID，excel.jsonl 实核 1140 条请求成功，570 个键依次 dry-run、apply。脚本是增量原始证据，不在增列后重放。
2. 对同版 CommonText、Language、Scene、Task、Village 与增列前后 Hero，使用 config/bin/Debug/net8.0/e2cs.exe，DOTNET_ROLL_FORWARD=Major，参数 -i 输入目录 -o 输出目录 -f Config。basein 和 input 两次返回 0，生成 C# 与 JSON 分别仅 HeroAbilityConfig 变化。按键比较旧字段全等，原工作簿其它表、技能旧单元格全等，新增值 570/570 与原表一致。确认基线源表和两个旧导出与实装同哈希后，只发布 config/propHero.xlsx、HeroAbilityConfig.cs 及 HeroAbilityConfig.bytes。见 Q24/delta.json、basein.log、input.log 和对应隔离目录。
3. 用户界面沿用原有 BubbleName 的 SyncText 名称绑定，另由序列化 HeroSkillTitle 在同一 Text 上应用当前技能版本对应颜色。招募、英雄、首充、成长试炼、签到各自选中技能时同步，未改变 VM 或 Metadata 字段。原生标题绑定及其五个完整生成入口同步。主控停播后对 client/Library/GameCLI/HeroSystem/page.request 依次写 title-preview、title-apply、title-verify，每次等待 page.response。不要写裸 apply，裸命令会重建整个英雄页。

## 断句调查与未验项

原 SkillDescLabel2.title 为 UBB、字号 22、lineSpacing 7、AutoSize.Height。GTextField.autoSize 286–309 对该模式开启普通 wordWrap。UISkillDetailCom.FormatLevelDesc 不拆分百分比及星级条件，Refresh 只在后续各等级间加一个换行。570 条现有描述仅 1570101 三仙聚灵含原始换行，沉重打击、灼魂之焰、生命赐福不含人工换行。未发现禁止短语内断行的原件依据，未改描述、原有换行、字体大小或视口。当前正文为现有 UGUI 32px、lineSpacing 1、水平 Wrap、垂直 Overflow、ContentSizeFitter 与双 ScrollRect，和原字排存在差异。不能宣称百分号、星级末尾断行已消失。

独立验收请观察同一英雄不同质量换槽，关注绿色与蓝色是否切换、黑描边和四字标题边界。可对照英雄 125、127、128、145 的第 0 槽绿、蓝、紫、橙，按真实可用名单取样。另核长文实拖至四级，点逐字链接、返回保留滚动位置、重开归顶，核预览不改经济状态。未实际录到的品质、页面或语言分支不签。

## dev5a 生成后开发复核

主控 builddev5a 已结束，consoledev5a 错误 0，codedev5a passed、architecturedev5a 无 issues。title-dev5a-verify 的 5 页均 before=true、matched=true。逐份只读复核五份预制与生成前的主页面 Metadata 块 SHA256 一致。每个 skillTitle.caption 均与既有 bubbleName 的 Text 组件 fileID 一致，25 个 RGBA 值回算字节与原件 plan.json 全同。全部指向字体 GUID f0261b5b4ae2eb4498743adeb8b3e50d，字号 54，黑色 Outline 各一份，距离 (3,−3)。开发交接完成，实机由独立验收人审查。
