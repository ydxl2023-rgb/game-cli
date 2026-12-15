# MW-040 原表及消费者契约

本目录的 [逐任务矩阵](consumers.csv) 覆盖 5 天、15 组、85 个任务，记录原条件枚举值、参数形状和顺序、阈值、奖励、原跳转首尾、所需实际生产方及归属。它用于复核输入契约，不代表页面实跑。任务表中不存在于本活动 TaskField 的 ID 不会由数值区间补入，包括 90055。来源为产品 research/config-study/tables 下已提供的解码表，原方法根目录为 research/code-study/managed/decompiled/HotUpdate。

## 复现和结果

在产品根目录操作。首次创建源表沿用 tools/seven-day-sign/configure.py 的 openpyxl 整表生成方式。脚本不写现有共享 Excel，不启动 Unity，不生成 C# 或 bytes。共享表由集成者维护。官方安装必须在单一操作者下运行 tools/town/export-scene-config.ps1，其输入清单和双目标复制清单均需包含本单工作簿与五表。

```powershell
python -B -X utf8 tools/growth-trial/config/configure.py
python -B -X utf8 tools/growth-trial/config/configure.py --write
python -B -X utf8 tools/growth-trial/config/matrix.py
pwsh.exe -File tools/town/export-scene-config.ps1
python -B -X utf8 tools/growth-trial/config/configure.py --verify client/Assets/Data/Jsons/Excels
```

2026-12-15 实测源表校验、创建、矩阵及主集成导出后的只读复核通过。首次创建 config/propGrowthTrial.xlsx SHA256 为 295637ffad51bbdf28ff98a51881a95248256aa5bba008f0fd5db20eca27d425。工具最后一步比对五表全部数据、18 个固定文案、85 条 Task 的条件原值与参数、名称和描述、跳转及奖励、59 个去重引导节点、13 项道具的图标名、品质框与英雄引用、HomeFeature 的开放任务。初次增加节点对比时，直接用原 Navigation 字符串比对 9003002 导致工具误报。复核 MW-076 GUIDE.md 后按数字 Navigate 比对，9003002 与 9001002 分别为 60004 与 60002。没有改写原引导。正式 e2cs 仍由主集成负责，以上结果不代替编译及运行证据。

参考 development 的 GamePlugin.ReadConfigFiles、TryGetExcelFields 与产品同名方法都按资源名及 IConfigData.GetName/GetData 写静态表。产品还校验字段类型、缺表及重复表。遵循工具生成的 Excel.growthTrialSettingConfig 等只读字典，按数字 ID 取值，再按列表顺序迭代。源码漂移检查返回 stale，换行归一化未消除所有差异，未刷新索引。涉及的两个 GamePlugin 与实际导出路径已直接比对。

## 原字段到目标

- tbactivity.ID 的 TrialOfGrowth 值为 5。tbactivitybase[1003].MainId.MainId 为 5，对应 tbtaskorientedactivity[5]。后者的 ActivityType=1 是模板字段。tbmainactivity[6].Type 为 5，Icon 为 ui://Main/hub_button_31，对应 Home.Entries[105]。UIMainView 挂载 UIMainActivitiesCom，后者按 cfg.Type 打开 Activity/TaskActivityPage。表号、活动类型、入口 ID 与动态列表序号分别保存。tbactivity[5].Desc 为“七日签到”，与 Name 不一致，未用作成长试炼标题。
- tbfeatureunlock[1026].UnlockNeedCondition 只有 ChapterTask 61422，ShowPopup 为 true。ActivityProxy.RequestTrialOfGrowthInit 对应 zfoocs.TrialOfGrowthInitResponse 的 int day、long endTime、int mainId、dailyTasks、progress、giftPackage。固定原表未给服务端起止时间。采用本次批准的本地规则，领取开放任务当日为首日，DurationDays=7，单期不循环。第六、七天没有新增任务组。ShowHero=156，ShowRelic=0，TitleBG 与 BG 保留原路径。GiftTips、PopupTitle 为空，PopupRewards 为空数组，不从其他模板补礼包或权益。
- GrowthTrialTask 逐日保存 TaskField 原键及有序 TaskIDs，GroupIDs 指向 GrowthTrialGroup。UITaskActivityView.OnClickDayTab 按 tbtask.TaskName 分组，以每组首条原任务 ID 作数字关联键。组序按首次出现，组名按 tbtrialofgrowth 与 tblanguage 逐条核对。每组的 TitleTextID 关联 propCommonText 18400004～18400018。规则标题、正文、进度说明关联 18400001～18400003。其他任务描述与道具名称、说明使用 e2cs 原语言提取，生成字段为字符串语言键。不能把这些语言键作为固定文本显示。TaskProxy.OrderTasks 的状态顺序为可领、未完成、已领。
- 条件继续读取现有 TaskConfig.TaskConditionType 与 TaskConditionShape。ETaskConditionType 的生成整数可能与 SourceConditionType 不同。例 90001 的原 Login=1，导出枚举值为 47，61423 的原 ReceiveTrialOfGrowthReward=99，导出枚举值为 65。形状 Empty、OneParam、TwoParam、ThreeParam 的参数均为 int。合法负数与 0 必须原样保留。矩阵 sourceType 记录原值。tbtask.Reward 及 tbprogresstask 的两条奖励列表原 IdValue 为 int Id 和 int Num，目标沿用 int Id 与 long Num。13 种关联道具全部 AutoUse=false，31156、31145 分别为 156、145 的 HeroFragment，不直接授予英雄。
- OnClickGetBtn 调用 TaskProxy.TaskReceiveRequest，使用背包路径，成功返回 ReceiveActivityTaskRewards。主线 61423 的跳转 1055003、1055004 指向活动列表和任务行 GetBtn。导航完成、进度增加与阶段奖励不是该按钮的成功回执。主线 70001×10 来自主线 Task，不能并入活动奖励。不可提前打开第 11～14 章。核查时 TaskChapter[10].NextChapterID 为 0。
- GrowthTrialProgress 按 ProgressBarField 原顺序保存 ProgressItemID=83001、ProgressValue、BoxIcon、Rewards、HightConditionType、HightConditionValue、HightRewards。保留原 Hight 拼写。UIActivityScoreView.Refresh 读背包实际积分与 long highScoreValue，普通和高级分别比较自身领取位。ActivityProxy.RequestTrialOfGrowthReceive 把 int progressID、bool isEx 放入 id 与 highReward，成功才展示 dropItems 并按返回 progressItem.id 更新。PayAmount=12 的门槛不等于购买收据。没有付费认证就不能发高级奖励。

