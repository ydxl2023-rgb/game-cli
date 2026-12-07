# 独立媒体验收

审阅者：R-media。仅只读录像和验收数据；未操作 Unity、UnityCLI、AssetDatabase 或正式实现。按 analyze-video 先 scan、读全片聚合图及文本索引，再 inspect 必要区间；未提取完整视频帧。已完成本次指派的媒体范围；此报告不代签总体业务验收。

候选04：6373正式文件，manifest SHA256 `bc8b2ebaa92f93acd8c2ca9764b6892fb23bd4a928d7924449dda7a7ae458d9c`。候选03录像仅按03→04同GUI/Actor/资源精确复用；业务逻辑差异由R另验。候选02已通过三行反馈和无成功modal的证据不重复执行。

## 已审范围

| 媒体标签 | 全片与必要细查 | 可见事实及结论边界 |
| --- | --- | --- |
| c03-arrival-cancel | 全片；0.75–4.5秒 | 确认页关闭，world前往泡/角色运动，随后返回登录；无成功红属性或装备反馈。精确取消时刻、未扣款及重启无旧订单依赖R账本审计。 |
| c03-returning-tax | 全片；11–17.2秒 | 前段确认页遮挡；world镜头从树区回到铁匠附近，前往泡移动，随后金币/三行属性、装备泡并清理。Transfer/Tax完整路线有遮挡与镜头外区间，精确顺序依赖R route/receipt审计。 |
| c03-recalling-tax | 全片；6–12.88秒 | world移动后金币/三行属性→装备泡→消失，无必须关闭的成功modal。Exit单次恢复及stamina/counts不变依赖R审计。 |
| c04-rest-hold | 全片3.2秒 | 录到目标游戏且原UIInn页面稳定走帧；world被旅店页面覆盖，不能独立签税点或柜台运动。 |
| c04-rest-resume | 全片11.52秒 | 同上；不从UIInn遮挡片冒称看见world服务顺序。与同资源03可见运动片、04实际owner/receipt审计关联。 |
| c04-tax-force | 全片23.6秒；14.2–19.8秒 | 确认页关闭后world前往泡逐帧移动，约17.16秒金币/三行红属性，约19.38秒装备泡，后段自然消失，无新增成功modal。renderer-only hide边界下，泡不能代替隐藏Actor肉身可见证明；Tax/Counter精确提交次序引用R审计。 |
| c04-hospital-priority | 全片28.2秒；20–25秒 | world中可见前往泡和人物位置变化，约23.8秒切换原医院页面，页面稳定走帧。镜头固定医院附近，购买反馈不在完整可见范围；未从本片单独签铁匠反馈、精确导航坐标、扣药或价格。原目标到达、Tax/Buy后恢复医院与完整疗程由R hospital-priority-scoped-result及逐帧trace审计。 |
| c04-model-hide-cancellation | 全片5.68秒 | 确认页关闭后world前往泡由上方沿场景向铁匠移动，约4.9秒正常Return至登录；没有正向成交、金币/属性成功反馈。可见泡不证明人物Visual子树实际隐藏、Actor/Shape继续或精确位置，相关事实只关联R model-hide-real-frames与业务审计。全片聚合图已覆盖状态切换，无需提取完整帧。 |

各片编码前逐帧核对原raw-manifest SHA，使用真实frames.tsv时间戳VFR编码，仅vflip供观看，未改源帧；详细路径、SHA和scan/inspect索引见INDEX.json。

## 尺寸与安全区

R明确封存后，读取`20261207-123534-party-equipment-purchase-boundary-viewports`的4段视频全片scan聚合图及文本索引，以及6张原生PNG。四段全片已覆盖页面打开和返回，没有需要升级inspect或提取视频完整帧的未决视觉问题。

| 范围 | 直接可见结果 | 限制 |
| --- | --- | --- |
| 1080×1920 full/safe | 两张原生PNG中三行“攻击 96→187 / 生命 480→802 / 护甲 40→40”完整、无截字；safe时顶部与底部HUD内移。两段影片可见原铁匠页打开、底部返回后回到world。 | 原Forge/Close真实指针命中由R审计；影片捕获为720×1280。 |
| 1080×2400 full/safe | 两张原生PNG同样完整显示三行，safe时HUD内移；两段影片可见原铁匠页打开并返回world。 | 原Forge/Close真实指针命中由R审计；影片捕获为720×1600。 |
| 1080×2160、1080×2340 full | 原生PNG三行完整，无右沿截字，world挂点反馈与底部HUD均在画面内。 | 仅静态快几何，不签点击、安全区或完整动态流程。 |

这是使用旧真实成交字幕和原生模板的**声明视觉夹具**，没有新成交或自然章节宣称。四段录像中的持续红字幕也是该夹具，不用于签2秒自然寿命。实际购买与自然清理按已审业务影片及R逐帧审计复用；不为尺寸验证重复成交。

原生PNG补足720宽录像无法独立承担的文字清晰度证据；它们不是从视频额外提取的完整帧。`actual-native-attribute-geometry-*.json`关联原Text bounds及preferredHeight；`native-safe-area-*.json`本身仅含ApplySafeArea返回的normalized anchor数组。这里的safe是**声明模拟安全边距**，不声称设备物理safeArea。该run没有逐尺寸另采CanvasScaler，R后续当前状态只读快照也不能倒称本run逐尺寸测量；本文不从截图推MatchWidth或冒称Inspector目视覆盖。真实Screen及射线仍由R单独审计。

另读R最后封存run`20261207-124957-party-equipment-purchase-display-contention`的`actual-current-native-canvas-configuration.json`：该采样时点Screen为1080×1920，topmost/mask/LaunchCanvas/center/dialog/background及PlayerInputCanvas的reference均1080×1920、MatchWidthOrHeight的match均0。这是当时真实快照的关联证据，不能倒签123534每尺寸均已采Scaler，也不替代Inspector目视。

前次`20261207-122908-party-equipment-purchase-boundary-viewports`的Unicode工具入口拒绝保留在索引；无图的工具失败不计产品通过，也不据此判产品视觉失败。

## 覆盖限制

- 前述8段和1920尺寸影片捕获源为720×1280，2400尺寸影片为720×1600；编码未额外缩放。六张尺寸PNG真实1080宽，具体尺寸由文件IHDR及R运行快照关联，不能从720影片声称原始1080像素测量。
- Rest两片为UIInn遮挡，部分world路线出镜不完整；保留此限制，不以泡或API坐标替代Inspector目视或完整Actor运动证据。
- 商品/税边界夹具及aggregate预约用于竞争与恢复边界，不签为自然章节来源或自然收入；不重买已有效成交。
- 精确钱、税、倍率、提交/取消时刻和收据去重由R业务审计覆盖，本文不冒称从压缩聚合图读出。
- 12段视频及6张原生尺寸PNG的本次指派范围内，未发现新增已确认视觉缺陷；总体产品结论由R合并代码、业务、账本、Console、清理与用户档恢复审计后签名。本文没有Unity Inspector操作。

R的Hospital恢复结果文件明确记录exactNamespaceRestored=true、nativeValues=7、activeBackup=false；这是关联JSON审计，非媒体者亲自操作或目视签名。
