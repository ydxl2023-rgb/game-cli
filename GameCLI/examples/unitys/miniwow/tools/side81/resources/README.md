# 支线资源自测

以下命令从 miniwow 产品目录运行。运行前由独占 Unity 操作者完成用户档双重保护及隔离目录核验。

- 在停 Play 状态执行 `& ./tools/side81/resources/compile.ps1`。该脚本沿用 MW-079 的编译引用，离线生成两个探针到 client/Library/GameCLI/Side81。常规使用不改 Unity 标签、不切换平台、不构建 Player。
- 在当前 Android 隔离编辑器停 Play 且空闲时执行 `& ./tools/side81/resources/build.ps1 -Mode gate`，或替换成实际隔离模式。由 MiniwowAndroidBuildSetup.RequireIdentity 校验产品，两端验证 PID，Editor 还会核验 MINIWOW_SAVE_DIR。与当前临时脚本同名的已有文件会阻止安装。每次生成独立 bundle-check-<id>。命令返回代表已经投递，等待 result.json 或 error.txt。
- 运行 `python -B tools/side81/resources/audit.py <id>`，复用已冻结的 MW-079 构建复核函数，在本次目录下的 verified 生成汇总、包字节及 SHA、直接和递归依赖报告。side-pages.json 将 11 个目标与完整构建图相连，记录依赖闭包以及未显式归组的依赖。Home/TaskBar 中的新增画面、材质、Shader 须归 Home 且由 UIHome 实际引用。
- 等本次构建完成，在同一停 Play 的编辑器运行 `& ./tools/side81/resources/build.ps1 -Mode gate -Cleanup <id>`。校验源码哈希和工作区后通过 UnityCLI AssetDatabase 删除本次临时探针。成功与失败的原始构建输出均保留在本机证据目录。
- Play 时，business.py 使用 Guide 目标、普通页按钮或实际选中的角色及商品身份。入口和结束的 snap 以及重点动作会记录 owners-*.json。举例，`python -B tools/side81/resources/live.py <实际运行目录名> --closed` 要求退出业务后的最后采样无残留业务模板、播放器、加载请求和特效目标。留在业务页的场景省略 --closed。每次记录包含现场模板、普通持有计数和在独立缓存上的重复预加载命中。UISystem.templates、UIResourceManager.loading 与 UIDefaultCacher.assets 为读取来源，Warm 只使用本地缓存，借用现场对象，无游戏缓存写操作。未采样的瞬态和原生显存不在此项结论中。

## 2026-12-30 Android 显式构建结果

Unity 2022.3.61f1，ChunkBasedCompression，构建号 b5690e3aed0645638bbe2c23b2508a7d。由主操作者在停 Play 的 gate 隔离编辑器执行，耗时 162.955 秒。已核实本轮临时 SideBundleCheck.cs 及其 meta 均已移除。原始输出位于 client/Library/GameCLI/Side81/bundle-check-b5690e3aed0645638bbe2c23b2508a7d，inputs.json 摘要 A19F2B13CC0E7336A8959924C5BC580734AA57D5D08412B0380889329E638BE8。

[原始结果](b5690e3aed0645638bbe2c23b2508a7d/result.json)、[依赖边](b5690e3aed0645638bbe2c23b2508a7d/bundle-dependencies.csv)、[独立重算](b5690e3aed0645638bbe2c23b2508a7d/audit.json)、[逐包校验](b5690e3aed0645638bbe2c23b2508a7d/verified-build.csv)、[页面与源文件](b5690e3aed0645638bbe2c23b2508a7d/side-pages.json)。

109 包、8593 个唯一显式成员、326009770 字节。全图无环、无缺包或多余包，公共根未反向依赖业务。11 个目标页面或组件的显式引用均被对应闭包覆盖。UIHome 递归引用覆盖 TaskBar 21 项素材，含新增 6 张板面、10 张效果纹理、两材质和 SideTaskLight.shader。gate-212356.log 第 4530～4545 行记录修复后 GLES3 与 Vulkan 序列化成功。框架 BundleDependencyCheck.WriteReport 依据 Android Manifest 直接边输出报告，复核脚本逐包重算闭包、实际长度与 SHA256。

| 包 | 闭包数量含自身 | 闭包字节 |
|---|---:|---:|
| Home | 16 | 131721107 |
| Hero | 15 | 173518067 |
| Shop | 13 | 69615169 |
| Relic | 6 | 45244000 |
| Statue | 6 | 36536098 |
| Actor | 1 | 21299 |
| Guide | 1 | 221904 |

本项为 Android 资源构建和依赖验证。Runtime 模板引用、实际进出页面、重启及界面录像以同期运行记录为准。未构建 Player 或进行 Android 真机加载验证。
## 排序修正后复构与复测

第二次实际 Android 构建 a8051a30fcd64255bed2f5f0f574e6ad 用时 125.997 秒，109 包，8593 成员，326009771 字节。无环、额外成员、缺失或 Common 对业务包的反向依赖。见[复构](a8051a30fcd64255bed2f5f0f574e6ad/result.json)、[核验](a8051a30fcd64255bed2f5f0f574e6ad/audit.json)和[依赖](a8051a30fcd64255bed2f5f0f574e6ad/bundle-dependencies.csv)。两次原始构建均保留，临时编辑器探针已回收。

[运行期抽样](all-live.json)和[修正后抽样](retry-live.json)均按实际页面持有核验。R2 仅改变富文本和预加载时机，使用既有强化材料 FullIconPath 路径，未新增包引用或资源。选择装备且存在下一等级时预热，沿用 UIResourceManager 的地址去重和已有材料绑定释放流程。独立缓存重复调用测试不计作正式运行缓存的加载次数。
