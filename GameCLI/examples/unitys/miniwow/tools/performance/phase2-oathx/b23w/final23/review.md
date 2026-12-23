# F26 独立复审

**结论：在 R24 到 F26 的两份 MetadataSyncFactory.cs 范围内通过。** 未发现本轮新增的引用生命周期阻塞。只读复核已有记录，未启动 Unity、Player 或长测。

- 独立核对 [changes.csv](changes.csv) 两侧前后源码 SHA-256，项目端 F26 输入一致。两端 ClearPending 仅让所属 SyncSprite 实例的在途结果失效，保留当前显示持有和销毁回调。地址及代次不符的迟到结果仍归还。普通列表 Modify 跳过已销毁行，只取一次旧 VM 再决定解绑，保留按实际源顺序核对。维护端移除原先恒为 false 的显隐分支，项目端首次预览策略不变。
- [修复前](raw/before.log) 在 unbind after clear 失败。核对 [新增用例](cases.inc)、[资源日志](raw/bindings.log) 与 [页面日志](raw/pages.log)，两端运行源码散列匹配，每端分别通过 40、24 项，覆盖共享请求隔离、同址重试、销毁及最终归零。[隔离编译](raw/both-final.log) 保留 mathType 警告。F26 与 F26Checks 的两份 Widget DLL 实算散列分别相同，前缀为 497474f0d3、88ef4ba383。
- C:/MWB23w/ownerfinal 的 launch.json 指向 F26Checks，完整性为 ok。notes.tsv 的 23 项与 [checks.tsv](checks.tsv) 逐行一致，全部通过。步骤 13 的 17 键 19 引用至步骤 15、16 的 150 键 152 引用，三次均 340 订阅、在途 0。两个收尾快照稳定，不能据此证明长期无增长。
- 取消隔离依赖标准 Property.action 与发起同步的实例一致。新取消场景由桩测试直接覆盖，Player 的 23 项验证通用生命周期。架构检查仍有历史 11 项，本结论不外推至长测或性能收益。
