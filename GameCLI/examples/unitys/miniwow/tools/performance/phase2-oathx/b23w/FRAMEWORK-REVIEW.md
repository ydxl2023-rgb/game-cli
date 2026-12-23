# 双端 Widget 修改必要性复审

2026-12-23，针对 [G6 清单](sources.csv) 的独立改动范围审查。产品及维护端源码保持原样。对照基准是本次开工时的两份工作树镜像，不能以 HEAD 代替。下面是作者复审和临时变体验证，未替代原独立验收。

## 合入判断

**建议先处理在途页面错误合并，再合入公共框架。** 资源归还需要保留，回调广播需要单独决定。恢复只移除栈顶、按对象名卸载都会重新引入已复现的问题。全套回退也会失去已有的引用修复。

|关注点|位置与触发方式|结果和处置|
|---|---|---|
|高，新增的错误交付|[UISystem.LoadAsyncWidget](../../../../client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs#L465) 在加载完成前，以泛型和 Type 分别请求同一非缓存类型，传入不同路径、配置和父节点|两端都只启动一次加载。B 的回调收到 A 的实例，实际挂在 A 的父节点。A 模板引用 1，B 为 0。原逻辑会忽略后到请求，新版把后到请求作为同一页的消费者。Miniwow 和 development 的 Assets/Scripts 未发现直接调用此低层 API 的位置。属于公共接口可达问题，未在游戏界面复现。|
|中，重复回调策略|[UISystem.OpenWidget](../../../../client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/UISystem.cs#L652) 连续打开同一页|现版两次回调，临时抑制后到请求时一次，均持有 1 份模板，关闭后为 0。重复交付可能让业务初始化执行两次。未证明游戏发生了重复扣款。|
|中，列表替换后清理|[VList.Set](../../../../client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs#L1206)、[SyncScrollRect](../../../../client/LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs#L1545) 与 [FancyGrid](../../../../client/LocalPackages/com.oathx.widget.extension/Runtime/Scripts/Components/FancyGridScrollView.cs#L265)|Set 发 Modify，两种列表只处理 Added、Remove。A 替换为 B 后再移除 B，原行仍可能绑定 A，直到整体解绑。旧实现已有缺口，未通过此次离线测试证明产品实际触发。单独补替换、删除及复用用例，保留订阅清理。|
|中，旧接口边界|[Unload(Object)](../../../../client/LocalPackages/com.oathx.widget/Runtime/ResourceManager/UIResourceManager.cs#L124)|只对 UIDefaultCacher 做唯一对象查找。两端仓库只查到默认实现。外部自定义缓存无法从此分支归还；别名也需要用路径或准确条目。保留默认缓存唯一匹配能力，避免为非热点再引入全局反向索引。|

### 建议收缩的边界

1. 在途页面维持原来重复请求不追加回调的行为，是最小兼容方案。若需要多等待者，只有确实同一类型、规范化地址、父节点及相容配置才可以共享，冲突请求需要明确失败或独立建页。不能只给字典键加路径而遗漏 Close、Unload、Clearup 对在途请求的取消。缓存命中也需明确复用契约。
2. 保留失效请求识别、模板归还、激活失败清理、非栈顶移除和缓存最终逐出。旧行为引起的问题可单独测试。不要把 UISystem 文件整体回退。
3. 保留图片持有、迟到结果归还、解绑和首绑预览处理。把普通 ScrollRect 的列表管理改动与图片代码分开审查。原来匿名事件订阅无配对解绑，直接恢复旧实现会失去清理能力。UIWidget.SetListRelease 与普通列表是一组，不能只删除其中一侧。
4. 保留 FancyGrid 的行隐藏解绑、换源退订及点击清理。尚未分别证明每一处状态字段或辅助方法都是必需。产品侧的登录模板预热与布阵名单持有作为表现修正单列。GamePlugin 的 B3 配置加载独立评估。
5. 物理驻留问题仍未解决。上述离线实验不包含 Unity 原生内存，也无法用来证明清除模板引用即可回收原生资产。

## 双端临时变体

复用 widget_pages.py 和 widget_tests.py 原有 .NET 10 编译环境及 Unity 替身。测试变体只在临时目录运行。父节点替身增加实际 SetParent 参数记录。两端输出一致。原测试计数不包含另加的 PROBE 行。未启动 Unity 或 Player。

|变体|原检查|额外观测|
|---|---|---|
|[当前页面](raw/scope-review/pages-current.log)|42/42|不同路径错误共享。同页打开两次回调，关闭 0 引用|
|[只允许移除栈顶](raw/scope-review/pages-top-only.log)|42/42|关闭非栈顶缓存页后 active=False 但 TryGetWidget=True。现版为 False。原套件只测了非缓存页非栈顶，不能排除该回归|
|[抑制后到请求](raw/scope-review/pages-suppress.log)|第一个要求双等待者的断言失败|原测试明确要求两个等待者收到同一实例|
|[同变体兼容旧回调预期](raw/scope-review/pages-suppress-legacy-expectation.log)|调整回调预期后 42/42|再次请求不回调，引用仍能归零。不能把这轮称为现行契约通过|
|[当前资源管理器](raw/scope-review/resources-current.log)|68/68|对象名 icon，地址 widgets/two/icon.png，唯一对象卸载后 0 引用|
|[仅恢复 obj.name 查找](raw/scope-review/resources-by-name.log)|68/68|同一用例剩余 1 引用。原替身覆盖了歧义对象保护，未覆盖唯一对象的成功释放|

脚本保存在本机 [scope-review.py](raw/scope-review.py)，每次运行写同名日志。两端 25 个交付文件复查 SHA-256。开发参考扫描仍为 stale，560 条中有 211 条变化；没有刷新索引。本次不调整源码或原验收结论。
