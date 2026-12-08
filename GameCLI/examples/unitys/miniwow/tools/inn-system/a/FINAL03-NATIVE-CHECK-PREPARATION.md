# final03 集成后原生只读核对准备

准备完成，**尚未执行final03核对或任何Unity命令**。R仍独占；本阶段只读保存的final02资产、原生CLI源码和既有证据，新增workspace检查工具/基线/报告。不会代替独立功能、动态UI或原档恢复验收。

## 可执行入口

文件均在`tools/inn-system/a/workspace/final03-native-check/`：

- `check-final03.ps1`：pwsh7包装入口；必须提供M实际保存的两个apply原始结果路径，默认仅离线读。加`-Bridge`后才调用下述四个官方只读命令，且先要求Stopped，不切换任何状态。
- `read_only_native_check.py`：使用当前已有PyYAML6.0.3读取已保存的Unity YAML，不包含任何Unity YAML写入或资源生成；只写新证据目录。支持Unity int[]的实际小端hex保存形式，并保留stripped nested prefab文档参与完整摘要。
- `BASELINE-FINAL02.json`：已经离线捕获的不可覆盖before基线。捕获时UIInn/UIBattleEntry哈希都与final02 manifest匹配；map共1507个保存对象，另有3层Spine、原图片/meta和GUID摘要。SHA256 `b27409413c2c23612f6707846ed3d94794109da7f0fe76d1aa03eb55e310ae9d`。**不得在final03作者写入后重新捕获来冒充before。**
- `PREPARATION.json`：脚本哈希、命令白名单及当前未执行边界。

M完成源合并、编译、native page和map-identities apply，保存两个真实原始结果后，在产品根执行（参数使用实际apply文件；OutputLabel每次取新值）：

```powershell
pwsh.exe -File tools/inn-system/a/workspace/final03-native-check/check-final03.ps1 -IdentityResult '<实际map-identities apply原始JSON路径>' -PageResult '<实际inn page-apply原始JSON路径>' -OutputLabel final03-native-readonly01 -Bridge
```

离线核对去掉`-Bridge`即可；两者均不要求启动/停止Play，不编译、不save、不clear Console、不发原生作者请求。脚本拒绝覆盖既有输出目录，失败保留原始CLI输出/错误与checks.json或fatal-error.json。结果写`client/Library/GameCLI/InnSystem/<OutputLabel>/`，不写正式输入。

## 逐项核对与实际来源

|范围|只读检查|
|---|---|
|工程与GUID|ProjectSettings identity仍与final02一致；UIInn原GUID9b7528150acee9f4d93f37830e94f51d、UIBattleEntry原GUID5b233a1270a2bc64e9573a19c93355d8保留；原图片bytes/meta/GUID均不变。|
|响应式Room|anchor(0,.648)..(1,1)，原RectMask2D仍启用；三个原Spine子树对象摘要相同，不扩大Room或单独改三层布局。|
|heroArea|实际Diners anchors由原83/720..637/720、1-512/590..1-440/590组成，offset/size=0；DinerTemplate root实际pivot(.5,.11)、size219×352.5。|
|Body/bar|Body真实Image引用、初始disabled/no占位Sprite、preserveAspect；原scale(.6,.6,1)、size384×409.5、pivot(.5,.5)、position(109.5,-206.25)；bar156×37.5、position(31.5,-315)、pivot(0,1)。|
|完整范围与mask|按逻辑1080×1920/2340/2400计算完整源区域与Body/bar矩形envelope，要求均在现Room mask内；报告明确actualRuntimeMeasured=false。完整局部采样Bind/Unref/LateUpdate方法体与已审heroArea草稿相同，XML声明顺序差异不影响方法体比较。|
|地图身份与品质|modelIds精确[125,129,133,138]，portraitQualities[1,1,1,2]；footer/raw/quality backing四组实际GUID逐一匹配同一binding输入，138 RawHead输出SHA20e8fe...。Show身份/底框方法体与已审草稿相同。|
|槽与标记|occupied/empty/heads/trades/levels/names/selections/markers/backings各6，真实BattleMapExplorerView组件仍6；每个backings引用仍是对应原occupied/Frame上的Image。字典四项不是上限，Max6设置不由此脚本改。|
|非允许字段|对UIBattleEntry全部1507保存对象构造逐对象语义摘要，仅从唯一BattleMapRosterView对象剔除6个允许字段modelIds/portraits/rawPortraits/portraitQualities/backings/portraitBackings；其余每个保存对象与字段必须与before相同，差异列fileID，不能只信作者bool。|
|原图颜色增量|新增MEDIA-R2-05的实际n30/n33 Image m_Color逐项等于原source RGBA/255；Price原浅色文字保持。该三项尚未执行，待M native apply后随同核对。|
|原始作者|实际map-identities apply必须ok/dryRun=false、GUID正确、untouchedRosterFieldsPreserved=true；inn page-apply须实际报告新heroArea anchors与root pivot，防旧作者/旧domain被误当新结果。|
|Metadata|读取真实metadata-evidence.jsonl最后5范围dry/write，Product7/Material7/Diner3/Hero7/Inn40，共64/64、issues空。|
|官方原生读|可选run status、两prefab inspect --recursive、Console error；native valid、missingScript/ref=0、issues空、Console0。最后再次读两资产SHA确认检查没有改资产。|

原生CLI不是凭旧帮助猜测：已读工程`com.oathx.unitycli/unity-cli/SKILL.md`、命令参考、`UnityCLI~/.../PrefabCommand.cs`及`Editor/Services/UnityCliPrefabInspectService.Execute`。实际inspect只LoadPrefabContents、检查后finally UnloadPrefabContents，不SaveAsPrefabAsset；通过已用过的`prefab inspect --prefab ... --recursive`入口。脚本完全不使用Play-only call。CLI附加的编译/保存/资源修改能力不在检查路径中。

离线解析包含stripped prefab文档的完整语义哈希，但不展开其外部子预制；需要官方native inspect补失效脚本/引用检查。逻辑几何不能替代R在真实1080×1920/2400和代表安全区的Rect/ray/画面互证；随机采样范围由源、真实模板和实际消费者位置共同佐证，不挑seed。编译成功/迟到domain及帧录制仍分别保留原始证据，不由本脚本代签。

## 草稿XML与返回规范复核

未修改已R2审的实现草稿。向M报告并由M统一只补文档的项目：

1. UIInnDiner.Bind旧`<returns>`写成“Whether the current hero image was mounted.”不准确；异步图片未就绪也返回true。建议改“Whether the current diner presentation is bound.”。
2. 已改体的MiniwowBattleMapSetup.InstallRoster原仅summary，应补root/parent英文param及返回已绑定roster的英文returns。
3. M另确认本地SyncScrollRect.Remove本次改方法补英文summary/param，不改行为。

新InstallIdentities已有英文summary/param/returns，其string为现作者协议的JSON证据返回，不伪造同步业务完成；新字段均private SerializeField+英文XML。Unref为继承固定void签名，Check注册EditorApplication.update为void委托，提前return适用共享规范明文框架签名例外，不应为形式改bool或加转发。BuildDiner是无提前返回的简单作者void。方法体比较允许这次纯XML补充，实际逻辑有新差异则检查失败后交审，不自动放行。

基线捕获和Python语法解析已经完成；final03 verify和Bridge路径留给M/R取得实际独占后执行。本次没有Unity操作、正式输入改写或用户档访问。
