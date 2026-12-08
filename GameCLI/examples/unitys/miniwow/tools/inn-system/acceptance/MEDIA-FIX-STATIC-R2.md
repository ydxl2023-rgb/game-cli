# 三项表现修复独立源码复核（R2）

2026-12-08，`/root/inn_media_review`。读取A的`a/workspace/media-r2-01/minimal.patch`与M已合入的UIInnDiner、MiniwowInnSystemSetup、Miniwow本地MetadataSyncFactory；只读，不参与修复，不操作Unity、存档或computer-use。复核时尚未原生重做page，也尚未冻结final02；**不是运行通过或缺陷关闭**。逐文件SHA与当时draft对应见`client/Library/GameCLI/InnSystem/final01/r2-media-fix-source-review.json`。M已知的OX007已移动Unref到Bind之前；R2比较完整Unref文本相同，移除该方法后的剩余非空白行相同，另有相邻空行随声明移动，无行为改变，不重复列为新缺陷。

## 根因与修复是否对应

MEDIA-R2-01在final01自然冷加载中已有原始录像和Cells/trace互证，见[独立表现报告](FINAL01-NATURAL-PRESENTATION-R2.md)。实际原生Body为enabled、无Sprite、白色Image；目标SyncSprite路径重载委托UIResourceManager异步加载，只在回调赋图。修复在正式模板默认关闭Graphic，由UIInnDiner在LateUpdate仅当实际当前VM及Sprite存在时启用；没有改加载框架、创建占位英雄或从UI写服务状态。

Bind前模板就是disabled，覆盖Added发生在LateUpdate后仍可能首次绘制的窗口；图已在缓存立即返回时会在首个LateUpdate显示真实图。Unref按当前VM身份调用父类解绑，再关闭/清Sprite；迟到旧回调即使对待Destroy但尚存活Image赋图，vm已为空，后续LateUpdate不会重新显示。实际SyncScrollRect不池化，UIInn不改变存活Diner VM的heroId，所以该修复覆盖当前真实路径；没有声称解决通用活Image跨VM异步乱序。

## 原比例与排序方向

MEDIA-R2-02：BuildDiner调用既有Place读取原heroIcon和cdBar。R2实际读取Place：size/sourceSize、x/y、pivot与pivotAsAnchor、scale均按原值转换到native；heroIcon保持256×273、scale0.6、原pivot/位置，cdBar保持104×25、x21/y210。仅沿既有units换算。UIInnDiner镜像只修改scale.x符号，保留0.6幅度与y方向，不再次写成±1。尺度修复有原组件依据，无新增产品取舍。

MEDIA-R2-03：原AddHero按FGUI y递增设置sortingOrder，向下更近人物后绘。native anchoredPosition.y向上增，因此按Y倒序、逐个SetAsLastSibling与原前后关系一致。ToArray在重排前取快照，避免枚举同时修改；只筛真实已绑定Diner，未Ref模板及已Unref待Destroy节点不参与。删除人物不会改变剩余相对顺序，新加入时重新排序全体现存人物，不需要每帧排序或第二列表。

## Remove、同帧Destroy与Clear

实际VList.RemoveAt发送被删element；Clear逐一发送Remove(index, elements[index])后才清数组。恢复视觉Y顺序后，数据index不再等于sibling index。共享本地同步器的窄修复用`ReferenceEquals(widget.GetVM(), element)`查真实绑定，匹配后原样Unref→Destroy→return；签名、Added、其他同步器及业务代码未变。

实际UIWidget.ReleaseBinding即时取消PropertyChanged、把vm置null并清绑定；Unity Destroy延至帧末。因而同帧第二次Remove不会匹配已解绑节点，即使其仍占Transform位置；Clear也能逐个命中尚有VM的真实条目。Added插入新Diner时只对仍有VM的当前成员排序。该顺序覆盖“视觉[B,C,A]，数据[A,B,C]，删B→同帧删A→加D→Clear(C,D)”的实际契约，没有把Destroy当即时childCount减少。

现调用方UIInn的每个VM只绑定一个clone，身份不变；同一实例跨多个clone的重复插入不属于当前业务消费者，不借本修复发明新全局列表限制。未发现本三源改变引出的新的确定源码缺陷。

## 必须由新候选实跑确认的影响

- 正式page dry/apply迁移private bodyImage从RectTransform到Image，实际Metadata及引用非空；只编译源码不能证明迁移成功。
- 两个不同未缓存身份初次显示、关页重开/未完成加载时关闭：无白矩形，Body/倒计时仍归本人。
- 至少两人重叠、三人容量及有人离开/新人到达：原Y前后次序正确；被删的是实际VM本人，不串头像/倒计时。
- 同帧多次Remove、Clear、下一帧Destroy、重开无残留；既有商品/材料/英雄及商店SyncScrollRect加载/选择/移除/关闭重开保持契约。
- 新候选完整自然主/非主链、实际动画及代码/架构/编译/Console按主R安排；final01有效证据仅按精确未变差异复用，不能拼成新候选完整链。

本结论为修复源码足够进入原生制作及独立复验，不签MEDIA-R2-01/02/03已关闭，不替代主R最终三类签字。
