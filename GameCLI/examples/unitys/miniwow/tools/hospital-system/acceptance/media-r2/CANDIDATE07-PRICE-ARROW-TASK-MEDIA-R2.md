# C07 价格修复、原箭头与患者任务层独立验收 R2

整体failed：C06 H-R2-14列表价格裁剪已在C07实际修复；独立新增H-R2-15原选择箭头裁剪、H-R2-16任务条遮挡患者倒计时均未修。H15是原商品区外延续项，避免与H14重复编号。正式C07 manifest84050d88e3a3852ec332ff77545a17197e851785661495d6a1535b05e8bf0042，R2未操作Unity或写产品。

## H14价格实际修复

220442、220748当前C07源均完整闭合，独立共核1200份size/SHA全一致。1920实际先开页后上96/下64 inset，原药图、Stock、Price、Currency、价格底完整；原生049可读248/682/1270/2400/3712。商品viewport y684..948，最高药Price y702..751.5，Stock769.5..820.5、Icon748.5..948，原裁剪确已修。2400及回1920相同有效子项可复用，不用静态min314代目视。

## H15原选择箭头明确必须显示

原source-ui实际Consumable cell123×176，n36是common_icon_5_1、x54/y179/25×23；其gearDisplay kind0/controller0只在page3显示，原button控制器page3=down。原UIConsumableShopView.Refresh将consumableList.selectedIndex选为末药并显示详情。进一步只读解析原FUI字节，consumableList block5 overflow=0(Visible)，原箭头允许超名义cell下缘显示；没有把source-ui未导出的overflow当未知推测。只运行现decode_ui定义加载/读取原包，未执行其main写源导出。

目标UIHospital.RefreshRecipe明确Selection=选中产品，实际SyncVisible只SetActive，不压alpha。C07最高药真实选中，Arrow active/enabled而canvasRenderer.cull=true；1920箭头y645..679.5整个位于viewport底684外，2400同样完全位于viewport外。画面确无原指示。它不是泡箭头、非当前产品或默认隐藏装饰，不能归验收工具。原完整垂直外延(179+23)×1.5=303，cell高264，差39；加原顶部50需min353。原图/坐标和水平mask应保留，由实现分配完整外延后实验。

## H16任务黄条遮住真实患者

220748原实际194308付款checkpoint，60103Completed未Claimed原样，未来51/原料11声明、最高药真制，主125仅健康50声明。原生0491920患者在右侧时倒计时7s清楚，原价行也完整；仅此一帧不代表任务层全程通过。

R2独立看076原生1080×2400：左下患者Body可见，绿色倒计时/进度整条不见。实读case insetPatients frame1712的Countdown3s bounds[53.29419,1591.2688,209.294189,1628.7688]，该阶段native ClaimClick任务条bounds[33,1551.27,500.925,1640.52]包含整条，Body低部亦交25.85px；回1920的9s倒计时与任务条交约10.48px。记录的几何与native采样非同帧，不将不同帧数字称精确同帧像素证明；但原生076目视反证本身成立，任务条同阶段位置稳定。

在RoomSection mask内只能说明不被该mask裁剪，不能排兄弟任务黄条遮挡。初读右侧049未重叠的局部观察被左侧076反证，完整UI从未签passed。需保留任务/原患者两方可见且避重叠，集中与H15修复；C08须实际低位/左侧患者及任务文字同现核，不用仅TaskVisible=true或只RoomSection containment通过替代。

## 审片与边界

220442：444帧31.44秒，scan两图再inspect29.3–31.44一图。220748：750帧42.48秒，scan两图再inspect24.5–27.1/30.2–32.1/39.5–41.7三图；另仅两张必要原生PNG049/076核价格文字、完整患者与任务条。聚合图和时间索引均实际查看；720固定采样高屏裁顶，原生PNG用于整屏判定。D3D倒置源保留，仅vflip/TSV VFR派生，不剪掉失败。

R220442因实际Arrow断言停，220748明确diagnostic仅暂跳Arrow断言取得其余边界，exit0/Console0/精确恢复不能代完整UI通过。功能身份/收据/几何来自原件，目视仅签实际图像。INDEX保存来源/hash/时窗/原完整cases及任务交集；原箭头具体字节/gear/source及本地SyncVisible依据见CANDIDATE07-ORIGINAL-SELECTION-ARROW-R2.json。等待新冻结及两缺陷短回归，未变经济严格沿既有有效证据。
