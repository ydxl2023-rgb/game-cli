# C06 五种缺料泡与旧回调独立复核 R2

原物品内容/实际禁用来源/旧回调解绑子项passed；2400标签safe尚不是模拟inset证明，完整UI仍待补验。正式C06 manifest 2f9364eef9cef7a978b19e10f417ef105e1676c488091f57e5e2fc89ccfd9b42。

## 真实药材泡

有效212522，469帧39.36秒、472源文件size/SHA全部一致。scan两图，再inspect8.95–12.7/13.4–19.7/25.6–32.8/33.3–37.2秒，共六聚合图和时间索引均实际阅看；另仅11.6、19.1两张全帧核皇血草及曦光草的小字。真实逐项泡打开/灰来源/点击关闭连贯，银叶草/皇血草/哀伤苔/冰盖草/曦光草原图无白块，等级20/30/40/50/60；每份库存0，来源“商人”“前往”灰色。泡随实际材料向左右贴边，箭头对应材料，内容和按钮可见。原图/质量框分别22/23/24/25/25，最后两种同框符合原Quality字段，不擅自按第六档造新框。

十个实际元素原件逐字段与当前原tbitem精确比较：Name/Desc/Tier对应等级/Icon/Quality框/Jump.Desc全一致；所有SourceInteractable=false，实际禁用pointer accepted=false且物品不变。原表UseAble/SellAble等均无此泡消费资格，实际未造使用/分解/转换入口，也未造未来高档商店。仅声明未来51/未来原料0，不称自然获得未来材料。

## 迟到加载和旧绑定

R明确控制既有UIResourceManager仅common_bg_23原资源回调迟到（非自然网络）。A=77003原泡关闭，其旧实例GetVM=null/旧VM订阅0；B=77004原泡正常打开后，原回调真正完成并对原旧consumer重放。实际B仍77004、Quality24/原Icon/姓名/数量/来源状态全不变，七关键字段前后精确相同。视频末段可见A关闭后B紫花/紫框正确，不把重放地址/订阅数称作视频可见。没有修改产品加载器或素材来凑表现。

## 安全区与首草锁定边界

十泡panel四角都在各自实际safeRect内；但2400标签safe五项实际safeRect均为[-540,-1200,540,1200]全屏，仍受Apply-before-create工具缺口影响，本报告只签物理边界不签96/64 inset clamp，已请R补实际泡创建后应用inset并留读数。

首草当前合法checkpoint商人已解锁，有C02真实购草链。无Claimed商人的首草拒绝仅detached TaskCollection guard，不能直接声称live页面已显示首草锁定，更不能仅因现六章checkpoint解锁就认全局不可达。原first-recruit修院后未领取60101的合法短窗口由R另核可达性，R2待具体原件。

## 采样与证据

原帧720×1280/D3D倒置，派生仅vflip/TSV VFR，不跳片段；高屏裁去顶部的采样边界保留，不当产品裁切。R报告有效scope exit0/Console0/精确恢复。完整10项实际内容/原表比对/源hash/旧回调前后/审片索引见CANDIDATE06-BUBBLES-MEDIA-INDEX-R2.json。R2未操作Unity或修改产品/Excel/资源。
