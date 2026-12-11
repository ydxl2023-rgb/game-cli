# Candidate10 独立代码、职责及来源补充审阅

结论：candidate10 在本报告与保留的08/09报告合并覆盖的 C01、C03、C04、C05 静态范围通过。D07未发现尚未关闭的确定代码规范或职责缺陷。此签字不覆盖真实功能、完整云视觉、运行生命周期、编译程序集身份或最终用户档恢复。

审阅者 `code_review`，2026-12-10。未实现或修改产品、Excel、用户档、数据库，未操作Unity。09原报告与证据保持原样，本次仅写独立报告及专属Library证据。

## 候选、SHA与延续范围

- 最终清单 `client/Library/GameCLI/ExploreSystem/candidate10/manifest.json`，8081项，SHA256 `93f6fc04031a55a7f59f643c7c62de3112c8f7b33c0ff8453ba4b1294adccc77`。独立逐文件活hash零漂移；policy按不可变快照和logicalSource比较。
- 相对09产品差分：两个Editor源、一运行时源、一个云预制件、云专用material及meta。另扩充实际消耗原材质/原计时源的冻结输入、云契约/机制和两份录制政策快照。研究原文件新纳入清单不等于本轮新造反编译源码。
- 09所列91个手写源、14个Editor的审阅集合不变；本次完整阅读三份C#差分及受影响方法，重新核SHA一致。不是全仓库全源审阅。原HEAD和原dirty规划边界继续沿08/09。
- 唯一HP、装备上限、旧报告单位、医院旧Leaving/已付截止、Freeze v3/单次Commit、Graveyard、attached门和强类型UI请求/资源所有权无业务源变化。其08/09静态结论及未变309项原表/导出证据精确延续，不称10重跑这些业务或表格检查。

专属证据目录为 `client/Library/GameCLI/ExploreSystem/acceptance/code-review-r01/`。本次 `audit-candidate10.json` 记录清单/检查原件SHA及逐源核对；`scope-candidate10.json` 记录91源最终SHA；`d07-source-read-review-before-freeze.json` 列13项实际阅读来源、方法及SHA，冻结后13项全部再次匹配。原方法索引、09补充索引和历史报告保留。`policy-candidate09-to10.diff` 保留两份实际快照差分。

## C01：检查原件与人工规范

|项目|实际读取结果与边界|
|---|---|
|code-candidate10|passed；273 sources，逐sourceSHA零差；10个review提示与09逐对象相同，沿08逐项人工判定，不称零提示。|
|architecture-candidate10|passed；327 sources、13系统，逐sourceSHA零差；不覆盖任意反射、动态派发或Unity实际程序集运行。|
|人工C#差分|UIExploreCloud.Begin，BigMap作者RepairCloudPresentation/CloudMaterial/BuildCloud，BattleSceneSetup原队列新增入口均实际读审。新增代码无超120列；英文XML、逻辑分组、原生作者、finally释放及命名未见确定缺陷。Editor仍不冒称全部自动规则覆盖。|
|compile-candidate10|原件completed、waited=true、isCompiling=false；UTC08:23:15.8999452。明确复用C#修改后的原编译字节，并非冻结10后新调用。原件无sourceSHA，程序集对应与C02由R另签。|
|console-candidate10|UTC08:35:55.6686060，error0。只读取原件，不据此称本人操作Unity或覆盖所有动态分支。|

四份检查原字节副本已归档专属证据目录。

## C03/C04：云时钟与原机制

实际阅读原 `UICloudView` 全文，包括CreateEffect/Next：等待真实骨骼加载，播in_out，MTimers.Add一秒换图，再Add1.667秒关闭。实际读MTimers.Add/InitTimer/Update完整实现与Utility.timestamp/CurrentTime：时间来自realtimeSinceStartupAsDouble，不由timeScale缩放。

