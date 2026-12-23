# Oathx Widget 预加载回归

2026-12-22。项目与维护源分别为 `examples/unitys/miniwow` 和 `examples/unitys/development`。两端包均为 `client/LocalPackages/com.oathx.widget` 1.12.0。维护源只改动 Runtime/ResourceManager 下的 UIResourceManager.cs 与 UILoader.cs。

development 的 UIResourceManager.LoadAsync 两个重载原先分别合并同地址加载，热命中直接调用回调，冷加载通知后才入缓存。沿用 UILoader 的泛型和运行时类型入口、UIDefaultCacher.Add 的首份引用及 UICoroutine.Run。两重载共享预热状态，旧空回调和 PreloadAsync 都只申请一份缓存持有。完成时先登记全部真实消费者，再分发回调。以请求身份隔离退出后的迟到完成，观察协程结束以处理 XRes.DoLoadAsync 提前退出无回调的情况。

保留 development 的 ToLower 和编辑器引用日志。Miniwow 保留 ToLowerInvariant 及 SyncSprite.ClearPending。未同步其他模块、业务调用方或包版本。原缓存按地址索引，不兼容类型请求会被拒绝。

从 Miniwow 根目录运行以下测试。两端各通过 9 项。测试替身只模拟 Unity 对象、协程与加载完成，直接编译两端的实际资源管理器及缓存。两套 Widget Runtime 源码另用 Miniwow 的 Unity Roslyn 响应文件及依赖分别编译通过。development 本地没有 Bee 编译缓存。尚未验证真实页面重开、图像表现、其他绑定归还和 Bundle 回收。

```powershell
foreach ($name in 'development', 'miniwow') {
    $pkg = (Resolve-Path "../$name/client/LocalPackages/com.oathx.widget").Path
    dotnet run --project tools/performance/audit22/widget-test --artifacts-path "$env:TEMP/widget-test-$name" "-p:WidgetRoot=$pkg"
    if ($LASTEXITCODE) { throw $name }
}
```
