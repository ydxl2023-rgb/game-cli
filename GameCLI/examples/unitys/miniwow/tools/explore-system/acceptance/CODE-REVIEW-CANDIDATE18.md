# Candidate18 独立静态代码与职责审阅

结论：candidate18 的 C01、C03、C04、C05 静态增量通过，未发现本轮确定的未闭规范或职责缺陷。与candidate17逐SHA保持的既签范围合并使用；本报告不签实际CLR、修后Stop/Play及普通关闭表现、合法完整核心链或最终用户档恢复。D18真实失败及工具恢复失败均保留，不能由本静态签改写为通过。

审阅者 `/root/code_review16`，2026-12-11（本地日期），独立于实现者与Unity操作者。没有Unity/CLI/Play、窗口、录屏、注册表或数据库操作；未改产品、候选、规则、运行工具或既有报告，仅新增本报告、配置报告与专属Library审计。

## 精确候选与方法级增量

- manifest18：8101项，SHA256 `b1cbb8236398c56fdabf604607790a4a9cf63dd114bedf70e8b0ef4335535e4d`。本人独立重算所有live文件大小及SHA，零漂移。34政策当前源/冻结文本/17逻辑源均相同。
- manifest17仍为 `81eadb4f9cdeb941d7118f3d086b502c856778980fa45251efabca17cb22425e`。逻辑差恰五项：ExploreEventDetailView.cs、ExploreBigMapView.cs；新增显式冻结原UIExploreEventCom.cs；MECHANISMS；freeze_candidate.py。无移除，政策目录搬迁不算产品变化。
- 两份运行时变化都严格限于OnDestroy。独立将当前该方法替换回开发前原方法，整个文件精确回17字节/SHA；其before同时匹配R独立D18快照、其引用的既有C15 immutable副本及17manifest，不依赖实现者单方快照。
- Detail旧/新SHA为 `85e117800ed8b0848c34d4822b6c82b1ddfe5c2ee87d3aa4535a5afd42917b50` → `0a7cefba3fbcba2d03158dd51ba6f205cfd7053a479122076134fe000d2fb54c`，净增87字节；BigMap为 `0b54e358ca9572537d8a29b70628d28ddf09e80ccbea3cbd91d0fc504a4c9214` → `2a9df91932110695fac89feb3acfe8848aa38b437746bdd218b8101eac8f19bd`，净增82字节。
- 已签93份手写范围中仅上述两份改变，其余91份同SHA。本人实读两份OnDestroy、独立root的创建/挂载、RT创建/调整/释放、ClearHero及原参考清理等相关方法；不冒称重读93份或这两份所有未变方法全文。
- 17正式代码/配置报告SHA仍为 `1cfd1a4ffd42f0fd6181870183ef7d446bcaa9af19cb3eafbd7f7c69b2a6130c`、`c4d1ce20f61a8210646c118ae7a33c4d79afd941d015d8103a093ab11eaef619`。未变业务与正常显示方法按精确源身份复用，销毁路径的实际影响单独复验。

## C01：当前检查与人工规范

|原件（map-stop-cleanup18-development01）|独立核对与边界|
|---|---|
|code.json|passed；273源、44781行、5295成员均有文档；所有source SHA同当前/18。`oathx-code/13`规则SHA `0979e1f14c74ead55bda1e76f33f27a12fc348094dd4d95a56c18f6bc1822c0b` 等于当前规则表。|
|architecture.json|passed；327源、13系统；所有source SHA同当前/18，issues空。|
|compile.json|实际原件completed、waited=true、isCompiling=false，UTC `2026-12-10T20:09:28.8764333Z`；原CLI不含sourceSHA，不由此签真实CLR或运行载入身份。|
|console-error.json|UTC `20:12:13.4772762Z`，error总数0；只签该时刻原记录。|
|editor-after-compile.json|UTC `20:12:13.5574258Z`，Stopped、unpaused、无Playmode transition；不推定后续R状态。|

code/architecture报告SHA分别为 `d55e3e1c41f1466e81d81b3ff1a45dd9d082cfc2165f5d71b8ec1b7b466c30dd`、`24f7186e7c032adb7a41a4526abb31c04554b9c0d291d15c9249bc8beb77cd6b`，原字节副本保存在新审计目录。

10条reviewRequired与17逐对象相同，所涉文件SHA均未变，沿17/16及08正式报告的逐条人工判断；不是零提示。新增判断为Unity对象存在性检查，能直接对应已复现销毁顺序；没有用改变量名或包装逃避规则。字段/签名/注释/成员顺序不变，if执行语句换行和120列通过人工核对。273运行时风格扫描仍不代表所有Editor全规则通过；源码符号检查保留预处理、反射/接口/动态调用等边界。

