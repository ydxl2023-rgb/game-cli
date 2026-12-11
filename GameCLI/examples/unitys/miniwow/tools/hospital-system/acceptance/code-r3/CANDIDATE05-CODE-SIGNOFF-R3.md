# candidate05 最终规范独立签署 R3

2026-12-09。**passed，限代码规范、职责、配置和迁移的实际已审静态契约。** R3未参与实现、未修改产品/Excel/资源、未操作Unity/Play/存档。本签字不代功能矩阵、原过程/UI动态或用户原档恢复签字。

## 候选身份与当前检查

manifest `client/Library/GameCLI/HospitalSystem/candidate05/manifest.json` SHA256 `0fbd496122bd06187465ee7dbf2fc31ee587c16a117a5060b7d5a48e4002f6d3`。独立逐6820文件+6项绝对规范依赖核实际字节/哈希，差异0；`candidate05-manifest-check.json`。

独立重跑正式全项目code passed/237源、Hospital passed/16源、architecture passed/288源，均0 error；额外两Editor作者0 error/1项既有已接受OX015制作用查询review。规则oathx-code/13及policy SHA与此前签署相同。原件candidate05-code/hospital-code/architecture/editor-author-style；每份报告所有sourceSHA与实际源逐一匹配，0 mismatch。冻结前6源预审SHA也全部与最终输入相同，未将变化后的源偷换为此前审阅。

H-R3-02已正式关闭：SystemSetup图标导入方法多行before初始化前已有空行，当前额外Editor检查不再出现OX018。H-R3-01、H-R2-12在未变相关源上继续闭合。当前规范类别无开放阻塞项。

## 七项差异与显示职责

独立比较04/05两份manifest，严格7项：预审6份C#加Home.unity。Entity经济、配置、PNG、Prefab、包和6policy依赖不变；`candidate05-delta-verification.json`。此前200级/1050商品、批准六档、0秒、源表/导出/历史语言保留、健康/本人钱包/治疗单事务/迁移/自动/动作仲裁审阅按未变依赖复用；细节与覆盖边界见REVIEW-R3、candidate02签署及candidate04报告。价格Python逐步float32只是预览，精确报价判据仍为Native原表输入+原Mathf表达式，不因预览七处半值差改变产品。

P05沿既有HomeSystem.facilityPages和RefreshWorldMarkerCover，Ready HomeRuntime→HomeScene→HomeHospitalWorldView私有序列化CanvasGroup，仅改变alpha。没有新事件、可见性状态镜像、经济、治疗时钟或取消代次。组件和根保持enabled/active，原医院及WorldView Tick继续，隐藏不触OnDisable/Clear、不移除visit/float、不重播付款/补追反馈。窄的CanvasGroup及转交方法对应真实Main与设施页显示边界，属于必要展示职责；不把医院业务重新塞回Home。

## 原生Scene与实际范围复核

实际Scene读到医院显示根1024284036增加CanvasGroup1024284039，WorldView1024284038的唯一visibility引用指向该组，组enabled=1、alpha=1、interactable=0、blocksRaycasts=0。与作者源的原生Get/Add、SerializedObject绑定一致。native-dry/native-write原件中SceneGUID、原三个点的ID/坐标、HospitalBubble、旧Inn视图GlobalObjectId、heroIds均一致；write明确visibilityGroup为1024284039。R3只读这些原件，未发起原生制作。

**差异证据边界**：冻结器只有candidate04哈希，没有其完整Scene字节副本。R3最初内存移除新增组、组件和visibility三处，逆推字节仍比04少10字节且SHA不同；作者入口还会原生重克隆医院三个模板并SaveScene，不能宣称04→05的Scene只有这三处。未用无关63340字节Temp备份冒充Home，也未伪造04副本。

为核既有场景范围，R3直接以`git show HEAD:.../Home.unity`的真实字节做Unity记录/所有权对照（只读、归一换行后比较记录）。HEAD3121个记录，当前3184：3119个既有记录完全不变；仅HomeScene组件1998943123增加四个医院引用、PlayerInputCanvas RectTransform587668655增加医院显示根挂接，没有既有删除。新增63个记录/14个GameObject逐组件owner及Transform父链全属于HospitalWorldPresentation，未发现医院外新增或改写。原Actor/Inn/导航及既有三点记录保持HEAD内容。`candidate05-scene-scope.json`保存两个输入SHA、逐既有差异和边界；这证明当前非医院既有记录保持，**不等同逐字节审过candidate04→05全部医院内部重存差异**。

该边界没有发现产品缺陷，规范签字采用当前真实绑定、限定原生作者读写范围、当前全部非医院记录不变及后续R/R2原生运行证据，而不扩大为缺失历史字节的完整差分证明。

## 原生结果与独立签署边界

读取集成方candidate05-compile/post-native-console/assembly-coverage：编译完成、错误Console0，runtime288/editor126没有源晚于对应程序集。R3没有发起Unity编译或运行；R/R2仍须签实际遮盖/返回、冷Sprite、完整功能和原档精确恢复。候选03撤回；candidate04本身曾因H-R3-02不签规范，不能把其旧状态写成已通过。最终本报告针对candidate05。

原静态工具限制继续适用：不载入Unity程序集的语法/符号检查、活动预处理分支/直接基类/目录职责边界；不覆盖所有反射、运行装配、真实点击/资源加载和动态动画。参考源码、实际方法阅读、语言工具修正和此前报告纠正全部保留。此次Scene审阅辅助脚本首次有重复keyword语法错误，修正后只读运行通过，未触产品。
