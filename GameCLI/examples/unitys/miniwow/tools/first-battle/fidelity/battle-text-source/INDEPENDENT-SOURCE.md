# CommonBattle 飘字独立源码审查

2026-12-02，acceptance_final4。纯离线机制审查；没有操作 Unity、修改 Assets/config 或验收实际飘字呈现。**支持按原 BitmapFont、原轨道、独立 UI 时钟和短组件池恢复；以下相位、位置及采样边界必须保留。不能据本报告宣布逐帧一致或整个目标完成。**

## 证据范围与可信层级

实际 HotUpdate 反编译方法：`Battle/BattleUtility.cs`、`BattleCharacterEntity.cs`、`BattleHeroEntity.cs`、`BattleMonsterEntity.cs`、`BattleScene.cs`、`Dungeon/GroupBattleGameMode.cs`、`GroupBattleController.cs`、`Zombie/UIManager.cs`、`UIUtils.cs`、`MTimers.cs`。实际 UniTask 的 WaitWhilePromise.Create/MoveNext、PlayerLoopRunner.AddAction/RunCore 也已阅读。

实际 Common/CommonBattle/GroupBattle 原二进制包均独立核对 SHA256 与 source.json 一致，版本7。独立 BE reader 从实际 Common 包取出原 BattleFont raw buffer，再解码18glyph，逐字段与 source.json 对照；raw660bytes，SHA256 `78a21733a3a464013093ea745464e0d10c469da3b43e4a0aa62b4f2cd39c4e44`。没有仅凭清单宣称已核查字体。

FairyGUI BitmapFont/TextField/GObject/GearColor/UIPackage 的公开 reader 是解释器契约，**不是已恢复原游戏 FairyGUI.dll 的同版本源码**。本轮另下载公开 Transition/GTweener/TweenManager/EaseType/EaseManager/GTextField/GLabel/NTexture，逐方法阅读；URL与内容 SHA 保存在 `independent-public/provenance.json`。原有公开 reader 来源仍保存在 public-reader-provenance.json。依赖公开默认值的结论与实际游戏调用事实在下文分开。

development 漂移检查实跑返回 stale；原始结果保存在 independent-audit/development-drift.json，未刷新基线、未修改其文档结论。该全工程基线有多处历史变化；本轮按实际原游戏方法和已保存公开方法审查，没有把 stale 总索引冒充已逐文件复核。共享规范、源码学习 README/FRAMEWORK 和 battle development/acceptance 约定适用。

## 1. 飘字不应乘 GroupBattle 倍速

实际 `GroupBattleGameMode.HandleNotification` 从 speeds[1,1.5,3] 取值，只写每个 GroupBattleController.LocalTimeScale。实际 BattleScene.OnTimeScaleChanged 只更新自身登记的 DOTween sequences、BattleEntity 和 ParticleObject；未遍历、登记或设置 CommonBattle 的 FairyGUI Transition。

实际 `ShowTextComponent` 只调用 `GetTransitionAt(0).Play(OnComplete)`，没有给该 transition 设 timeScale。ShowDamage/Heal 由受击/治疗方法 `Forget()` 发起，**主战斗不等待飘字完成**。因此当前实现应保持飘字 UI 速率1，战斗变速影响触发的密度，不能再把数字1.458s除以战斗倍速，也不能把它塞入战斗 sequence 等待链。

公开 Transition 构造器明确 `_timeScale=1`、`_ignoreEngineTimeScale=true`；PlayItem 把两者传给 GTweener。公开 GTweener._Update 在该默认下使用 Time.unscaledDeltaTime，再乘自身 timeScale。其开头还存在 smoothStart 的首帧 delta clamp；这不是已恢复原 DLL 的实现证明，不能把新公开版本的首帧 clamp 数值强加成原游戏事实。**采用 unscaled UI 时钟/timeScale1 有调用链和公开契约依据；原 DLL 精确 update phase 仍未恢复。**

