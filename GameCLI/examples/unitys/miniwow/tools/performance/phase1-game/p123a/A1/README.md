# A1 分组依据与复测入口

本批使用 Miniwow 工作区实际文件。原始构建入口是 MiniwowAndroidBuildSetup.Configure 中的 AssignBundle 和 AssignChildBundles。后者逐系统按一级目录定包，AuditBuild.Build 用同一规则补齐 Widgets、Scenes 标签。正式工程中部分根标签还未保存，有些系统缺标签，Battle 的历史标签仍为 miniwow_ui_battleentry。比较原版时按实际现行生成器补齐，不能只读历史 .meta 推断。

## 沿用的 Oathx 机制

- 源码漂移检查 [drift.json](drift.json) 为 stale，未刷新基线。核对 development 与 Miniwow 的 com.oathx.bundle/Editor/AssetBundleEditor/BundleBuilderEditor.cs。BuildBundles(BuildInfo) 调用 BuildPipeline.BuildAssetBundles，再将 GetDirectDependencies 传给 BundleDependencyCheck.WriteReport。返回循环时构建失败。通过后才复制到 StreamingAssets 并在 GenerateBundleSheet 用 GetAllDependencies 与 TryGetBundleFiles 构建完整索引。检查器记录 direct、indirect、fileBytes、closureBytes、cycle，不判断项目特定的业务依赖方向。
- 目标 XRes.DoLoadAsync 对路径小写化，经 XBundleManager.TryGetAssetInfo 和 LoadAssetAsync 加载。LoadAssetBundleAsync 通过 LoadDependenciesAsync 等待索引依赖并登记使用者，ReleaseBundle 在空闲且无依赖者时才卸载并注销。保留路径、GUID、引导和动作字段、配置包名、加载器、超时和卸载机制。不能凭文本图推断运行时已卸载。
- 候选 [MiniwowAndroidBuildSetup.cs](MiniwowAndroidBuildSetup.cs) 提取无平台设置副作用的 AssignProductBundles，由 Configure 调用。只改自有 AssetImporter 标签，现有物理目录继续服务 Unity 序列化和 Widget 生成契约。沿用原工程身份校验。隔离 Windows 入口在 BuildBundles 前调用同一方法，不调用 Android Configure。

## 问题与归属

|原始引用|分包处理|
|---|---|
|Login → Common/Fonts，Common/Micros 组件又依赖铁匠、建筑、商店、引导、英雄等|字体独立。Common 保留通用图标及无业务依赖资源。Micro 路径不动，铁匠、商店、建筑和战斗小组件由各自包持有。升级特效按用途独立。|
|多系统共享引导手指，组件反向引入任务面板及其所有依赖|按引导职责一起打包手指、控制器、动画和三张图。|
|地图与首战引用技能和声音，战斗面板引用地图。探索页引用战斗 Random 中的 expl_icon_45，战斗又依赖探索素材|技能与声音独立，项目通用粒子着色器独立，战斗图片包含该图标。|
|Town 的祭司 Spine 依赖医院素材，医院 UI 又引用 Town。Home 场景引用 Opening 特效，Opening 页面复用场景。英雄、商店、铁匠等交叉复用图像。|按各系统拆出图片、表现和 Spine 资源，避免引入对应页面。跨系统读取沿用实际素材地址。|

## 证据

1. 在本目录使用 pwsh 7 运行 python -B scan.py <新目录>。当前 [static.log](static.log)、[原图](static/original.csv)、[候选图](static/candidate.csv) 对比同一批 23,572 组静态文本 GUID 引用，包间直接边从 185 变为 230，参与环路的包从 18 变为 0。拆包增加了直接边数。该扫描没有处理所有 Unity 二进制和运行时依赖，发布依据是本批 Unity 报告。
2. 原版和候选使用独立输出目录，原版被拦截时保留日志和未发布的原始包。候选构建通过后，在同步正式标签前运行下列只读校验。使用新的输出目录名，保留异常样本。脚本核算两份实际报告的闭包和字节、公共包及登录方向、索引中逐路径唯一性与业务目录覆盖、页面契约、StreamingAssets 包大小、隔离导入器标签和 GUID。此处的去重文件大小不等于进程内存。

~~~pwsh
python -B verify.py <原始bundle-dependencies.csv> <候选bundle-dependencies.csv> D:/mwp123a/client <新目录>
~~~

3. 对照 labels.csv 仅同步 Unity AssetImporter 产出的标签变动，逐项核对改动前哈希和路径。禁止复制隔离设置、Player、StreamingAssets、构建索引、存档或 Library 到正式工程。冷启动、切页、共享、空闲释放和重进需另查同批 Windows Player 证据。

## 本批 Unity 结果与集成

[原始实际报告](old.csv) 的 36 包中有 18 包参与循环，原构建被拦截。[候选实际报告](new.csv) 共 52 包，没有循环。Common、shared_fonts 和 shared_particles 无反向依赖。登录只依赖 shared_fonts，去重依赖数量由 18 降至 1，含自身的文件大小由 279,290,090 B 降至 7,157,096 B。全部包合计由 312,335,197 B 降至 312,216,881 B。详见[逐包对照](win02/comparison.csv)和[复算结果](win02/result.json)。

首次 win01 对非标签变动严格拒绝。复查发现三个引导纹理的 Unity 序列化输出各追加 iPhone 与 WebGL 平台项。仅针对 e_ui_shouzhi_1.png、ef_tex_glow_04.png 和 ef_tex_aperture_05.png 的 .meta，verify.py 使用 PyYAML 读取已有文件，按对象完整比较。每条新增项除 buildTarget 外与原始 DefaultTexturePlatform 完全一致，overridden 为 0。原始 DefaultTexturePlatform、Standalone、Android、所有 Sprite 和其余导入设置保持不变。逐个核对源图 SHA-256。[平台项与纹理哈希](win02/platforms.json)保留复验依据。此处核实导入设置，无 iOS 或 WebGL 实机结论。

第二次 win02 检查了 [77 个标签入口](win02/labels.csv)、[8,347 条唯一索引路径](win02/files.csv)、60 个页面入口、每个包的传递依赖及实际 StreamingAssets 文件大小。所有 Assets/Data 文件均具有唯一归属。该检查覆盖产品索引，不对 Unity 原生隐式依赖去重作超出索引的断言。

正式侧按 projectstart.json 校验写前哈希，并核对隔离项目与正式项目两个身份 ID。仅复制 60 份标签变更的 Unity 原始 .meta 和生成器，不编辑资产 YAML。写后按[已集成文件哈希](win02/integrated.json)及原始指纹复查 Assets/Data 下原有文件与生成器共 17,133 项，差异为 0。该范围 git diff --check 返回 0。上述标签检查需在原始输入下重现，已集成工作区再次运行时旧值会是集成后的值。
