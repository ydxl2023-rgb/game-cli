# MW-064：A final02 资源、源码差异与原生制作支持

当前正式候选为 final02；R 独立影响复验中。本报告不签功能/动态UI通过，不将MW-064标为done。A只读本机正式输入与已存在的CLI结果，仅新增本报告和RESOURCE-GUID-INDEX-FINAL02.json；未改Assets、工具、冻结输入、final01报告或存档，未操作Unity或computer-use。

## 候选与差异

`client/Library/GameCLI/InnSystem/final02/manifest.json`：6712文件，SHA256 `2c277273417205f04e6cffeb00ebd2bd5b658f8699bd9c6b8116b929dbb6b556`。前候选final01与原始失败证据保留。

本次独立按两个manifest的逐文件SHA比较，结果与final02/diff-from-final01.json精确相同：6项修改、2项新增、无移除。

|类型|正式相对路径|范围|
|---|---|---|
|修改|client/Assets/Data/Widgets/Inn/UIInn.prefab|原生重制消费者Body与进度条，绑定实际Image；保留页面GUID与其余既有资源身份。|
|修改|client/Assets/Editor/MiniwowInnSystemSetup.cs|使用原ShopHero子配置和既有Place恢复Body位置/pivot/scale及cdBar几何；初始Image禁用。|
|修改|client/Assets/Scripts/Systems/Inn/UI/UIInnDiner.cs|仅实际图就绪后显示、解绑清图、保留原0.6朝向缩放、按Y排序活条目。|
|修改|client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs|仅SyncScrollRect.Remove改按实际element VM身份匹配，支持视觉重排和延后Destroy；不改加载框架。|
|修改|tools/inn-system/freeze_candidate.py|更新本候选冻结依据。|
|修改|tools/inn-system/install-presentation.ps1|本轮正式制作入口输入。|
|新增|tools/hospital-ui/configuration-source.json|已存在历史制作配置的冻结依据，非新增旅店业务或医院开发。|
|新增|tools/ui-adaptation/native-audit.json|现布局/原生核对的冻结依据，非新增章节或系统。|

因此World场景与Home源码、Excel及生成配置、库存/钱包/服务/deadline业务输入均与final01相同。复用其未受影响证据须由R按影响判定，不以输入相同替代全部动态验收。

## GUID与源码核对

[RESOURCE-GUID-INDEX-FINAL02.json](RESOURCE-GUID-INDEX-FINAL02.json)重新核对100项正式资源及15份源码的当前哈希：全部符合final02，无不匹配；100项资源相对final01的GUID全部保留。最初Git HEAD已有82项GUID仍全部保留，18项是final01已经新增的资源，final02没有新增图片或替换英雄身份图。

|关键资源|GUID|
|---|---|
|UIInn.prefab|9b7528150acee9f4d93f37830e94f51d|
|UIHomeHospitalEntry.prefab|12d9c39ef2501f240b1ec87f12a0ab23|
|Home.unity|e16c68617223c404ca3f8004f6872337|
|InnIncomeIn.anim|0c14de1b4e92ffd489e3d8ef2d62fabf|
|InnRecoveryIn.anim|93a43bd138ce9ff4fb60c43a1689d157|

两页面的直接GUID引用集合相对final01相同；此前索引中的原图、实际七英雄Body/Head、三层Spine与升级依赖仍适用。新索引另含六改两增各自前后哈希和当前匹配结果，以及media-page02/media-fix-integration01原始JSON哈希。

M为了现检查器OX007，只把UIInnDiner的Unref整组声明移到Bind之前；A离线提取并逐方法核对Bind、Unref、LateUpdate与本轮草稿，三个方法体精确相同。作者与local package两源码规范化换行后全文精确等于草稿。未改检查规则，原OX007失败仍留在media-fix-integration01/code.json。先前草稿说明中的声明顺序以此次正式顺序及检查结果为准，不覆盖旧报告。

## 原生制作与静态证据

原始目录：`client/Library/GameCLI/InnSystem/media-page02/`。

- page-dry/page-apply均ok；最新Metadata五范围dry/write共64/64：Product7、Material7、Diner3、Hero7、Inn40；没有issues。Home16/16原范围沿final01未变，此次不是重新制作World。
- inn-dry-run/inn-apply成功：UIInn25矩形/20安全区，Home入口1矩形/0安全区。
- prefab-inspect：valid=true，161nodes、477components、131references，missingScript=0、missingReference=0。
- native-diner-binding-check：bodyImage指向实际`Body (Image)`，没有遗留RectTransform类型绑定。Body为size384×409.5、pivot(0.5,0.5)、位置(109.5,-206.25)，原生prefab读取scale(0.6,0.6,1)、Image.enabled=false、sprite空；对应原256×273及scale0.6，由现units1.5换算。进度条size156×37.5、位置(31.5,-315)，对应原104×25/x21y210。
- final-console.json为0error。这些是静态/制作结果，不能据此声称首载白块、多人遮挡和移除的动态影响已验。

`media-fix-integration01/code-order-corrected.json`：209个手写Assets/Scripts文件，passed；architecture-order-corrected：260文件/11系统，passed。静态规则没有完整覆盖local package实际运行、异步回调和资源释放，不能外推所有共享列表已通过。

## 编译调用的真实边界

`media-fix-integration01/compile.json`及compile-order-corrected.json都返回`ok:false / compile_failed`，内容是5分钟内未结束，不能标为CLI编译成功或删掉失败记录。

另有assembly-coverage.json：Oathx.Widget.dll在05:07:09Z，晚于其源05:06:26Z；Assembly-CSharp.dll在05:14:05Z，晚于UIInnDiner源05:13:19Z；Assembly-CSharp-Editor.dll在05:14:11Z，晚于作者源05:06:26Z。随后05:20:51Z的editor-ready表明真实domain已恢复Stopped/unpaused，console-ready为0；此后正式native page作者、Metadata及prefab检查实际完成，证明可用程序集和原生制作已就绪。时间覆盖、真实就绪及作者成功分别作为证据，不重写两次超时结果；R最终运行继续以本候选实际行为为准。旧DLL/PDB/RSP都不是正式交付输入。

## R影响复验交接

MEDIA-R2-01根因、原方法、目标重载和必要差异见[只读定位报告](MEDIA-R2-01-REVIEW.md)。初次加载必须透明至本人真实Body就绪，不能靠提前载图遮盖；关闭/卸载加载期不显示迟到旧图。原0.6尺寸、bar几何和多人Y遮挡应在实际画面验证。local Remove按element身份释放并跳过已Unref/待Destroy对象，需实跑房间不同身份新增、移除、多餐同帧完成/Clear后重开，及至少一个现Shop商品列表的加载、选择、关闭/重开与实际清理。R决定复用与补验，不以A静态报告代签。

通用同一活Image跨VM改绑的图片乱序不是本系统真实调用路径；本轮没有新增加载代次或加载框架，也不宣称通用图片契约已改善。其余完整旅店机制与用户原档精确恢复仍依独立完整签收，完成旅店不代表探索或后续章节完成。