## C03/C04：销毁所有权及必要性

实读D18 defect.json和所指真实Console原件，SHA `694a41a58e234f0e5994eb1c07ca7a2a55c14417947451947ac5aaa01b011194`：唯一错误是已销毁Camera在ExploreEventDetailView.OnDestroy旧290行仍被解引用。R声明触发是实际Executing时普通Editor Stop，没有observer强毁camera。本报告从原件确认错误，不把“BigMap也已经运行复现”当事实；BigMap是相同独立root生命周期边界的静态发现。

Detail.LoadScene原就把私有sceneCamera `SetParent(null,false)`；BigMap.Show原也将worldRoot脱离overlay。普通关闭时owner可以主动清它们，全局Stop没有保证该owner先于其他独立root销毁。当前Detail只有camera仍满足Unity存在性时才清targetTexture并Destroy其GameObject；RawImage仍存在才断开texture。RenderTexture自己的`if(target) → Release → Destroy`保持独立，camera已毁不会跳过仍存活RT的释放。ClearHero及scene原有Unity bool检查不变。

BigMap对mapCamera、surface、worldRoot分别用同一Unity存在性判断再访问/Destroy；RT原释放逻辑不变。正常关闭时尚存活对象仍走原清理，没有改成吞异常、提前退出整个OnDestroy或只清引用而漏释放。Detail的camera销毁调用合到其存在性块内，发生在断开camera target之后；RT仍单独清理。此代码不要求业务记录或VM决定原生对象是否存活。

这是针对真实native销毁顺序的直接局部处理，复用原有Unity对象契约。没有新ready/disposed/generation、重试、第二资源管理器、try/catch、运行时自动查找绑定或重建camera兜底。没有改正常Show/Update/Resize/动画/路径/输入、Entity规则、支付/HP/截止/收据/保存；序列化字段、VM、Metadata与原生资产均不变。

## C05静态：原参考、目标契约及产品差异

实读原UIExploreEventCom.Show/Clear：Clear先停timer，Cancel/Dispose旧取消源，再清选择；原heroObj在`Object.op_Implicit`为真时Destroy；wrapped effect解除wrapTarget/归还对应effect，FGUI子component逐个Dispose。实读其LoadScene/LoadHero：源资源加载沿取消源和wrapper拥有权。该机制是所属展示退出时取消并释放仍存在的拥有物，不是第二套业务结束信号。

产品必要差异是UGUI+原生RenderTexture及脱离UI树的Camera/worldRoot，在Unity全局Stop顺序下必须先查原生对象是否仍存活，再做解绑/销毁；不能机械复制FGUI Dispose流程。没有假称原方法含产品的Camera/RT实现。目标UISystem.FinalizeCloseWidget先Unref再Destroy未缓存Widget，UIWidget.ReleaseBinding清订阅的实际方法已读，原框架职责未改。

本机目标版本来自ProjectVersion.txt和csproj HintPath，为2022.3.61f1。实读该版本UnityEngine.CoreModule.xml的Camera.targetTexture、Object.Destroy(Object)、RenderTexture.Release入口；未声称该XML含op_Implicit条目。新增清理沿原参考及当前相邻ClearHero已使用的Unity对象有效性写法，没有增加新的框架API。

原UIExploreEventCom SHA `a4a63775a204c82ce8e9940402ec4c7e72191627441de60d4b6f6a96ca4f3e5e` 与既有code-index相同，新纳入冻结只增加研究来源。独立删除freeze_candidate新增该行后SHA精确回17的 `b64574a91087e226924c2d953bb76cf4b8d0a39916dfe434eee85c703eea1d9f`，本人未执行冻结。新鲜只读源码漂移仍stale：559项/196 changed；未刷新baseline，方法阅读不由清单代替。

## 证据与未签范围

新 `client/Library/GameCLI/ExploreSystem/acceptance/static-review-candidate18-r01/` 含audit/summary、两份精确diff、actual-reads、check-originals（含D18原Console）、漂移stdout/stderr及审计脚本。17签字、D18错误和失败恢复工具原件未改；恢复工具的PlayOnly/状态判断失败不当作产品业务规则缺陷。本审阅者未读取当前注册表，也不代签最终恢复。

独立R仍须在18复验实际Executing Stop/Play、普通关闭/重开，以及BigMap可见时global Stop的Console和最终清理；旧正常关闭不能替代销毁顺序影响复验。未变经济/服务/配置/正常绘制方法可按精确依赖保留已有证据，不据两处销毁变化要求整系统重跑。实际CLR、像素/动态、完整合法链和原档精确恢复由对应运行证据签署；本报告不完成MW-066/MW-041，也不改变MW-032历史。
