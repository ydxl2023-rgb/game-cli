# candidate04 独立代码/资源导入差异审阅 R3

2026-12-09。结论：**scope/data passed，代码规范暂不通过，仅H-R3-02开放**。candidate03按WITHDRAWN记录撤回，不作为有效验收候选；本报告不签candidate04完整规范，不代功能/UI。R3只写code-r3，没有Unity、存档或产品写入。

## 候选与导入范围

独立逐6820个列举文件及6项绝对policyDependencies核字节/哈希：差异0，manifest SHA256 `0aceecca72ea4a1dce683c7ef7376dff51f9b9faa1cc82354d73c67b82d01549`；原件 `candidate04-manifest-check.json`。

独立实算candidate02→04两份manifest差异严格15项：HpItem_2..6/HpMaterial_2..6十份meta、医院SystemSetup作者、verify_export.py、freeze_candidate.py、complete入口、新增install-item-icons.ps1。无运行时C#、Excel、PNG、Prefab、Scene、框架包或规范依赖变化。该范围与开发者delta相符；原件 `candidate04-delta-verification.json`。

进一步实际读取candidate03恢复证据中保存的13份原meta字节，核其SHA等于candidate02；提取原GUID对照当前meta及candidate04-final/native-write记录，13项GUID全部一致。PNG当前哈希与candidate02等同。原生报告13项实际Sprite loadable，10项changeRequired；70001/77001/77101原本已是Sprite，其余十项原Default/None→Sprite/Single。此为R3读原生原件及字节互证，R3未调用AssetDatabase。最终可见图、冷加载和交互仍由R/R2实际验收。

candidate03曾误动其他物品，不能据其资产存在宣称通过；已读撤回原因及22项恢复记录。独立差异检查证明最终candidate04相对02只有上述范围，无关冻结文件没有残余漂移。历史失败/撤回原件保留。

## 作者与脚本人工审阅

`InstallItemIcons`在显式身份校验、Stopped/非编译/非导入下运行。由正式VillageSetting.BuildingID与所有HomeBuildingGoods.LevelID/1000筛医院，收集真实MaterialID/ProductID与GoldID，再从正式Item表取IconPath；最终实际集合为70001、77001..6、77101..6，共13项，不再扫描全部共享34物品行。

dry-run只读importer和LoadAssetAtPath；write仅在必要时设置TextureImporterType.Sprite/Single、mipmap=false、alpha=true并SaveAndReimport，不复制PNG、不新建meta、不改GUID、不改压缩策略或业务数据。导入后逐项核原字节/GUID和实际Sprite加载，失败抛明确异常。其必要性来自实际Default纹理无法由SyncSprite按Sprite加载，不能只以PNG存在/哈希相等判断图片可用。

既有停止Editor队列新增item-icons分支，结果/异常沿原报告边界。新增PowerShell入口先防已有队列/结果覆盖，dry-run→write逐次原子pending移动，有限轮询，原件目录按时间戳或显式参数保留；complete先导入Sprite后再制作页面及泡。未执行这些写入脚本，仅Parser语法检查0 error。freeze将新入口加入正式依赖哈希，不是绕开冻结。

`verify_export.py`新增re检查meta中textureType:8和spriteMode:1，记录`nativeSpriteLoadRequiresSeparateVerification=true`，声明边界正确：这是导入**声明**，不能证明AssetDatabase加载、冷图、UI图像或子资源身份。独立重跑 `candidate04-configuration.json` passed，200/1050原字段/六档/零秒/13原图和现在的Sprite声明均核。价格Python仅预览、Native原式为精确判据的candidate02纠正继续适用；没有将验收预览替代产品公式。源码AST解析通过。

## 当前规范检查与开放缺陷

独立重跑全项目code、Hospital局部code、architecture，原件candidate04-*；运行时源均不变，当前检查passed。另用现检查器核两份医院Editor作者，`candidate04-editor-author-style.json`：**1 error/1 review**。

**H-R3-02**：`MiniwowHospitalSystemSetup.cs:74`，`var importer = ...`与后续多行`var before = new JObject`初始化之间缺空行，OX018 error。默认verify code不检查Editor style，所以全项目passed不能豁免。已退开发，等R正常停点交还后补空行并冻结新候选；R3不修产品。

唯一review仍是WorldSetup已有OX015，停止Editor在医院专属父节点寻找既有制作用对象，已按candidate02人工接受。未发现新增的规则、钱包/健康/库存所有权、UI生命周期、脚本范围或资产身份阻塞缺陷。H-R3-01、H-R2-12在未变的candidate02输入上继续闭合，不能把H-R3-02提前签闭。

读开发者candidate04-final-author-compile、post-import-console和assembly-coverage：编译完成、错误Console0、runtime288/editor126无源晚于程序集；这不是R3发起的编译或运行。所有当前检查源哈希与实际源再次逐项复核，0 mismatch，详见delta报告。静态工具原覆盖限制与先前方法阅读边界保持。

后继若仅补Editor空行，应以新manifest精确差异验证、重跑额外Editor检查和源哈希收口；不需要以样式变化冒称必须重跑全部医院功能，功能证据继承仍由R按实际依赖签明。
