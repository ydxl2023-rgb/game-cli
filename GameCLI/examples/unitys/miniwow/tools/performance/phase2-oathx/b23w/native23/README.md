# 英雄页跨包重载的原生对象驻留排查

2026-12-23，Miniwow 工作树 848dc83c6。结论仅适用于本机 Unity 2022.3.61f1 Windows 非开发 Player、第 113 章英雄页。没有更改产品和框架，没有执行强制 GC、清空缓存、缩短闲置阈值或 Unload(true)。

## 结论和证据

同一包存活时两次开关页，模板 ID 不变。自然回收包后再打开，同一路径出现新的模板，旧模板仍在。两次闭页的 143 条记录在路径、类型、引用数和实例 ID 上逐条相等，均无英雄页场景实例。增长发生在跨包重载的原生资产上。

|第一组步骤|在载包|非场景 UIHero 的 GameObject ID|GameObject|Sprite|Texture2D|
|---|---:|---|---:|---:|---:|
|19 首次关闭|31|79758|3790|677|914|
|25 同包再开并关闭|31|79758|3790|677|914|
|26 自然等待 65 秒|0|79758|3790|677|914|
|32 跨包重开并关闭|15|79758、122262|4412|834|1144|
|33 再等待 65 秒|0|79758、122262|4412|834|1144|
|35 单次诊断回收后|0|122262|3323|576|814|
|41 再次跨包开关|15|122262、164766|3945|733|1044|
|47 同包再开并关闭|15|122262、164766|3945|733|1044|

[清点](census.csv)与[逐 ID 差集](changes.csv)显示，两次跨包开关均新增 622 个 GameObject，正好由 UIHero 591、e_chouka_2 27、ETFX_AuraVertical 2 和 Cylinder001 2 构成。另新增 157 个 Sprite 和 230 个 Texture2D。新对象都有同名旧对象，名称只作辅助，不足以证明底层资源字节相同。同包对照没有新增上述对象。

## 机制

1. [UIHero.Bind](../../../../../client/Assets/Scripts/Systems/Hero/UI/UIHero.cs#L450) 预热详情图。[UISystem.ForgetPage](../../../../../client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs#L1058) 在实例退出时移除模板持有。[UIResourceManager.Release](../../../../../client/LocalPackages/com.oathx.widget/Runtime/ResourceManager/UIResourceManager.cs#L143) 归还的是缓存条目。闭页后在途 0，Hero 模板不在缓存，常驻预热与页面实例分别统计。
2. [XBundle.Unused](../../../../../client/LocalPackages/com.oathx.bundle/Runtime/Bundle/XBundle.cs#L145) 判断距上次读取时间与引用数。[ReleaseBundle](../../../../../client/LocalPackages/com.oathx.bundle/Runtime/Bundle/XBundleManager.cs#L441) 还检查反向依赖，然后 Unload(false) 并注销依赖。[Unity 对该 API 的说明](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/AssetBundle.Unload.html)明确保留已加载对象。后续 [LoadAssetAsync](../../../../../client/LocalPackages/com.oathx.bundle/Runtime/Bundle/XBundleManager.cs#L617) 重新从加载的包获取对象。没有观察到包本身超时不卸载。
3. 仅在隔离诊断中，确认所有包均已自然退出后单独等待 [Resources.UnloadUnusedAssets](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Resources.UnloadUnusedAssets.html) 完成。该 API 检查游戏对象层级、组件和静态变量。结果只说明该检查点可回收的范围，不能还原每个对象的完整引用链。

## 回收代价及边界

第一组从步骤 33 到 35 回收旧英雄模板，也清理了已关闭的签到与首充等资产。Unity 总已分配内存从 161.45 降至 98.41 MiB，不能把全部差额记给英雄页。操作经过 44.71 ms，该窗口最大帧 46.53 ms，日志记录内部回收 29.37 ms。三者口径不同。详情见[每步最后 15 帧内存中位和整步峰值](frames.csv)。非开发版逐贴图内存大量报零，没有据此估算显存。

[按对象代次核对](retained.csv)中，135 个缓存 Sprite 及关联纹理的实例 ID 全部保留。新增 157 个 Sprite 中有 90 个仍在，新增 230 个 Texture2D 中有 163 个仍在。第一代也有对象继续存活。模板 ID 来自打开时缓存的 GameObject，再与场景有效性及组件 ID 交叉核对。关页时监测到的页面和图像持有记录为空。验证包括再次打开和关闭，未逐帧审片，也未测试全部其他页面。

## 复验方法

运行沿用 [b23w 环境](../REPRODUCE.md)的隔离 Player、独立公司名和存档保护。两批均为同一 NAT23 二进制。[构建摘要](inputs.csv)中四个 Oathx 程序集与 F26 相同，670 项脚本输入与 F26 输入清单逐项相符。业务程序集保留原隔离存档适配并注入诊断探针。Prefab 摘要取自当前工作树，仅供追溯，运行实际使用已构建包。没有重新打资源包。

在具备相同隔离基座、空输出目录和保护锚点的机器上，从 Miniwow 目录先用 probe.py 编译执行 native.tsv，再用 repeat.py 执行 repeat.tsv。需配置原批次的 Python 环境和 b23w 模块搜索路径。命令表中的时间是执行命令后等待的秒数。探针只把对象标识和计数写入文件，不跨检查点保存对象。原批次禁止覆盖，复跑使用独立标签。已有记录可通过 analyze.py 和 check.py 复算。

构建输出 D:/mwb23w/NAT23。隔离证据分别在 C:/MWB23w/native23 和 C:/MWB23w/nativepass。保留 [第一组证据摘要](evidence.csv)和[第二组证据摘要](repeat-evidence.csv)。原始日志、帧数据、逐对象记录、存档和注册表均不纳入提交。

## 第二组与处理建议

[分步记录](repeat-census.csv)和[两组对照](passes.csv)显示，第二组去掉首轮同包重开。两次均等待 65 秒后，回收前的模板 ID、GameObject、Sprite、Texture2D 和缓存计数与第一组相同。第二组首次回收就释放两代英雄模板，Unity 总已分配内存从 161.17 降到 86.34 MiB，再两次回收均释放 0 个对象，操作仍历时 37.28 和 40.59 ms。再次开页只有一份新模板和一个场景实例，关页后场景实例退出。两组存档隔离、完整性、前后保护及重开检查均通过。

两代模板均可回收，不能保证一次回收总能清完。第二组没有重现第一组的残留，所以不能断言多做一次会释放第一组末代模板。加载次数、时序和采样条件有差异，未锁定某个托管或原生持有者。两组也不足以保证长期有上限。

建议把后续验证放在已有加载遮罩或低频切换点，按重载及内存增长信号决定是否尝试一次未使用资产回收。比较切换帧耗时、后续重开成本、图像完整性与多轮峰值。避免按每个包或每次关页全局扫描。不要强制销毁仍被使用的资产。若要定位第一组最新模板的保留根，需要在复现该残留时比较回收前后的原生引用链。本次只采集了对象身份、层级、持有清单与回收结果。
