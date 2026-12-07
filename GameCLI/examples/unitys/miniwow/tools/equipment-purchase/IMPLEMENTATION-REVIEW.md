# M 源码与原生制作人工复核

候选01，2026-12-07。独立实跑/视频结论另由R报告，不以本文件替代。

- 单一预约集合：BlacksmithEntity.orders；逐件库存实例/逐英雄互斥，purchaseId独立于equipmentId，UI选择清理不取消业务。没有持久预约副本、reserved集合或取消代次。
- 唯一经济聚合：预约不Commit；实际柜台等待后在HomeVillage的Snapshot/Commit中一次改变本人钱、铁匠待收、库存、装备和累计成交。Commit后才标committed、发布任务观察；2秒等待不再重复提交。错ID/重复/不足/职业不合不产生局部扣款。
- 真实路由：Actor沿原NavMesh角点推进，恢复世界英雄使用原ExplorePoint/偏移机制；税与柜台的旧路线先退场，购买不覆盖进行中的治疗/用餐。WorldRoute在实际到点事件后立即退休，避免下一帧停止已交接给税/柜台的新路线。
- 退出：普通关页只清选择/Widget。部署/集结清所涉预约，HomeSessionClosing/系统停用清transient集合；HomeRuntime卸载先清购买路线/效果，再释放场景与Actor。成功反馈拥有独立6秒寿命，2秒动作等待不杀后4秒装备泡。
- 展示：原10枚big_gold、Bezier/间隔、0.6秒起1.75秒MoneyFloat与2+4秒反馈；保留字体与动画轨道。公开FairyGUI标准BounceOut对应同版元数据ease29，补既有Evaluator，未声称拿到同版native方法体。原图packed尺寸/offset通过本购买局部子Image映射，未覆盖共享PNG/GUID。
- 固定引用：原场景柜台/铁匠Bubble、现Canvas/Camera、英雄Shape、Caption文本全部原生序列化。实例从已绑定模板克隆；无新UILoader或运行时查找固定UI。编辑器作者的层级查找用于制作，并经SerializedObject保存。
- 配置：原3.5/0.5/2和原装备Quality/Tier/Stars先源Excel，正式e2cs导出；作者读正式配置表。资源几何JSON是原资源元数据，不作为经济配置替代。

候选01的全运行时代码检查172文件通过，架构符号检查221文件/11系统通过，Unity编译通过，原生dry-run/apply成功，独立测试前Console error0。原始结果在 `client/Library/GameCLI/EquipmentPurchase/`。Editor作者和反射/动态分支未被运行时代码静态检查完整覆盖，已单独读制作/清理方法；本轮没有把静态符号检查或原生引用解析称作Inspector逐项目视。

用户档保护：实跑前刚核 `20261207-current-user-protected` 的原生7值与双备份完全相同，停止状态无活动backup。R接手后重新读状态/全native；若用户重新开始Play，必须重新捕获最新档，不能覆盖新进度。实际测试结束的恢复结果以R原始逐值对照为准。

只读后续发现：原自然ExploreComeback排GotoTransfer3，而旧目标Returning沿ReturnX到英雄home位置。候选01仅保留了旧Returning，不能据此称原Transfer通过；B正在隔离准备原点修正，R先保留该限制。该项修正后的候选及影响复验另记，不偷偷修改正在R执行的候选。

候选02已集中修复：Returning到原Transfer3；Tax被新购物订单force重进3.5/重置0.5秒，首次抵达帧只建立到达事实、从后续实际间隔计时；移除Home成功阻挡弹窗；三项属性完整分行且专属框收回原305宽范围；缺柜台/不可达给明确失败反馈。字体原样保留，不以截断内容解决越界。17文件变化、6356文件相同、无增删，diff在候选02目录。propBlacksmith源表重存而两个正式BlacksmithRecipe/Setting导出未变；本次没有改装备费用或英雄属性。

候选02的code/architecture、Unity编译及native dry-run/apply通过，独立测试前Console error0、Stopped、当前protected hash核对通过。已明确再次移交R独占；动态取消、路线/税竞争、尺寸、旧档和完整重启按实际差异验收，结果与原始证据由R最终报告，不在此预签。

候选03只修原动作基速及动画倍率：原3.2×3.5=11.2、3.2×3=9.6；之前Town基速4不能拿来冒称原速度。FollowRoute仅在显式sourceBaseSpeed时覆盖单次动作，不改actor原初始化基速。真实routeSpeedMultiplier供既有Shape读取，不存第二套生命周期；同Moving变速也同步clip/TimeScale，同clip保持播放进度。carry和手动输入维持旧状态和倍率1。02→03有12文件hash变化/6361相同/无增删，其中4张源表是重复保存，正式CommonText/Blacksmith/Language导出与Home场景完全同02。数据/经济/章任务代码未改。

03 code172份/architecture221份通过，Unity编译通过，移交前Console error0与Stopped、原用户保护核对通过；未重制02资源。最终运动、动画、取消、税与重启的独立原始验证归R，保留02已经有效的三行完整显示、无成功阻挡、newB原子成交及清理证据，避免重复买英雄或重跑六章。

04服务协调只改4个Home源，6369文件完全同03、没有增删。真实用餐/治疗暂停税和购买；未付费Traveling允许Tax/Buy优先。医院只在自己还持有真实路线且Waiting/实际endpoint满足时发到院，暂停发生在别的owner装路之前。仍复用原traveling字段；新增hospitalDestination是原路线实际终点参数。没有第二状态机或取消代次，没有改费用。code/architecture/Unity编译通过，移交前Console0、Stopped、用户原生保护核对通过。服务末段粒度限制已单列，R按实际边界复验，不预签。
