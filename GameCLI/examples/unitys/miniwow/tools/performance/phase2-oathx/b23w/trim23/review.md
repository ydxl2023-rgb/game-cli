# 框架收缩独立复核

## 第一轮

只读对照 raw/before/project、raw/before/maintenance 与两个 client 的 UISystem、MetadataSyncFactory、FancyGridScrollView、SyncFancyGridScrollView。页面首请求规则通过源码与桩测试复核。列表变更退回修订，以下保留初次依据。未操作 Unity 或 Player。

- 在途以页面短名去重。第一个请求保留模板和回调，其后同名请求直接返回，不参与分发，即使指定其他父级和路径也不会替换首请求。已缓存实例走原有即时路径。OpenWidget 的布尔返回值不能用作重复请求必有回调的保证。
- CloseWidget、UnloadWidget 移除令牌，关闭会话清空令牌。创建前后均核对令牌身份，失效回调释放自身模板引用，已建实例也销毁。有效实例登记模板并在销毁时移除，失败归还。移除多回调循环后，异步消费者异常仍由 UIResourceManager.Notify 隔离。未发现本轮首请求收缩引入模板多持或提前释放。
- 初版 [pages.log](raw/pages.log) 每端 24 项通过，覆盖关闭重开、不同父级与地址、缓存、失败、销毁和会话切换。[bindings.log](raw/bindings.log) 每端 34 项通过，覆盖预热、重入、共享、替换失败、取消、销毁与迟到回调。日志所列运行源码散列与检查时两端相符。初版项目和维护端 MetadataSyncFactory 分别为 eca68b62… 与 22f57a73…。[both.log](raw/both.log) 两端 Widget 和扩展共四次编译均产出，分别有 FancyGridScrollViewCell.mathType 未使用警告 CS0414。这些日志没有直接证明真机列表变更。
- 初版两侧同样新增按索引 Modify，普通列表执行 rows[index].Ref，Fancy 修改 items[index]。若已绑定 A、B，随后用 VList.Sort 调为 B、A，排序没有通知，再把第 0 项改为 C，显示将为 C、B。Clear 只通知 C、A，B 会在列表中残留到解绑。相同 VM 出现两次时，A、B、A 先 RemoveAt(2) 会删除首个 A，下一次改第 0 项也错位。另 VList.Set 接受 null，UIWidget.Ref(null) 在 Unref 前返回，普通行继续持有旧 VM。以上为源码可推演的框架路径，Miniwow Systems 内显式 Sort 命中为 List<int> 或 Array，尚无证据表明业务已触发。需要修订并覆盖这三种场景。

## R24 复核

复算 raw/before 归档范围。两端变更都是上述四个文件和 FancyGridScrollViewCell，共五个文件，逐文件增删行文本相同。项目源与上级 raw/R24-inputs.json 一致。R24、R24Checks、R24Film 的 Widget 和扩展 DLL 分别同为 6b605b9b…、d2d790d0…。[pages-final.log](raw/pages-final.log)、[bindings-final.log](raw/bindings-final.log) 的运行源码散列与两端正式代码一致，每端仍为 24、34 项通过。[both-final.log](raw/both-final.log) 两端四次独立编译产出均有记录，保留原有 mathType 警告。

第一轮退回的三种“再修改后清理”场景现有对应处理。普通列表 Modify 逐行比对实际源，变更行先解除旧模型，值为空则不再绑定。Fancy 修改时从源重读，允许移除 null，单元格遇空值先解旧绑定再隐藏。首请求令牌逻辑未变。仍需区分以下边界。

- Sort 自身没有事件。相同 VM 重复出现时，按身份删除仍会匹配首次出现者。后续 Modify 会恢复顺序，不能据此承诺 Sort 或重复项 RemoveAt 的当帧顺序。
- 普通列表替换为空时解除订阅，保留行对象到 Remove 或 Clear。文字等视觉残留取决于对应 UnSync，不能推断整行即时消失。[探针](widget_probe.inc) 同一帧置空后 Clear，普通列表检查目标 VM 存留情况，Fancy 检查 items，未检查空行显示或全部订阅委托。

### 前序 Player 证据

C:/MWB23w/trimowners 为 R23Checks，21 项 widget 通过。取消后重开为首回调 1、取消和重复均 0。共享图从 2 降到 1 后另一消费者仍可见，迟到及销毁后相应引用归零。缓存隐藏和重用时模板均 1，父级销毁后 0。

C:/MWB23w/trimui 为 R23 ui30。含预热和附加动作，Hero 打开与关闭各 33 次检查，BattleDeployment 各 32 次。闭页步骤 19、25、30、63、104、146、155、161、166、199、240、282、295 的 143 键 143 引用按地址、类型、引用数一致，两页模板均不在缓存，owners 文件均为空。末次对象计数 20777，仍高于首轮闭页 19027，不能据此宣称物理对象全部回落。两组 verified.json 均为 isolated、integrity ok。这些是 R23 结果，不能作为 R24 重跑 30 轮的证明。
### R24Checks 动态证据

C:/MWB23w/trimfinal/launch.json 确认 R24Checks，第 113 章 widget 路线。verified.json 隔离和完整性检查通过。notes.tsv 中 widget 23 项 PASS 且有 finished，game.log 未检出 Exception 或 FAIL。帧 1596 的 heroResult 为 accepted=True、cancelled=0、first=1、second=0、waiter=0，冲突父级和路径检查通过。row-replaced、row-sorted、row-retired 分别在 1596、1596、1597 通过，1598 模板归零。1607 缓存隐藏与复用时均为 1，grid-replaced、grid-sorted、grid-retired 均通过。1608 父级销毁后模板归零。共享图片两持有者解除其一后另一份仍可见，迟到、销毁、取消后的检查均归零。15、16 步均为 143 键 143 引用，在途 0。
### R24Film 关键帧

依据 C:/MWB23w/trimfilm 的 launch.json、notes.tsv、pts.tsv 和 game.mp4。1080×1920、60 FPS，游戏帧 177–5168 共 4992 帧连续，实际时间 4.008–89.245 s。analyze-video 快速模式检查 3 张时间轴和两组细查图。编码时间 25.5 s 已显示英雄，27.613 s 布阵短暂空台，27.645 s 已上阵。滚动前后可见卡片位置变化，40.973 s Ranger 筛选图像齐全。签到、旅店、返回登录及重登回城均有对应画面。步骤 17、19、44、47、56 分别检查 Hero、BattleDeployment、Inn、Login、Home 均为 True。快速图集达到工具上限，旅店、返回及重登只据全片时间轴与日志核验，未逐帧排除瞬态。

本轮在途首请求与三条列表修改后回收路径通过复核。未发现这些路径新增的持有者泄漏。上述即时次序、空行外观、物理总数及版本范围限制保留。
