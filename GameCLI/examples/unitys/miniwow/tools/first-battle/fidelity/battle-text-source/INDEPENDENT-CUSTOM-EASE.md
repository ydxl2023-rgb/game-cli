# CustomEase 区间选择与最新 native sample 独立复算

2026-12-02，acceptance_final4。纯离线，未调用 Unity、未修改交付。检查公开 CustomEase.Create/Evaluate、GPath.Create/GetPointAt/onBezierCurve、实际 MiniwowBattleMapSetup.Ease、NumberSetup.BuildClip、BattleNumberIndicator.CustomMotion.Apply/Sample，以及开发端保存的最新 native-audit.json。

**结论：公开 CustomEase 的确取上界sample及其后一sample做反向外推；常规bisect下界/上界插值不是相同算法。最新保存的三个组件各1001个最终Sample输出，与实际公开算法复算的最大误差均低于.001。此结论不代表原游戏DLL同版本、Unity完整呈现或视频逐帧一致。**

## 原方法到底选哪一段

公开 CustomEase.Create 默认pointDensity200，包含201点；通过helperPath.GetPointAt(i/200)采样，强制首尾(0,0)/(1,1)，按X排序。原Evaluate的关键步骤原样如下：

```csharp
if (time > x)
{
    if (low == cur)
    {
        cur = high;
        break;
    }
    low = cur;
}
// ...
Vector2 v0 = _points[cur];
Vector2 v1 = cur == _pointDensity ? Vector2.one : _points[cur + 1];
float k = (v1.y - v0.y) / (v1.x - v0.x);
if (float.IsNaN(k)) k = 0;
return v0.y + (time - v0.x) * k;
```

当time位于x[j]与x[j+1]之间、且不恰等于sample时，二分最终设置cur=j+1；使用(j+1,j+2)这段，向左外推到time。不是常规bisect的(j,j+1)。恰命中sample时返回该sample值。最后开放区间(x[199],1)会选cur200，v0/v1同为(1,1)，0/0成为NaN后斜率被设0，因此整个区间返回1。

这在sample结点刚右侧可能产生小跳变，不能把它“修正”为数学上常见的连续分段插值后仍声称沿用了同一算法。已读实际 MiniwowBattleMapSetup.Ease 的binarysearch与这段公开方法逐句对应；其输入由调用方Clamp01，公开方法自身另有time<=0/≥1的端点guard。这个公共版本可能包含历史算法瑕疵；本任务不能无依据把其“正确数学替代”当恢复出的原游戏实现。

实际Common第一条customXY的示例：progress0.50149654899，公开选段[81,82]、值0.41336490756；常规bisect选[80,81]、值0.41339520520。progress0.99655272908，公开值1，常规值0.99896862007。三个custom轨道的独立例子保存在 independent-audit/custom-ease/comparison.json。

## 为什么只烘焙AnimationCurve仍会有差异

实际NumberSetup.BuildClip曾把201个sample的X转换成track时间，加原起止时刻；在各key调用Ease取值，然后用相邻secant作为自定义段切线。这样的连续曲线不自动保留上述右侧跳变。再加float32的`start+duration*x`和反算`(time-start)/duration`，key可能落在原sample的左侧、右侧或恰命中，从而触发不同段。即使共享Ease本身正确复用了公开算法，仅结点值和连续连接也不能证明整个native曲线逐点相等。

开发端早先报告过相对常规bisect最大Y约.0165canvas units；本轮独立审查不持有该旧audit输入，不把该旧数值冒充自己的复算。当前实现保留native AnimationClip的QuadOut通道，只在原三个customXY时间区间上，按201points和原Evaluate区间选择覆盖最终Motion值。独立检查实际BattleNumberIndicator.Sample顺序为先native SampleAnimation，再按customMotion覆盖；最新保存数据也采该最终输出，而非只采旧clip。

公开GPath的单cubic segment使用同一Bezier展开式；GetPointAt还有以segment长度重映射t的浮点操作。独立脚本分别检查double直算、float32直接cubic和float32单段GPath重映射；不以Python double“精确值”替代实际float运算。

## 最新输入和结果

最新 native-audit.json SHA256：`99a73e16f04bee891ebe81574a8ff7f92a33f03e7844d0c234f12e254a151a5c`。已复制到 independent-audit/custom-ease/native-audit.json。独立复算代码是 independent_custom_ease.py，未编辑开发比较器或交付。

以下为公开Evaluate + float32单段GPath采样版本；位置误差单位为目标canvas units，比例/透明度无量纲。

| 组件 | 样本数 | 最大XY误差 | 最大scale误差 | 最大alpha误差 |
|---|---:|---:|---:|---:|
|Damage|1001|.000015053|.0000001473|.0000001480|
|Heal|1001|.000022900|.0000001714|.0000001468|
|Common/Dodge|1001|.000019504|.0000001524|.0000001458|

float32直接cubic版本Common最大XY误差.000023796，同样小于.001。double公开算法Common最大Y误差.000121840；double常规bisect则.002300224，进一步说明选择不同基准会产生不同残差，不能用常规bisect来宣布原方法有误。所有版本的逐通道最大值、发生时间及区间例子均保存。

通过的是对这份已保存最终Sample输出的独立数值复算。它没有证明所有浮点输入、结点左右的每一个极限、原游戏FairyGUI.dll或实际每帧mesh都完全相等；公开GPath模拟也不是原DLL位级重放。现有最大差异保留数值，结论表述为该1001样本集合满足.001界限，不使用“零残差”或“逐点exact”。

完整运行还须检查真实Dodge触发、原尺寸、独立UI时钟、并发池和关闭回调。本轮未重复Unity运行；实现端独占Unity，整体目标仍incomplete。