Unity AnimationClip 只提供轨道资产。若用 Unity Animation/Animator 默认 scaled update、战斗 clock 或 Time.deltaTime 驱动，即使 state.speed=1，也不等同上述 UI 时钟。应明确用独立 unscaled elapsed 采样/推进，关闭页面后停止。这个结论只针对飘字：实际 UIGroupBattleHeroInfo 对若干头像 transition 显式设置 ignoreEngineTimeScale=false，不能泛化成所有战斗 UI 都忽略 Unity 时标。

## 2. 触发、类型、文案和颜色

| 实际方法/输入 | 原机制 | 实现注意 |
|---|---|---|
| ShowTextComponent(name, worldPos) | await UIManager.ShowComponent(name,textLayer)；外组件 SetPivot(.5,.5,true)；xy=GetUiPos(worldPos)；Play 第0轨道并在完成时 CloseComponent；touchable=false | 外组件30×30是投影锚点；内 title 和外锚点是两层，不要只留一层并随意居中。 |
| ShowDamageText(value,crit,attackType) | value==0不生成；crit决定独立 Damage_Crit 组件；title=FormatNum(value)；Combo→type1、Counter→type2、其余→type0 | 伤害数值来自 Health+Shield_Value 的 changeValue，通常已带负号。若目标报告 amount 是正数，仅在显示边界转负，不改变战报/血量。 |
| Damage 的颜色 gear | type0=(254,63,63)、type1=(84,212,159)、type2=(255,219,30) | 颜色依据真实 attackType，不依据英雄/怪物、攻守阵营或 heroAttacked 布尔值。源字形可 tint；保留贴图自身边缘和颜色乘法。 |
| ShowHealText(value) | 始终 `+`+FormatNum(value)，没有伤害的 value!=0检查 | +0分支与0伤害不同；Heal 的 crit参数没有传给独立暴击字体组件。正常治疗色=(145,220,64)。 |
| FormatNum | <10000取long字符串，保留符号；更大值按实际语言表万/亿/兆格式化 | 不用额外手写缩写规则冒充来源；18glyph中确实包括相关汉字和小数点。 |
| Evade | Hero/Monster 的 Evade调用 ShowBattleText(GetTextPos(),1) | 原 Common controller的 selectedIndex1是pageId7，指向 shuzi_shanbi；不要把 HitType enum 数值当这个页面索引。 |

当前报告没有 crit/combo/counter 标志，故只能选择普通 Damage/type0。**heroAttacked=false 不表示 Counter。** 缺元数据时不能凭动画方向或颜色补造机制；今后增加这些语义应有真实冻结战报字段。

Damage child 未声明 outline 宽度；colorGear 中黑色 stroke 值本身不能证明开启描边。不得额外加 UGUI Outline/Shadow 造成双重边缘。

## 3. 世界位置是触发时快照，且含随机偏移

实际 `BattleCharacterEntity.GetTextPos` 先取 `textPoint.position`，再加世界 x∈[-.25,.25]、y∈[0,.3] 的 Random.Range。`ShowTextComponent` 接收的是这一 Vector3 值，await 组件后投影这个快照；不会在数字生命周期中跟随移动角色，也不是 await 后重新获取 Text Transform。

实际 Text 来源是 model Transform 子节点，不能用统一 displayHeight 或中心点替代。native-inputs.json 的8model与当前 FightModelConfig SHA `4999a2fe5ae2fa0e35540a6f0c76dd01370e20af95aa9ec1f613a9d2b1bfd52b` 对应；独立核对原 prefab SHA、model-points 数据和对应点如下：

| modelId | 原模型 | Text根空间(x,y) |
|---|---|---|
|125/129/133|hero_20025/20029/20033|(0,1.4)|
|30001|moster_1_yezhu|(0,1.0)|
|30005|moster_33_heilang|(.038,1.0)|
|30006|moster_5_chailangren|(.092,1.3)|
|50001|moster_3_chailangren|(0,1.4)|
|30003|moster_37_zhizhu|(.038,1.29)|

