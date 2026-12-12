# D067-R04：通用建筑页 SafeArea 原生引用修复

根因已实核：`AuthorPage`从UIBlacksmith复制SafeAreaLayout后，删除Feedback/HeroClick/HeroVisible/RecipesClick/Recommendation/RepairVisible/ShelfClick，却保留14项旧regions，其中这7项target为0。`SafeAreaLayout.Region.Apply`会立即读target.parent，故普通Instantiate/UISystem也会失败。没有改运行时null guard，旧R失败及其raw保持。

实际既有作者接口是`MiniwowUiAdaptationSetup.ApplyLayouts`对SerializedObject的regions(target/minimum/maximum/includeBottomInset)与fullScreenRegions赋值；当前可访问源码未找到独立名SafeAreaAuthor类。此次沿用相同原生序列化契约，只给新层级重绑，不运行该工具的其它页面布局。

## 精确区域计划

保留7个实际存活原owner：Background、CatalogVisible、Footer、Footer/BackdropViewport、Gold、GoldIcon、Header。每项minimum/maximum/includeBottomInset均从当前真实源UIBlacksmith.SafeAreaLayout读取；Background及Footer/BackdropViewport继续底部bleed。原fullScreenRegions为空，保留同一契约。新Formulas/Maximum等子项继承CatalogVisible/Header，不再重复映射；GrowthFeedback/InputBlock仍全视口，不擅加safe owner。

明确移除的7个源区域就是上述被删除控件，未以“跳过null”掩盖。源14项集合必须精确等于保留7+删除7且唯一；任一原owner缺失或当前保留target不是有parent的RectTransform，在写入前失败。所有源/目标定位仅为Editor作者，运行时固定字段仍为序列化引用。

## 产品源码范围

- `MiniwowBuildingPageSetup.cs`：与当前主源语义相同的基线上，仅改partial、接已有request的3个SafeArea action，及AuthorPage最后保存前调用BindBuildingSafeArea，防重作者复现坏引用。
- 新partial `MiniwowBuildingPageSetup.SafeArea.cs`：单页preview/apply/verify及实际SafeArea几何检查；同一原作者类型/静态构造/已有Poll，没有新增调度器。只保存UIBuilding.prefab，不重建formula、武器、其它page或资源，不销毁Metadata。
- Runtime SafeAreaLayout、所有业务/存档、logic WorldSetup和此前r02四CS均未修改。没有手写YAML或生成代码。

## 原生执行

Stopped idle/唯一身份，沿已有`tools/building-system/ui/native-page.request.json`：

1. `{"action":"safearea-preview"}`：输出原始negative-before（14/7invalid）、源保留计划、显式删除路径、target/source/meta/真实SafeArea方法/layout-rules及两作者源码hash，返回planSha256和原prefabGUID。
2. `{"action":"safearea-apply","planSha256":"<同preview>"}`：只改该页regions为精确7，保存、卸载、重新加载；保GUID，然后自动执行verify。输入漂移拒绝，不能复用旧plan。
3. `{"action":"safearea-verify"}`：核每个实际target/parent归属，regions及fullScreen与源保留计划逐项相等，invalid=0。重新加载5次独立PrefabContents，设真实RectTransform viewport并调用实际`SafeAreaLayout.Apply`：1080×1920、2400、2160、2340的全区，以及1920的bottom80/top100代表安全区。输出每个owner实测corner bounds及新anchor，要求尺寸正/有限、不抛异常；这些隔离几何对象不保存，不是Play/设备/媒体验收。

所有响应仍为native-page.response.json。新partial源由Unity正常导入meta；既有作者/prefab GUID保留。原有Metadata无需因safe字段重绑改字段顺序，但必须核原生保存后的控件/Metadata仍有效。R后续用普通Instantiate和实际60003/60016入口重验，无需诊断绕过OnEnable；补1080×1920/2400及代表安全区真实交互，2160/2340可复用隔离几何并按规则确认。

## 开发证据

主原页作者与A修前语义diff为0。负例R raw已实际读取，当前主native及源skin的完整映射见building-safearea-native-before-r01.json。两C# CodeVerify0error，5个OX015 review均为隔离Editor作者按明确路径绑定/测量现控件，非Runtime查找。492源/151真实程序集及WidgetGenerator离线编译exit0；当前两源码SHA应与清单内编译输入一致。以上不是正式Unity/native实跑签字，root集成后保留preview/apply/reload和几何raw，交独立R复验。
