# MEDIA-R2-01：消费者加载期白块，A 只读定位与窄修复草稿

状态：待 M 集中集成与 R 影响复验。只写 a/workspace 草稿及本报告；未写 Assets/冻结输入，未操作 Unity、存档或 computer-use。开发规范、development README/FRAMEWORK、Widget 和 Inn development 已核；重新执行源码漂移检查仍 stale/559 文件，未刷新 baseline。

## 独立证据

R2 提供自然 final01-crafting.mp4，SHA256 `5f2db944a09b57cf55a136064d4aa69757ff35bb632a52800495debcf31dbd5a`。scan/inspect 中 21.019、21.604 秒白块，22.189 秒真实 Body 出现；另 51.773 秒白块、52.091 秒主英雄 Body 出现。最少完整帧 `D:/sv_client/game-cli/.ai-debug/video-analysis/final01-crafting/quick/full-frame-000021019ms.png` 排除聚合图伪影。R2 trace246→247 对应 129 Leaving→Complete、133 GoingToRest→Dining，Cells247 真实 hero133 / hero_20033_body.png；trace/Cells405 对应 hero125 Dining / hero_20025_body。视频帧与观察调用有间隔，不冒称精确同帧身份同步；正式原始证据归 R2 报告。

## 实际方法链与根因

1. 原 `UIConsumableShopView.AddHero` 创建 ShopHero，按真实身份调用 `UIConsumableHero.SetHero`，后者设置 `heroIcon.url = TbHero.Data(id).BodyIcon`；当前仍必须沿真实身份和现 Widget 路径加载，不使用同一英雄占位。
2. `MiniwowInnSystemSetup.BuildDiner` 用 AddComponent<Image> 创建 Body，未关闭 Graphic。final01 原生 prefab 的 Body：m_Enabled=1，m_Color=(1,1,1,1)，m_Sprite=fileID0，实际尺寸 384×409.5。
3. 目标 `MetadataSyncFactory.SyncScrollRect.Add` Instantiate、SetActive(true)、Ref 新 VM；`UIInn.RefreshHeroes` 之后投影该身份 Body 路径。`UIWidget.Ref` 用 Metadata 和 DelayInitialize/PropertyChanged 驱动实际 SyncSprite。
4. 目标 `SyncSprite.Sync` 路径分支交 `UIResourceManager.LoadAsync<Sprite>`，只在回调且 Image 仍存在时赋 sprite，不改变 Image.enabled。`GameUILoader` 使用 `XRes.LoadAsync`；XRes 原 Editor local 分支在 AssetDatabase 读图后仍 yield WaitForEndOfFrame，所以加载窗口是真实存在的。UIResourceManager 合并/缓存请求与终结通知继续由框架持有。
5. UGUI `Image.OnPopulateMesh` 在 activeSprite==null 时调用 `Graphic.OnPopulateMesh`；后者用当前白色画矩形，Graphic.mainTexture 是 Unity whiteTexture。因此在真实 Body 加载前出现不透明白块，并非消费、库存或英雄身份错误。
6. `SyncImage` 也只在加载回调赋图，且 UnSync 调用资源 Unload；换绑定类型不能修加载窗口。`SyncSprite.UnSync` 实际为空，回调只有对象存活检查；这里没有假定框架具备跨 VM 的路径代次保护。

成功调用方与沿用：现 UIShopOffer / VMShopOffer、InnItem 均经 SyncSprite 的字符串路径绑定；参考 development UIRewardEntry 的 Unref 配对只做局部显示释放；现 UIInnItem 的 LateUpdate 仅更新本地视觉坐标。修复继续复用以上加载、Metadata、列表所有权，不新增 ISyncAction、loader、加载状态 VM 或业务计时。

## 最小草稿与精确边界

`a/workspace/media-r2-01/minimal.patch` 包含三个正式文件的差异；同目录三个 .cs 是当前正式源对应草稿，INPUTS.json 记录精确输入与草稿哈希，M 合入前核对。

- UIInnDiner 的私有序列化引用由 RectTransform 改 Image；面对方向只修改现有 scale.x 的符号，保留原0.6幅度与y缩放，随机位置不变。Bind按实际存活房间条目的Y排序siblings，见后述共享移除修复。
- LateUpdate 使用当前VM及Sprite的实际bool契约，仅在当前 vm 仍绑定且实际 Image.sprite 非空时启用 Graphic。没有请求资源，没有占位图，没有据 UI 状态写业务。
- Unref 只对实际当前 refVM 执行父类释放，随后禁用 Graphic 并清 sprite，避免解绑至 Destroy 生效间继续显示；不是资源 Unload，仍遵守原 SyncSprite 契约。
- 原生作者 BuildDiner 用现有 Place 读取原 ShopHero.heroIcon/cdBar 几何（完整pivot、位置、尺寸、scale），在模板将 Body.enabled=false，序列化引用绑定实际 Image。这样即使克隆在 LateUpdate 后创建，首次绘制也透明；原 SyncSprite 回调后下一 LateUpdate 显示本人图。
- VM 三字段顺序和 Metadata 身份保持。需 M 原生 page dry/apply 重新生成正确的 Image 引用；不可仅替换 C# 后带旧 RectTransform 引用运行，不可手写 prefab YAML。

