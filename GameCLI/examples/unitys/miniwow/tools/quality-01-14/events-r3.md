# Q16 招募候选详情 · 第三轮开发交接

限 UIRecruitCall 正常招募候选卡。Unity 由主控操作，以下静态检查不代替独立签收。

## 原件与实现

- Zombie/UICallHeroSpine.cs 84、130–140 在整张卡上绑定，检查当前 heroCfg，按 width/2 与 80 的内缩打开 Common/CommonShowHeroBubble。概率为零只改显示，不禁止查看。UIUtils.ShowArrowsBubble、UIArrowsBubble.Show 以实际目标中心选上下、限制横向位置、将箭头指向目标。UIArrowsBubbleView 仅背景点击关闭最上层。
- 用 audit_original_ui.package 只读解析 Hero 与 Common 原包。HeroCallMainPage 720×1560，heroSpine_0 至 2 原坐标 (22,700)、(249,700)、(475,700)，CallHeroSpine 223×360，heroGraph (109,273)。沿产品页的 1.5 倍和左中右三种锚点，以各 CandidateBody 顶部中心对齐原卡，整卡命中范围 334.5×540。不能将占满屏的 FirstCandidateVisible 等父节点直接用作点击区。
- UICommonShowHeroBubble.Refresh 从原 tbhero 前三项 MaxAttribute 取攻、防、生命，头框、职业与名字来自该英雄，技能从 tbherostarmaptoskilllist 的最高星取三槽。原 UIHeroHead.SetHero 使用 HeadIcon。原包 501×544、箭头 40×22。复用章节 UIChapterTask.HeroVisible 原生组件树及动态字段，保持本地化标题、格式、底图原切片。已改为独立全屏遮罩，沿用原件 80/360 内缩和箭头实际高度，按页面视口约束。仅实现英雄只读气泡范围，未新增 UICommonSkill 的下一级技能详情。
- development 漂移检查 559 项仍 stale，未刷新基线。复核 development 的 UIRewardEntry 复用时恢复数据、CommonText.Get 解析规则，以及目标 WidgetMetadataPrefabGenerator.GenerateAt、WidgetSpritePath.Prepare、UIChapterTask.ShowHero 和 PlacePreview。目标 CommonText.Get 为单参数，仍按章节做格式化。只在同一招募页加载头像等图片时维护请求引用，避免关闭后旧图回调抢占再次点击的卡，未复制 UISystem 开窗流程。

## 数据与原生资源

1. 满级满星按 HeroProgress.ReadBase 推算与原表 57 人均存在差异，TaskRewardDisplay 也只有 5 名最大值，故不在运行时推算。主控执行 candidate-config.py，在 client/Library/GameCLI/Quality/Q16/input 的 propHero 副本通过 tools/multi-party-battle/configure.extend_schema 增加一列 List<int> MaxAttribute，再由 UnityCLI 按稳定 ID dry-run、apply。原表 57 行属性顺序均 4100、4107、4101。只用于候选预览。该脚本为一次性增量留证，不在已发布源表上重放。
2. 同一份 Q17 后的 CommonText、Language、Scene、Village、Task 与两版 Hero，分别在 Q16/basein、input 运行 config/bin/Debug/net8.0/e2cs.exe -i 输入目录 -o 输出目录 -f Config。机器安装 .NET 10，使用 DOTNET_ROLL_FORWARD=Major。两次返回 0，所有导出 C# 与 JSON 对比仅 HeroGrowthConfig 变化，基线两份 LanguageConfig 和 HeroGrowthConfig 与实装一致，语言表工作表值不变。只发布 propHero.xlsx、HeroGrowthConfig.cs 及 HeroGrowthConfig.bytes。九张工作表旧字段、全部旧键值保留，57 条 MaxAttribute 与原值一致。见 Q16 下 excel.jsonl、schema.jsonl、backup、delta.json、basein.log、input.log。
3. 动态池 41 人和静态开场 60219 的 143、127、139 均在 UIRecruitCall 的 modelIds。41 人头框、职业图、三技能逐项存在，57 人最高星技能 ID 与原表一致。BlacksmithHero 的 HeadIconPath 在池内有 27 人为空，不能直接依赖。原 CharacterIcon/HeroHead 的 41 张均 upright，未裁切尺寸 226×226。原生入口优先复用现有 RawHead 与有效原尺寸头像，其余仅恢复原图元数据给出的 offset，右下不另加偏移。按 modelIds 同序保存地址到 candidateHeads，不改其它系统的头像选择。

## 生成与复核

主控在编辑态依次写 client/Library/GameCLI/HeroSystem/completion/recruit-candidate.request，内容依次 preview、apply、verify。逐次等同名 .response。预览在隔离副本上组装并检查几何，apply 通过 AssetDatabase 导入缺失图、保存单个预制、调用框架 Metadata 预览及生成，再按原逻辑补回多目标。verify 回读 19 个预览字段和实际 Sprite。首轮预览允许 matched=false，应用与复核应 matched=true。

- 点击 owner UIRecruitCall，依次 FirstCandidateClick、SecondCandidateClick、ThirdCandidateClick。确认 HeroName、PreviewHero、HeroTrade、HeroFrame、HeroAttack、HeroArmor、HeroLife、PreviewSkill0–2、PreviewLevel0–2 与本卡 ID 一致。点背景 CandidatePreviewCloseClick 关闭。不要点技能或内容区代替关窗。
- 显示身份取 SetCandidates 已绘制序列，沿用 RecruitEntity.GetCallCandidates 的固定、动态和冻结结果三条来源。1 倍与 3 倍都展示当前三人，倍率不是一次独立抽三人。倍率角标、已抽概率为零的占位不改变查看身份。结果页、轮转动画、门切换、其它弹窗期间禁用。更换池、结果或关闭均使旧请求失效。
- 分别核对首池、换池、倍率前后、付费后继续、已抽取卡、快速关窗重入。每次预览前后对照候选、已抽、余额、哨子、随机状态、收费和奖励回执。只读详情不派发抽取、刷新、奖励、消耗或所有权变更。

## 主控生成后只读复核

Quality 下 dev3f 的 build 表明编译等待结束，console error 为 0，代码与架构检查通过。candidate-dev3f-preview 预演成功、尚未匹配。apply 与 verify 均 ok、matched，十九项绑定完整。

- 用 qa2-core.json 核对 Git 原始预制 SHA256 一致后，逐条对照主页面 Metadata。76→95，原 76 项类型、目标 fileID 和组件 fileID 无一改变。popupCloseClick 原 7 目标，各 portrait 2 目标，candidateMultipleVisible 原 3 目标。新增四 Click、两 Visible、六 Sprite、七 Text 逐项为唯一目标，名称及组件所属对象均正确。
- 解码 modelIds 41 个小端整数，按位置比对 candidateHeads 与源 tbhero，41 个唯一图片 GUID。将原裁图按 offset 放回 226×226 透明画布，逐像素比较。新增 27 张的全部 RGBA 一致，复用 14 张有 26,268 个完全透明像素的隐藏 RGB 不同，所有可见像素差 0。未据此代签运行态。