目标UIExploreCloud既有Update使用unscaledDeltaTime，原SkeletonGraphic却可使用deltaTime。已读目标公开UnscaledTime属性及Update/FixedUpdate/LateUpdate实际分支；当前updateTiming=1使用LateUpdate。Begin在Initialize后、SetAnimation前设UnscaledTime=true，将同一呈现的两个时钟统一；阈值、一次covered回调、地区选择/提交机制不变，没有添加业务计时真值或替代调度器。

完整作者BuildCloud同步该属性。窄作者RepairCloudPresentation在独占Stopped/身份校验后加载既有预制件，仅给同一SkeletonGraphic赋专用材质与UnscaledTime，对Metadata序列化前后比较，沿既有PrefabUtility保存并finally卸载。原请求泵仅增加明确plan/native入口，没有扩展运行时职责。

## C03/C04：材质输入适配及原生范围

已全文实际读取原 `e_tansuo_yun_1_material.mat.json`，SHA `17a990d3c06259894e7ee29f75f3fca7f5a7da3de6646db2d9def60a2644c7c4`。其Shader为外部file1/path−4353289301882898513，SrcBlend1/DstBlend10/StraightAlphaInput0。原自定义Shader身份与目标Spine/SkeletonGraphic不同；这个0不能证明目标应接受相同RGBA输入，也不宣称已知原自定义Shader内部转换。

实际读取目标Shader与NormalPass全文：Blend One OneMinusSrcAlpha接收PMA，_STRAIGHT_ALPHA_INPUT分支会把采样texColor.rgb乘alpha。当前工程Gamma；独立只读1024×512目标PNG扫描得到113064个alpha0且非零RGB像素、22992个部分alpha且RGB大于alpha的像素。原始通道诊断与实际目标方程共同说明输入适配依据，不据此称原资源损坏。

CloudMaterial沿现有ExploreGraphic复制属性创建云独占材质，再设StraightAlphaInput1和keyword。独立按文本归一比较实际新旧材质：除名称、该属性和keyword外完全一致。原共材质不修改，源PNG/atlas/skeleton的09→10 SHA不变，不用重绘、改透明RGB或更换资源迎合画面。

实际读取 `cloud-native-fileid-preservation-audit.json` 并核当前预制件含其after原字节：仅同一SkeletonGraphic组件的材质GUID和unscaledTime两字段变化；before→after除这两项完全相同。审计记录其余fileID文档逐字相同。这里明确区分本人对当前实际组件/材质的核对，与作者保留的其余旧文档证明；没有重新操作Unity。原GUID/Metadata保存及正式validated记录属于已有原生证据，不冒作本人动态验收。

## C05静态来源、政策与未签边界

`world-ui/cloud-render-source-contract.json` 的原材质、原UICloud/MTimers/Utility、目标Shader/片元/SkeletonGraphic及PNG/atlas路径和SHA已经实际核对，与本人的阅读记录一致。freeze_candidate新增实际消耗源输入，不刷新研究baseline，也没有用清单代读。其余原方法/配置结论仅按未变SHA复用。

已读取候选10的实际workflow/README政策快照差分：原游戏采集范围仍有效时主客户区扩大可继续；异常约0.2秒复核，确认失效停段；保留geometry-events和geometryReviewRequired，不自动续录或把不确定区间签为有效。16项隔离验证是政策所引外部工具证据，本人未执行这些验证，不把它们计入MW-066业务通过项。未用活政策文件替代冻结快照。

M162904的四组elapsed/Spine同帧测量和有限覆盖/揭开证据只是已有开发短跑。其f85青色/左下局部地图仍未分类，完整Cloud/UI视觉未通过；旧加载工具与后继磁盘工具差分原件保留，不能回写成执行源全零漂移。本报告没有观看并签署这些画面，不以Console0、业务ACK或静态方程关闭该视觉观察。

本报告仅提供最终三签中的规范/职责静态签字。真实云视觉与窗口交叉、2→1固定格动画、卸载重装/旧payload/重启、旧报告实际兼容调用、最终用户档恢复及C02程序集身份仍由独立R各自验收。P6历史来源只读索引与薄生命周期脚本准备不计入产品运行通过项。
