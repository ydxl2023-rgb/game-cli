# 原call=1勾角标增量

2026-12-07。M要求本次消除仅显示0.00%的临时差异。`zero-state-display.patch`基于已经合入的`probability-display.patch`，仅修改UIRecruitCall、VMRecruitCall、MiniwowChapterSetup三个文件；git apply --check已通过，未修改正式Assets或操作Unity。

原`UICallHeroSpine.probability=0`令callCtrl=1，源`source-controller-states.json`精确显示：probTxt只在call0；call1展示n20/common_bg_4与n21/common_icon_4_0。没有新增原创文字/视觉。两个Sprite及meta已经在`Assets/Data/Widgets/Recruit/Call/`，本增量直接复用；资源哈希见ZERO-STATE-RESOURCES.json。

|原节点|原坐标/尺寸|1.5倍目标|
|---|---|---|
|probTxt|左上75/325，72×34，中心111/342|复用既有RectTransform，不改坐标/尺寸/字体|
|n20/common_bg_4|左上72/−6，80×80|新显隐容器左上相对现probTxt中心−58.5/+522，容器与背景120×120|
|n21/common_icon_4_0|左上91/11，47×39|容器内28.5/−25.5，70.5×58.5|

容器复制各自probTxt的当前锚点、归同一父节点，pivot左上；背景和勾各左上锚点/pivot。沿用原页面当前居中适配，因此2400高时仍随同一候选文字移动，不重做布局。新图关闭raycast，不新增输入控件。每卡仅3个新节点：一个容器和两个Image，重复制作复用既有节点而不叠加。

VM在原29字段末尾再追加3个SyncVisible bool，总32；调用同一实体实际概率得到bool。零概率对应原勾容器显示、probTxt空串（视觉等同隐藏，Text本身不拦点击）；正数隐藏勾容器并恢复原F2百分数。未修改抽取、费用、提交、收据、实例清理或新英雄表现。

M在GameCLI目录最小合入：

```powershell
git apply --check --ignore-space-change examples/unitys/miniwow/tools/recruit-starter-fix/a/zero-state-display.patch
git apply --ignore-space-change examples/unitys/miniwow/tools/recruit-starter-fix/a/zero-state-display.patch
```

编译后在目标client目录，通过既有MiniwowChapterSetup.Poll调用同一原生作者。安装版CLI call仅支持Play，禁止用它绕过Stopped资产制作要求。先提交计划：

```powershell
Set-Content ../tools/chapter-two/install.request call-probabilities-plan
```

等`../tools/chapter-two/install-result.json`的operation为`call-probabilities-plan`且ok=true、核对details后，再提交`call-probabilities`到同一request；等结果operation对应且ok=true。apply内部正式Metadata Generate dry-run→apply，只保存原UIRecruitCall prefab。M已实际验证32/32绑定、GUID不变；原错误CLI命令留于TOOL-FAILURES。

此增量取代MECHANISMS中第一阶段仅0.00%的临时表现边界；最终候选不再把该差异当批准项。M/R须检查初始139单一概率+两勾、两未取均50%+一勾、旧档只缺127100%+两勾、集齐后3×33.33%无勾，以及切换/确认/关页重开/重启。Source/VM绑定检查、真实几何/录屏及Inspector结论仍由M/R提供；A仅做源码和patch检查。
