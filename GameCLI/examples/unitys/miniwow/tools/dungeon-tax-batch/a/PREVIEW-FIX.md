# 90001入口预览遮挡：源码与视频定位

2026-12-06。A仅只读正式源码/素材和分析缓存，在隔离目录交patch；未操作Unity、未改正式资产或用户档。

已按analyze-video重新scan（cache_hit=true），读timeline-atlas-01与对应索引，再inspect0.3–2.5秒。原视频：client/Library/GameCLI/DungeonTaxBatch/acceptance/media-candidate03-developer/battle/review.mp4。缓存：D:/sv_client/game-cli/.ai-debug/video-analysis/miniwow-dungeon-c03-developer-battle/quick。event-atlas第04/.729秒与第05/.872秒可见覆盖上半入口的黑棕大矩形，90001不可辨；随后约1.014秒已经离开入口，不用后续画面假签入口通过。

确定主因：A原生作者AddPreview把RectTransform.localScale设成(-195,195,195)。实际Skeleton.asset.scale=.01；目标SkeletonGraphic.cs的943/955和1043/1074在单/多CanvasRenderer两路径均已用canvas.referencePixelsPerUnit（无Canvas回退100）缩放网格。原sourceBattle.Transform[1]=1.3，产品坐标units1.5。正确localScale=1.3×1.5/(.01×100)=1.95，原作者重复扩大100倍。原骨架头读取版本4.2.36，原包bounds约117.598×95.682；在1.95下开场包络约229.3×186.6设计单位（实际动画姿态仍需实画核）。当前图块符合100倍放大身体/阴影局部，不能据此认为整个atlas被当Sprite。

第二项材质事实：怪物atlas原文pma:true，正式目标仍引用原图GUID36bd3720f4a07594995815096ff76c98和原Skeleton/Atlas链。作者绑定包内SkeletonGraphicDefault.mat，目录名虽PMATexture，实际序列化_STRAIGHT_ALPHA_INPUT与_StraightAlphaInput=1，不适合该PMA纹理，会影响半透明阴影/边缘（不是巨大尺寸主因）。

M指定优先复用已有正确材质：当前UIInn真实使用的Assets/Data/Widgets/Inn/Resources/e_ui_bg_hotel_1/Interior.mat，GUID45740fce0bae1de47b0248291222ece8，Shader Spine/SkeletonGraphic、_StraightAlphaInput0、StencilComp8、无特殊裁切。SkeletonGraphic多渲染器路径按monster atlas纹理生成usedTextureItems，CanvasRenderer.SetMaterial(usedMaterialItems[i],usedTextureItems[i])明确绑定怪物纹理；因此复用材质不会把Inn纹理画成野猪。不修改此共享材质，不修改包内默认资产。

交付：

- preview-scale.patch：作者修正重复100因子；沿现random-ui.request worker新增preview-plan/preview，只LoadPrefabContents定位现PreviewMonster90001并保存Transform，不重建整页。
- preview-pma-reuse.patch：在scale补丁之上，作者及preview worker绑定现Inn PMA材质，plan输出correctedMaterial/Guid，不新建材质或改GUID。

M已返回preview-plan原生结果old195/new1.95；尚不能把计划输出当实际视觉通过。集中修复后需R在同最终候选原入口保留至少完整野猪可辨、无面板矩形遮挡、动画/标题/集结按钮及射线可用的实录；按差异复验，不重复已通过的随机账本或固定关参数。
