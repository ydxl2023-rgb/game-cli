# Q16 招募技能二级 · 第四轮开发交接

## 原作与本地对应

- 复读 Zombie/UICommonShowHeroBubble 46–52、UICommonSkill 45–91。原列表 Skills 的 CommonSkill 是 170×180，按 0.7 缩放，列表顶部 377。实际点击传最高星技能和候选英雄 ID，方向默认 Up。原详情内图标不重复响应，UIArrowsBubbleView 的背景仅关顶层。
- UISkillDetailCom.Refresh、BuildSkillChain、GetHeroSkillLevel、FormatLevelDesc 与 UIUtils.OnClickTxtDescLink 共同决定姓名、当前等级、按版本排列的两段说明和链接。原作先找链首再遍历 NextLevelId。产品沿用 HeroCard 177、UIHero.ProjectSkill 及 HeroEntity.ReadSkills，在所有星级逐项去重、按槽过滤、按级升序。前轮按原表核过 41×3 链均一致，本轮重新按招募 modelIds 验证每链末项等于最高星相应槽，每项 UnlockStar 等于其首次出现的星级。67 个带 href 的版本涉及 12 种键，均有 HeroDescriptionLink 和 Language 值。
- 复用目标 UIHero 的 SkillBubbleVisible 和 LanguageExplanation 实际控件树。两段原生 ScrollRect、Viewport、ContentSizeFitter、HeroDescriptionText 保留。后者在文字网格中记录可见字形，过滤遮罩和拖曳，回调原 href 与实点。技能和解释首选向上，空间不足时沿用 UIHero 方向回退，适应产品视口。链接定位按产品点击字形，原作以第一段链接矩形上边中心为锚。原章节卡片箭头另由公共修复维护，本次两个新箭头对应 pivot (.5,.2)、(.5,.24) 和负 Y，运行时只改旋转与位置。保持既有 UIHero 技能面板外观，未另造品质皮肤或第二套详情美术。
- 延续上一轮已读的 development 与目标 Widget 机制。漂移检查 559 项过期，未刷新基线。仅修改 UIRecruitCall、VMRecruitCall、MiniwowRecruitCompletionSetup，未操作 Unity、库、源表或手写 YAML。UIRecruitCall 沿用已准备好的图片和实际展示的英雄 ID，按 projection.growth 读取持有星级，未持有按 0。每级依据原件用已学 #5d4e32、达星未学 #271f10、未达 #968565、门槛 #b00000，后续说明每级相隔一个换行。池替换或结算时原 ClosePopup 一并清理各层，不调用抽取、升星或交易。

## 原生增量和验收要点

主控编译后沿用 client/Library/GameCLI/HeroSystem/completion/recruit-candidate.request，逐次写入 preview、apply、verify，等对应 .response。预览在隔离副本检查，应用只保存 UIRecruitCall 并经 WidgetMetadataPrefabGenerator 预演和生成，恢复五组既有多目标。预期 19+13 共 32 个候选相关字段，整页 108 项。原生增量为三枚透明按钮及两个独立遮罩，不改英雄管理页和原件。

1. 打开任一候选，用 PreviewSkill0Click、PreviewSkill1Click、PreviewSkill2Click 逐个查看。核 BubbleVisible、BubbleName、BubbleIcon、BubbleLevel、BubbleDescription、BubbleNext。InitialEffect 与 FollowingEffects 分别可滚动，内容不足时不应强制滚动。切到新技能时两段回顶。
2. 首池 143、127、139 中，139 的第二槽首级和第三级均有 Buff_12 充能，第一槽首级也有。拖动不应误开，点击可见字形才开 LinkVisible，检查 LinkDescription。点面板空白或详情图标不应关窗。
3. 点击每层面板外的透明区域，依次 LinkDismissClick、BubbleDismissClick、CandidatePreviewCloseClick。关闭解释保留两段滚动位置与英雄，关闭技能保留同一候选，最后回到原招募页。核候选与已抽状态、所有权、余额、哨子、随机状态和回执均未改变。无链接的技能不应出现第三层。

## dev4b 生成后只读复核

主控 builddev4b 等待编译完成，consoledev4b 为 0 错误，codedev4b passed，architecturedev4b 无 issues。candidate-dev4b-verify 返回 ok、matched、expected 32。以应用前原始主页面 Metadata 留存值比对，95→108，原 95 个类型、目标与组件 fileID 全相同。13 个新增绑定各有单个同名目标和对应组件，五个 SyncClick、两个 SyncVisible、一个 SyncSprite、五个 SyncText。三枚箭头 Y 缩放均为 -1，heroArrow 与 skillArrow pivot 为 (.5,.2)，linkArrow 为 (.5,.24)。此为开发自查，实机交由独立审片。