这些被选 Text 都是原 prefab 根的直接子节点；本轮另独立跟随8个实际 prefab 根的Transform path ID和Text.m_Father核对了原GameObject/Transform链，保存其源文件SHA。英雄提取目录各有两个同名Text，必须按实际父链选取，不能按名字取第一个。model_points.py 对一般旋转链的简化不构成任意骨骼链矩阵工具。运行时仍须通过实际模型根 TransformPoint/等效矩阵应用根缩放、朝向与位置，再在世界空间加原随机偏移。不能把模型内部 Spine 子物体的1.053scale机械乘给它的兄弟 Text 节点。

原 GetUiPos 根据 battleUI尺寸、camera位置/orthographicSize 计算，y朝下；原 GroupBattle 是单相机+三段world Y，SceneScaleY5.1是各lane裁剪高度。目标分lane相机 ortho2.55与5.1世界高相容，但这是产品 viewport适配：必须把每个实际lane viewport投到它的UI区域，不能使用整屏高度/2.55。相机/viewport、Canvas缩放只转换一次；世界随机偏移和UI轨道位移不是同一种单位。

随机应保留。为复测可记录实际随机样本或固定诊断种子，但不能在产品中倒推某个视频像素位置并称复刻了原随机序列。

## 4. 字体排版与原atlas采样

实际 rawfont：ttf=false、canTint=true、resizable=true、hasChannel=false、size36，18glyph。raw各glyph advance=0和width/height=0不是渲染尺寸0；公开 UIPackage.LoadFont 非TTF分支用原图宽补advance、用sprite crop/offset生成glyph尺寸，并确保lineHeight≥fontSize。数字及加减advance28，小数点/冒号20，万/亿/兆/天38；lineHeight36。原裁剪偏移必须保留，例如数字1原canvas28×36，实际crop19×34、offset(5,1)，不能把19当advance或重新居中。

公开 BitmapFont.SetFormat 给30号文本 scale=30/36。GetGlyph 将每字advance和lineHeight先 RoundToInt；DrawGlyph 的crop坐标/宽高乘scale保持浮点，不应把图形宽度也强行取成advance。Unity RoundToInt 在恰好半值取偶；不是每一步全Ceil，也不是先把全字符串宽度乘比例再统一四舍五入。

TextField 的GUTTER_X/Y均2，即每侧2、总共4。正常单行非空文本宽为：`Round(Σ每字已Round的advance + (n−1)*letterSpacing +4)`；高为行高+4。Damage/Heal font30、letterSpacing−4，因此−888=84×34、−5=46×34、+12=65×34；Crit font32、letterSpacing−3，−88888=139×36。四个独立数值复算均通过并保存在 source-input-verification.json。居中缩进在公开 TextField 中是int截断；auto=Both时垂直yOffset=0，不能再居中添加一层行高偏移。

原 build_atlas 的256×256输出18crop均与原glyph PNG逐字节RGBA一致；本轮还独立核对这些crop与原2048×2048 Common atlas位置逐字节一致。**这只是离线输入检查，不是 Unity glyph mesh/材质/呈现通过。**

独立发现256透明padding版本未保留原rect外1px邻域：各glyph边环都存在RGBA差异，例如数字1外环alpha最大112。公开 NTexture constructor/GetUV 直接使用rect四角，无半texel inset；双线性在边缘可能读取该邻域，不能以核心crop相同证明采样相同。原GPU filter细节尚未恢复，不把这种可能差异冒充已测到的视频缺陷。

实现端随后选择使用原 common_atlas0.png和原glyph rectUV；native-inputs.json已独立核对原atlas SHA、18原rect RGBA，并保存 frozen-native-inputs.zip。这保留了实际邻域，避免重打包人为改变边缘。不要再改成sprite tight UV、给glyph补描边、半texel收缩或重复使用Canvas scale。原 atlas输入仍需正确的Y/UV翻转、纹理导入与实际mesh验证。

