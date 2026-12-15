# R4 详情箭头开发交接

## 范围与依据

QA3 门口六次预览均有朝上三角悬在窗下。独立读取原 common_fui.bytes、hero_fui.bytes 的组件及 FairyGUI UIArrowsBubble.RefreshPosition 105–134。CommonShowHeroBubble、CommonItemBubble、SkillDetailCom 使用 m407bk34q3，flip=2，锚定枢轴 (.5,.2)。HeroAttrDescBubble 与 CommonDescBubble 对应枢轴 (.5,.24)。40×22 PNG 自身朝上，首行到尾行不透明宽度递增。原组件在图片纵翻的基础上将上面板箭头旋转 0°、下面板箭头旋转 180°，指向被点目标。原包标签说明类型采用同图 CommonDescBubble 的 .24 枢轴。

development 索引本次 559 项扫描仍 stale，未刷新基线。复核 development/Assets/Editor/GameCLI/ShopVisualRepair 的预制隔离保存及 finally 卸载、产品 MiniwowUiPolishSetup.ReviewSlices 的请求和身份校验、MiniwowExploreWorldSetup.Preview 的已还原 itemArrow 与 UIExploreRewardPreview 的定位。继承原生编辑器资产流程和现有 VM 引用，未增加资源、组件、运行时扫描、业务事件或数据配置。

## 改动与边界

- 在既有 MiniwowUiPolishSetup 增加 SetPreviewArrow。沿用探索页原生 RectTransform 的 scale=(1,−1,1)，将源枢轴比例写至 Unity 纵翻前的 pivot。以高 33 为例，.2 时上面板的 y 范围为 [−26.4,6.6]，下面板旋转后为 [−6.6,26.4]。.24 则向外 25.08、向内 7.92。无需重做 PNG。
- 章节、每日道具、英雄和医院材料制作入口恢复该设置，活动和招募从现有组件克隆。英雄/三活动的说明箭头改成绕正确枢轴旋转，不再把纵翻覆盖成正缩放。位置取面板边缘和实测箭头高度。医院材料沿用上下锚点并把枢轴落在面板边缘。UIRecruitCall、VMRecruitCall、MiniwowRecruitCompletionSetup 未由本人修改，新增技能与链接两枚由招募负责人处理。
- 限定增量共 8 预制 24 枚。章节英雄和道具 2、招募英雄 1、首充与签到及成长各 5、英雄详情含材料 4、每日道具 1、医院材料 1。探索页已正确。旅店及医院短缺提示为 33×18 的 MaterialTail，已纵翻。每日奖励箱另用 CommonShowRewardListCom 的 common_icon_5_8、枢轴 (.5,1)，源底图从 y=17 开始，现有额外门槛补偿，未将这里的通用道具几何套用到奖励箱。
- 主控停播后依序写入 client/Library/GameCLI/Quality/arrows-request.txt，单词 preview、apply、verify。每次保存同目录 arrows-result.json 后再发下一次。脚本先核全部目标的组件数量、父子角色和图宽高，只有 apply 对有差异的预制执行 LoadPrefabContents/SaveAsPrefabAsset/UnloadPrefabContents。禁止全量重建。若重建招募，使用修复后的章节英雄面板并再验 verify。

## 开发检查

指定十份代码 git diff --check 无告警。首次全工程 verify code 唯一 error 为并行修改中 UIRecruitCall.cs 603 行过长，已通知其负责人。UIHero 897 的 OX020 为既有 ShowSkill 无技能则返回 false。最终原生与编译结果以主控记录为准。需独立核上下两方向、边缘对齐、材料/技能锚点、点穿和关窗，无实机代签。
复跑同一工程 verify code 已 passed，无 error。
读取主控保留的 arrows-dev4b-preview、apply、verify，三次 ok 均为 true，各 24 行，差异依次 24→24、24→0、0→0。只读扫描当前两份 common_bg_13_3 GUID 所有引用，均已纵翻。