实际初次与重绑路径：当前 SyncScrollRect 没有池化，Added 总是克隆新模板，Removed 对相应 clone Unref 后 Destroy；UIInn 从不修改存活 VM 的 heroId，Body 路径为同一身份固定配置。因此消费者不会将旧英雄条目复用给新英雄；解绑清理只覆盖这条真实路径和迟到旧回调仍短暂持有待销毁 Image 的可见性。框架公共 Ref 理论上允许同活 Image 跨 VM 重绑，而原 SyncSprite 没有通用乱序回调保护；本草稿不声称解决该未使用路径，也不为它新增框架。

R 影响复验应包括至少两个不同新消费者的初次 uncached 身份出现（自然/限定已有合法检查点，不能靠提前载图遮盖）、当前人数移除后新身份进入、关页/卸载时加载未完成、各人 Body/倒计时身份、Console，以及原三层房间和老板/炉景不再被白矩形覆盖。正式编译、Metadata、真实动态和这些边界尚未执行，不把草稿静态阅读称为通过。

## 本轮一并纳入的原过程保真修复

R2 指出原 ShopHero.heroIcon width256/height273、scale0.6，final01 BuildDiner 漏0.6；原 cdBar104×25、x21/y210，final01误拉至146根宽。原 AddHero 按Y设置sortingOrder，final01未排序。没有已批准规则支持这三项差异，现按 M 授权与白块一起修复，而非保留为批准差异。

- 制作不重新发明参数：BuildDiner 对原 heroIcon/cdBar 调用作者既有 Place。该实际方法读取 size/sourceSize、x/y、pivot和scale，并沿现 units=1.5 换算。Body原尺寸256×273、scale(0.6,0.6,1)、pivot(0.5,0.5)，native size384×409.5、显示230.4×245.7；原x=-55/y1也随原pivot恢复。bar native156×37.5、位置(31.5,-315)，保持原104×25、x21/y210及top-left语义。原房间三层Spine、随机位置及真实本人身份不变。
- 面对方向沿原 AddHero 超过房间中线镜像，只改变已制作 scale.x 符号，不再赋整组±1覆盖0.6。
- 原FGUI的向下Y递增，OrderBy(y)后层次顺序递增；当前 native anchored Y 自底向上，故倒序Y逐条 SetAsLastSibling，使前方较低英雄最后绘制。只在Bind调整；先 ToArray 快照，避免边枚举Transform边重排。动态房间子条目检查是现实际列表成员枚举，不是按路径发现固定UI引用。过滤已Unref的条目，待Destroy节点不参与排序；相同Y沿OrderBy稳定保持顺序。没有全局Canvas order或第二套列表。

## 共享同步器的必要本地差异与影响

目标实际 `SyncScrollRect.Add` 每条 Instantiate/Ref；`Remove(scroll,index,element)` 原本按content.GetChild(index)，VList index仅代表数据顺序。恢复原视觉排序后两种顺序不同，原Remove可能释放错误英雄。只修改 Miniwow local package 的该 Remove 方法，保留调用签名、Add、事件、VList和其他同步器：遍历当前content子对象，匹配 `ReferenceEquals(widget.GetVM(), element)`，Unref实际目标并原样Destroy，然后立即return。index参数保留现调用形态但不再作为实体身份。

这也是对同帧延后Destroy的必要处理：base UIWidget.Unref会即时把vm置null，Destroy在帧末生效；再次Remove按实际VM查找就跳过已解绑节点，不能因其仍占sibling index而删错下一条。VList.Clear原循环在最后elements.Clear之前逐一发送Remove(index, elements[index])；每一条用element查找，所以Clear、反向RemoveAt和新餐Added交错无需新队列、代次或影子集合。

静态可推导的操作例（不是运行证据）：数据[A,B,C]、视觉[B,C,A]时Remove(B)只释放B；同帧Remove(A)跳过已无VM的B并释放A；Added(D)只排序存活C/D；随后Clear逐个释放对应C/D。实际UIWidget.Unref即时清vm，实际VList.Clear延后清数组与原Destroy延后一帧的源码均已阅读，未假定Destroy即时修改childCount。

共享影响为所有现 SyncScrollRect 动态列表，包括 Inn产品/原料/英雄与现 UIShop Offers；框架图片加载/回调/清理契约未改变，也不把通用跨VM图片乱序宣称为已修复。修改包仅此 Remove 的身份匹配，不批量修包风格、不改配置、不触碰资源缓存。方法仍保持共享包既有范围和风格；UIInnDiner为字段→Bind/Unref生命周期重写→私有LateUpdate，VM用实际bool检查。

R 集中复验最少应覆盖：房间实际新增/移除不同身份，三消费者按Y遮挡与退出顺序；同帧多消费者离开/新消费者到达及Clear后重开；每个Body/倒计时与真实heroId对应；现UIShop商品列表加载、选择、关闭/重开及动态列表移除/清空（可通过既有观察设施读真实VM映射，不能以只读页面截图代替清理）；窗口加载白块、原0.6尺寸/bar几何、Console。M需运行native page dry/apply以迁移Image引用，正式编译/代码架构检查、冻结新候选后由R实跑。A本阶段不运行Unity或自行签这些结果。