Dodge已独立核对原 commonbattle_atlas0.png256×256、rect(94,70,61,33)、offset0、原尺寸61×33与原 shuzi_shanbi.png 的RGBA一致。原 BattleText_Common 的loader容器100×50、pivot(.5,.5,true)、align/vertical=Center、fill=None、auto=false，因此图形保持61×33居中，**不能拉伸成100×50**。它使用自己Common轨道，而不是Damage数字轨道。

## 5. pivot、resize和Play后的初始相位

外组件由 ShowTextComponent 改成pivot(.5,.5,true)，其xy就是投影锚点。内Damage title为pivot(.5,.5,false)，源XY轨道设置的是逻辑左上角；公开 GObject.HandlePositionChanged 的实际pivot位置是 `(x+W*.5,y+H*.5)`。把两层改为UGUI中心pivot时，相对于30×30外组件中心应为：`(nativeX+W/2−15, −(nativeY+H/2−15))`，然后统一做必要的设计单位转换。不能把(nativeX,nativeY)直接当anchoredPosition，也不能统一按最终字符串中心替代原左上轨道。

**公开实现的t0轨道同步写入，不等下一Update。** 调用链为Play→_Play(delay0)→OnDelayedPlay→InternalPlay；每个PlayItem建tweener后立刻Seek(_startTime=0)；Seek直接Update，delay0时开始并调用OnTweenStart/OnTweenUpdate→ApplyValue。即ShowTextComponent返回前，Damage的XY已为(−32,−1)、scale.3、alpha0。之后ShowDamageText才赋title；GTextField.text→UpdateSize→GObject.SetSize默认ignorePivot=false、pivotAsAnchor=false会把logicalXY减去pivot×尺寸增量，保持当时中心。

因此fresh authored84×34实例的t0中心x为−32+42=10，扣外组件15后是投影点左5；不是原静态x−27对应的中心。赋新title时应保留这个**已采样t0之后**的中心，下一次XY采样再用动态W/2转换。复用实例已有上次Wprev，不应无依据强制每次恢复84×34；ShowComponent没有显式重置title/size，原引擎GComponent.OnShow具体体未恢复，不能保证它是否另做重置。该池复用相位应诊断观察，适配差异需说明。

原绝对scale轨道会覆盖初始scale，不是再乘静态.75。例如Damage .3→.1→.5→1.2→.55→.75；不要先把glyph全缩.75，再把这组值乘第二遍。公开版本t0 Seek、字体size更新和首帧smoothStart提供机制依据，不能自动证明目标legacy Animation的Update/LateUpdate采样相位等同原版。

## 6. 动画轨道与完成时间

| 组件 | 首条in轨道总长 | 主要原轨道 |
|---|---:|---|
|Damage|1.45833337s|XY(−32,−1)→(−32,−13)，0–.4166667；之后保持；1.0833334–1.4583334到(−32,−54)。alpha0→.5(.2083333)→1(.5)，到1.0833334后淡0；scale最后.75。|
|Heal|1.29166672s|XY(−26,11)→(−28,−35)，0–.1666667；scale0→1.5(.1666667)→.75(.2916667)；alpha到.2916667为1，.9583334–1.2916667淡0，XY到(−29,−65)。|
|Damage_Crit|1.25s|独立图标/分组/字体32，含ease30/26/20，不是normal轨道简单放大。当前无crit数据不应执行。|
|Common（含Dodge）|1.45833343s|自身loader轨道，不等同Damage数字。|

Damage/Heal所核对的tween ease5在公开EaseType中为QuadOut，公式`−u*(u−2)`。使用SourceEasing解析原枚举；Unity AnimationCurve默认平滑切线并不自动等于这个函数。Damage/Heal的二次段可用正确Hermite端切线精确表示，或直接按来源函数采样；若用离散烘焙必须披露误差，不能称原连续曲线。Crit的Back/Bounce/Circ等不能统一当QuadOut或普通Hermite处理。