|progressID|积分|普通 31156|PayAmount|高级 31145|
|---|---:|---:|---:|---:|
|301|5|30|30|15|
|302|25|50|98|35|
|303|50|80|198|50|
|304|80|100|328|65|
|305|120|120|648|160|

## 合法前置和未就绪输入

每日任务积分合计依次为 38、30、28、28、34，总计 158。这是配置上限，不是实际存档。只靠登录组共 10 分，只能达到第一档。第 4、5 天招募、升星、装备与随机副本四组另有 42 分；需按真实生产方结算并逐项成功领取，不能把静态上限当作资格。原任务行 GoBtn 执行 JumpType。原 9014001 同用于采集和抢夺，9004001 末端为 TurfWar，9010001 末端为 StatueUpgrade，不能依据任务中文重写跳转。

圣印塔、领地、圣印强化与装配、竞技场的前置及归属见逐行矩阵。核对 tasks.json 的 78 条定义，未找到藏品和佣兵独立生产方工单。MW-040 保留对应条件的接入责任，待真实藏品持有、等级与品质数据及领地佣兵升级业务可用，再联验第 3 天两组与第 5 天佣兵组。不得把这些组改为默认完成，或留给 MW-078 用静态数值填充。MW-078 负责在合法章节前置满足后联验动态入口与按键、两条以上目标路径、活动收据和 61423 的主线观察。

## 展示英雄 156 的头像

原 tbhero[156].HeadIcon 指向 ui://CharacterIcon/hero_head_20056。原有 BlacksmithHero[156].HeadIconPath 为空，HeroGrowth 的半身图、全身图和碎片图标都不对应头像。新增 GrowthTrialSetting.HeadIconPath 引用 Assets/Data/Widgets/GrowthTrial/Images/hero_head_20056.png。未修改 Blacksmith。增加头像后的源表 SHA256 为 57ea7d11c999abf1410265baea91727b3d0497ae9779bf21dacbbdba6dd067a4。修改后需由主集成重新导表，并在原生工具导入时设为 Sprite。

- 原图与同名元数据在 extracted-resources/fairygui/CharacterIcon/HeroHead/hero_head_20056.png 和 .json，包 y9cg3f1j，item ppde13kg，atlas100。PNG SHA256 为 0fec17077bcfb829768c4538f9c434fe8606972fa3f6860c02d52ceb8c84473b。
- configure.py --write 在首次创建图片时把未旋转的图集矩形 [1627,1829,161,139] 按 offset [22,32] 还原到 226×226 透明原画布。脚本之后只读核对 RGBA 全部像素和尺寸，已有文件不同会直接报错。目标 PNG SHA256 为 1ed1f21f7cc0616526bdb7d0eb173e9c91f9277b779ce3177c6e6c8019fe22ca。

## 碎片获取途径

在头像字段之后，GrowthTrialItem 增加 int JumpID、JumpTextID，源表 SHA256 更新为 47381362735cc022f39ffd6f894cc510d90ff2e459c7faf10350cfca602a2283。实读 13 项 tbitem.Jump，仅 31145 和 31156 各有一项，均指向 9003001，Desc 为“英雄招募”，对应共享文案 18400056。其余 11 项原数组为空，两个字段都是 0。生成时遇到多条获取途径会报错，防止静默丢弃后续选项。英雄详情使用 UseEffect.HeroId，按 tbhero.ChipID 反查确认 31145 对应 145 圣光骑士、31156 对应 156 强袭牧师。源码未用任务编号推断跳转。复核工具同时检查第 19 项文案和新列，须在主集成重新导出后执行。
