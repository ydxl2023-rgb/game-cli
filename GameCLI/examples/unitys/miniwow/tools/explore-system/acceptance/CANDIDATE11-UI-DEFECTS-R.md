# Candidate11 UI集中退回（R）

候选8083项，SHA `33af0b3a6508ed64d66d9f245c8895b3d2fb983bf230ab2c184cbb65ef870b52`。功能、原过程画面、规范分别签；本文件不是全量签收。

## D09：地图场景名未绑定，留下空黑底

R174207 `actual-stable-map-caption-at-region-scope-end.json`：MapFixedBossCell active、idleStarted true；MapName为空，active/alpha/inheritedAlpha均1、rect6×37.5。MapBossNameBacking为black tint/alpha1、186×48；StageName正常显示4.林间岔路。独立P1媒体19.927s黑矩形与之互证。原CreateFixedBossCom按当前Area/Battle.SceneName投影场景名；当前Metadata.detailTitle仍指旧详情文字，未绑定新MapName。保持旧详情绑定，修正式独立地图标题绑定，不删黑底掩盖。

## D10：另区升级页标题仍首区

R174651原b237加用户专用83004×1及已批101012前置，真实切2/升级原ID7→8；地图西部旷野，但Level宿主PanelTitle仍新生平原。原OnShow使用当区Area.Name。独立媒体VL11-01为确定UI失败；不凭此推Tips本来没有的新标题。

## D11：满级缺原Max状态

R174207独立等级2前置，用源原有一枚83003实际2→3，原ID3 NextID0/AllowUpgrade false、真实70008×50已到账。重新打开后下一行隐藏，但普通红升级按钮仍可交互，缺原IsMax/MaxBtn。独立媒体VL11-02/native016/视频011约2.700s。实体满级拒绝/无重复扣奖已另由隔离边界证明，不用它代签错误按钮状态。

等级媒体：`visual-levels-candidate11-r01/VISUAL-REVIEW.md` SHA `a7e15a10ec64996184a68ebf5e7bc243d5d886a1c57026012c911e8d068f7840`。首区自然1→2、独立声明2→3、另区专用夹具三支不能拼自然连续1→3。七profile背景/遮罩/同surface与关开有效子证按差分保留。

## D12：产出完整预览真实打开抛父Canvas契约异常

R180543实际FirstDrop最上层指针后，`006-periodic-current-business-console.json`及`original-console-before-restoration.json`原Console1：`InvalidOperationException: The growth Popup parent requires its native Canvas and raycaster.`。准确链GrowthPopupBackdrop.Capture68→UIExploreRewardPreview.Invalidate98→ExploreSystem.Preview25。现有门禁即停；003默认window原闭段与完整stack保留。child Ref/Metadata/材料tip/Preview连续resize/后续Fishing全部未执行，不签。不改共享guard或工具吞错；开发核当前真实parent根/Canvas/Raycaster及原借用生命周期后修。

Horn175628实际100钻+1、原父Canvas借用/关闭恢复与七profile成功，不能代签Preview分支。

## 圣所静态caption源语义差异

007建造结果显示“恢复生命值10”。独立媒体已留疑点，root实际读原UIGraveyardUpgradeView32..50及原静态caption，原hpLabel自身就显示Effect.CdSec；目标Seconds=ReviveSeconds10沿原。它不是目标把HP恢复算法改成10；本地批准为10秒/HP100%。开发仅澄清秒数文案，不改服务业务或奖励，并记录与源静态caption差异。

## 有效范围与最终恢复

R11合法P1主125/非主143持续核心、六组871隔离判定、两患者实际52币/药1/4秒/真实HP恢复与新派遣、两人原40002自然死亡/主10秒免费/非主81加速/重派均有独立原件。可见死态、世界泡与完整走离/再派仍按各媒体未验范围，不以后台数字补签。

最后R180543正常finally及独立 `preparation/candidate11-after-R180543-restoration-independent-r01.json`核最新072733 native7/typed3及双镜像逐值exact，canonical `f021ae3ab8c68df71f03b77b498327aaa8553fae93be0edb4ff921ad0a217928`，activeBackup false/Stopped unpaused无转换；8083产品与实际执行源0漂移。已正式归还root lease。R不修改产品，后续按精确影响复验并补全未执行61/041项。
