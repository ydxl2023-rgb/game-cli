# 联合 R1（C1）独立媒体差异复验

实算 MW078/c1.json SHA256 `2944e50665672c96fa175b24254d812010170808ae418ac8dc971bfe207628d8`。比对 C0、C1 清单，变更为 UIRecruitCall.cs、history.py、route.py、resume.py。沿用 [C0 记录](c0-media.md) 的原件和未受影响的 60114 对白、60107 旅店节点。招募结果分层仍须实证。只读封片，未操作 Unity。以下相对 client/Library/GameCLI/MW078，片名对应 `<片名>-window-video/capture.mp4`、`-manifest.json` 完整 SHA256、`-selection.json` 及 `-pts.json`；表内哈希为视频 SHA256 前 12 位。使用 analyze-video quick / ui-motion，缓存 c1-media/片名，时间为片内秒，输入按最近视频 PTS，抽样无法排除单帧异常。

## natural/20261215-032628

|片名与哈希|节点及判定|
|---|---|
|task-60108 5345d947c643|C0 商品输入阻断解除。2.544 任务跳转，5.081 见交易行三列，8.220 商品 6006 命中最上层 SelectClick，8.3 数量弹窗，8.843 确认，8.891 回列表，11.459 手领，12.969 关页，13.0 回村。与原 Zombie/UITradeMarketView 451–465 的材料行 BuyBtn 打开 ShopBuyPage 一致。claims 记录金币 10、小鱼 50，接 60109。|
|task-60109 bab00c350de7|2.504 跳转，5.3 旅店，8.462 见制作反馈、10.3 完成条，12.843 手领、14.338 关闭、14.4 回村。025-craft 的 pointer.accepted 为真，topHit 为 Select，没有独立拖动 PTS，未精确对齐按下帧。|
|task-60110 9c926aaf5b13|2.598 跳转，3.299 RestClick、4.012 HeroRestClick、4.716 关英雄面板，4.8 回店，7.3 货架变化，11.3 完成条，11.843 手领、13.338 关店，13.4 回村，接 60111。|
|task-60111 4e0804ca0cdd|未通过进入战斗。2.505 TaskClick 命中，至 39.215 仍为旅店外村庄。control-0049.png 左下探索入口有引导手指，1-18 进度 0/1。046 的 map=false、fingers=[OpenClick]，049 的 MapClick.interactable=true；047、048 等待顶层 MapClick 超时。无该按钮受理记录，单看可交互字段不能证明射线能到达。未见 101001 地图、编队、战斗或结算。|

自然链 4 段共 2003 帧。60111 封片静态失败可供诊断，不能作为成功动态证据。

## history/20261215-033003-late

0004-migration-auto（3f9b501a752a）共 412 帧。首帧已在限时首充页，inspect 2–4 秒可见举锤、雷光明暗变化；时间轴 #23 与实际末帧 17.132538 秒均为同页。原尺寸缓存 `c1-media/0004-migration-auto/full-frame-000017091ms.png` 与 `full-frame-000017133ms.png`。第 1 天选中、七个日期、四个奖励槽、底部 ¥6 按钮均可见。没有独立 X、关闭文案或额外可见弹层。下方约 y=710–777（以采集图左上为原点）可见被暗化的村庄 HUD，属于背景露出区域。采集区域 (794,72,438,778)，GameView target 437.625×778，逻辑 1080×1920，未见侧灰条或底部被裁掉。

原 Activity/FirstChargePage（ui://g8lmuvcnhyvh1g，720×1560）在 UIFirstChargeView 151–153 绑定 BlurBG 关闭。产品 UIFirstRecharge.prefab 6464–6512 的 CloseClick 拉伸覆盖父层 Presentation，黑色透明度 0.8，RaycastTarget 开启。中心点落在标题横幅上，并非露出的暗背景。006 快照中 CloseClick.interactable 为真、61201 Active 进度 0。failure.json 报等待顶层 CloseClick 超时，视频 pointers 为空。原有 tools/first-recharge/review/build.py 第 13 行对首充 CloseClick 使用 PreviewClose 取点分支。复验应先核实背景实际射线。不能从截图推断透明层命中情况或认定产品无法关闭。没有付款操作证据。

## 结论

**联合 R1 媒体验收未通过。** 本轮 5 段实看，全部 1080×1920 实采 438×778。50 个清单文件项大小及 SHA256 相符，2415 帧 PTS 分片严格递增，帧数与末值匹配。60108–60110 通过上述可见节点。60111、首充自动页分别在等待顶层地图和关闭目标时中断。没有完成 61201 正式引导、重开、领奖及后续章节。本轮无新英雄叠层、密集补货、两店成交、负向交易或其余尺寸的可签收增量。
