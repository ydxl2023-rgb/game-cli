# 原料、主城与探索地图首轮核查

2026-12-15，以 screenI 为改前版本。独立实施者未操作 Unity，以下为原包解码、旧片与源码核对。编译、原生保存和实拍由主控单独留证。development 漂移检查为 stale，559 个文件，未更新基线。参照 development 的 ShopVisualRepair.LoadPrefabContents、SaveAsPrefabAsset 和 UnloadPrefabContents，就地处理既有组件。目标包 SyncVisible 继续以布尔绑定控制物体，SyncScrollRect 继续克隆 viewport 下的原生模板。

## 缺料提示

旧片 Continuous/pmedia/audit-cover-0607abc3/full-frame-000052024ms.png 中，蓝鱼库存为零，黑框遮住图标，长文本越界。医院原料模板同样把带背景的长文案塞进 180×55。原 UIConsumableShopView.OnRenderMaterial 只在最后一格库存为零时显示 bubble。OnClickMaterial 在缺料时另开详情。保持页面原有条件、按钮和业务流程，未修改生产、跳转、库存与消费。

使用 tools/first-battle/fidelity/exact/decode_ui.py 的 load_package、component 直接读取 consumable_fui.bytes，SHA256 为 4ce52d6174ebe09a754fd14cd8fdd4763c3df2b0a0934d61d75a73be61621106。Material.n50_z4re 指向 11ubzqaa/z4res BubbleLabel，原点 (0,−65)，108×62。背景 common_bg_13_2 为 108×54，尖角 common_bg_13_3 位于 (43,50)，22×12，flip=2。两张已导入医院图片与提取原件分别同 SHA。原文“获取途径”使用已有 309152，黑字 20，位置 (12,11)，84×29。按项目 1.5 倍转换，保留原生控件，取消聊天描边，图文均不接收射线。原 viewport 的 RectMask2D 上方留出 120 画布单位，覆盖 97.5 越界量和原料卡高于列表的差额，左右仍裁切。已核 UGUI Clipping.FindCullAndClipWorldRect 使用 yMax 减 padding.w。医院改独立 UIHospitalMaterial，医院页面保留原模板引用，旅店改页面内 MaterialTemplate。两个生成入口同步调用相同处理。

由唯一 Editor 操作者在停机状态向 client/Library/GameCLI/InnSystem/setup.request 顺序提交下列对象。每步等待独立结果，检查 ok 与范围。第二步填第一步返回的 planSha256。

```json
{"operation":"material-preview","resultPath":"Library/GameCLI/Continuous/material-preview.json"}
{"operation":"material-apply","planSha256":"PREVIEW_DIGEST","resultPath":"Library/GameCLI/Continuous/material-apply.json"}
{"operation":"material-verify","resultPath":"Library/GameCLI/Continuous/material-verify.json"}
```

## 主城

旧片 town-doorF/full-frame-000020153ms.png 的等待框遮到后排。原 BuildingHeroStateHealingQueue 和 RestQueue 负责持续发言，中断和退出关闭。保留原 2.4 高度起点与每个 visit 的世界位置。两个世界视图每帧从原始位置重新投影，确保离开拥挤位置后能还原。HomeEquipmentPurchaseView.TryReserveSpeech 使用既有 resultHeroPoints 角色挂点与当前镜头，按脚到原发言点投影高度的四分之一估算头部半宽，遇后排才上抬。继续使用原有 HUD、交易与气泡占位检查。此为本地密集站位适配，未移动人物、改变服务队列或修改发言状态。未按逐像素骨骼轮廓检测，角色密集时仍需实拍核对。

建筑沿用 PlaceEntry 的屏幕安全区、实际操作矩形和障碍避让，仅在空间允许时从四边按控件短边的 8% 留出图案边距。先用原安全区判断入口是否可见，移动时整体移动操作和图案。极端拥挤无解时继续保留入口。

## 地图

旧片 review-map-2a4fd6e8/full-frame-000022858ms.png 左侧蓝色副本大半被云盖。level_fui.bytes SHA256 为 5b2bc1aee0248fcc90a3576d53896b22a63029246c4fe02193b79e1674456e03。原 UIExploreMapView 向 BossLayer 加入随机事件并按数据坐标定位，原 ExploreMapPage.EventCom 与底边关联，云图位于前景。保留层序和探索数据。UIBattleEntry 在 LateUpdate 获取实际 ExploreEventDetail 上沿，BattleRandomMapCellView 从原始坐标重算，仅在 RandomEventClick 底边被前景侵入时上移整个可点击标记。入口与导引一起移动，长屏无交叠时使用原位置。固定关与按钮不改。需复核短屏和长屏、多个事件投影靠近时是否重叠、底部事件场景未加载时的过渡及回城。

## 验收边界

git diff --check 未报空白错误，两个历史 LF 文件有 Git 自动换行提示。未手写预制体。建议核对 1080×1920、1080×2340、1080×2400 及有安全区场景，验证蓝鱼和医院最后一格库存为零、库存回补后隐藏、上下边无裁切、可点击图标、后排英雄、建筑操作及云层上方副本。未在本记录中认定这些场景实测通过。