保留同轨道的停留区间、每段局部时间、t0 instant items及source顺序；不能把整段都线性上浮/均匀淡出。完成回收以该组件原轨道结束为准；Heal不是1.458s。原options2在公开Transition中表示禁用自动离台停止，不能误解成自动播放两次；Play(callback)本身播放1次。

## 7. 组件池和两个异步guard

实际 UIManager.ShowComponent **先** `await WaitWhile(loadPackageMutex).AttachCancel()`，然后按完整name查FIFO Queue。

- 有闲置实例：Dequeue→IsInPool=false→OnShow(values)→加入root，返回；只有第一guard。
- 无闲置实例：再await LoadPackage(package)。LoadPackage **在cached包检查之前**也先WaitWhile同mutex；然后CreateObject→命名→OnShow→加入root→登记componentsList，返回。每次池耗尽的新实例都经过第二guard，不只是整个游戏第一次。
- 原BattleUtility.Init已加载CommonBattle，因此常见新实例是cached-package分支；真实mutex繁忙/冷包/图集加载不能用固定帧数包办。

实际UniTask WaitWhile.Create不内联predicate，先AddAction；在PlayerLoopRunner运行期间增加的inner wait进入waitQueue，下一轮才处理。因此是“一次/两次queued guard”，**不恒等一帧/两整帧**；外部调用恰好在该Update前后、原PlayerLoop顺序会改变可见起点。目标一/二次yield是明确相位适配，需运行对齐，不能冒称已恢复原frame phase。

CloseComponent立即OnHide并设IsInPool=true，防止重复close；仅加入preRemove列表。到MTimers.Add0的RemoveComponentsImmediately时才按name Enqueue并RemoveChild。完成同一调用栈中不能直接入闲置池让另一数字立即借走。Add0并不从已获源码保证总是一整帧；“下帧回池”是目标可审计适配。

原池是每name的FIFO；每2秒ComponentGC对闲置count>3的队列删一个。**3是闲置回收阈值，不是活动并发上限。** 不能3路或快速攻击时抢占、覆盖仍在播的数字。主战斗不等待飘字，所以并发重叠是正常行为。

实现端已选择页面内、按name/style的FIFO Queue，隐藏retire后延迟入队，避免Unity ObjectPool默认LIFO顺序差异；这是替代原全局UIManager池的必要UGUI页生命周期适配，不能另起全局资源/UI管理器。页关闭时清理活动、pending及retiring对象、停止动画/协程；完成回调只能归还原租借对象，不能把已复用对象/新页面回收。原ShowTextComponent本身没有把BattleUtility.CT显式传给ShowComponent，不能直接复制原代码并据此宣称满足产品的快速重进旧回调要求。

## 实现端需要验证的边界

本轮通过的是原始输入/源码机制审查：18rawglyph、18原atlas核心与重打包核心、4排版数值、8model Text映射、Dodge原图/loader/controller路径。独立审核保存在independent-audit，相关源与数据有冻结ZIP，失败的工具假设也保留说明。

实施后的Unity复验仍需覆盖：1/2/3位数字及加减宽度、normal与Heal原轨道关键时刻、战斗倍速变化而数字寿命不缩短、同style并发导致pool miss、复用不同宽度的初始相位、零伤害/零治疗、Dodge不拉伸、触发位置快照/随机范围、页关闭及快速重进后的pending/完成回调清理。当前没有这些新实现的Unity呈现通过证据；原CurveSampler、完整攻击受击/VFX以及整个目标仍未完成验收。

追加CustomEase审查见 INDEPENDENT-CUSTOM-EASE.md：公开方法确实选上界后向下一段外推；连续native curve不能自动保留其小跳变。最新保存的native最终Sample输出（三组件各1001点）经独立公开算法复算满足.001界限；该离线通道检查不替代上述真实Unity呈现验收。
