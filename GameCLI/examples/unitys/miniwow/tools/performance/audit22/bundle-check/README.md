# Oathx 构建依赖检查

2026-12-22。Miniwow 与 development 的 com.oathx.bundle 均为 1.24.0。保留两边 BundleBuilderEditorUtility.BuildBundles 原有构建参数、平台差异和 GenerateBundleSheet 对 GetAllDependencies 的使用。新增检查只读取 GetDirectDependencies，按包广度优先遍历，给出每个参与循环包的一条最短返回路径。共享依赖只计一次。报告位于构建输出根目录，避免写入热更包。

Unity 生成清单后、复制 StreamingAssets 和生成索引与安装包之前检查。清单为空或检测到环时返回 false，遇到未知包或无法读取文件时抛出错误。检查前可能已经清理构建目录和生成原始包，失败后不得使用该目录发布。通用检查器不猜测项目业务边界。

用 Miniwow 的 Unity Roslyn Editor 编译参数分别编译两边 Bundle Editor 源码。使用相同的 Windows 历史构建直接边和文件长度进行回放。[报告](bundle-dependencies.csv) 两端一致。36 包、185 条直接边，展开后 511 条与原清单逐包吻合，18 包参与循环。登录包直接依赖 Common，间接依赖 17 包，含自身共 279290090 B。已验证菱形共享、自环、三节点环、非连通环及缺失依赖。未重新构建 Unity Player 或调整分组，现有样本将被阻断。

从 Miniwow 根目录复测：

```powershell
foreach ($name in 'development', 'miniwow') {
    $pkg = (Resolve-Path "../$name/client/LocalPackages/com.oathx.bundle").Path
    dotnet run --project tools/performance/audit22/bundle-check --artifacts-path "$env:TEMP/graph-$name" "-p:BundleRoot=$pkg" -- tools/performance/audit22/ui "$env:TEMP/graph-$name.csv"
    if ($LASTEXITCODE) { throw $name }
}
```
