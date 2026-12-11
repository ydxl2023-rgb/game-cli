# 本批集成者人工规范复核

这是 M 的实现审查，不替代 R 独立验收。code-integrated 首检两项 OX010 已由 A 修复；整合后 code-final 198文件、architecture-final 249文件/11系统均通过。显示格式 helper 按目录规范通过正式 AssetDatabase 移至 Explore 根，再重跑候选检查。策略 oathx-code/12，SHA b10a561f263ea04626872d863e123a62b394218ac9812cbd0c1803405dff6902。

静态检查的九项 review 已逐段查看实际源码：

- GamePlugin.ReadConfigFiles 的 null/空资源为配置加载失败，返回 false 阻止安装，不吞必需业务参数异常。Editor 分支用 AssetDatabase，非 Editor 分支明确拒绝本地目录读取；Bundle 分支按原资源协程，未据 Editor 验收宣称 Player 已发布。
- ActorEntity.Initialize / HomeEntity.InitializeActors 是数据输入装配边界；拒绝 null、非法路线或重复实例，并销毁本次候选；不替调用者伪造可用角色。
- BattleEntryEntity.SelectRandom 的 null 代表没有实际事件，返回 Locked；BattleRandomMapCellView.Show 的 null 代表该原地图单元应隐藏，解除选择内容并返回 false，属正常无事件投影。
- HomeScene.Initialize 校验场景、生命周期 owner 与序列化引用，缺项阻止安装。未在每帧逻辑用空判断掩盖无效场景。
- UIHome.FormatAmount 中“万”为既有动态数量单位，不是本批新增固定 UI 文案；未修改该实现。
- TaskEntity.Claim 的 receiver 为可缺失奖励接口，只有任务实际有奖励时返回 MissingRewardReceiver；无奖励任务允许省略。异常/拒绝路径把 Claiming 恢复为 Completed，成功才由既有调用链保留收据。

原生制作修复留存原始失败：全子树重名不能用 ToDictionary 假设唯一；主页面新增 buildingTitle 采用唯一 BuildingTitle，条目 Title 保留。根 UIBlacksmith 原由 UISystem.CreateWidget 的 GetComponent/AddComponent 动态附加；新增序列化粒子引用要求在原生制作时显式挂载同一组件。医院沿 UIHomeHospital 已序列化的 presentation 引用绑定效果，不假定共享表现组件在根。

配置真值仍来自正式 Excel/e2cs；集合 BuildingEntity、唯一村庄 Snapshot/Commit、原 passedStages、任务奖励 receipts 和现有预约交易未建立第二份真值。效果仅在已提交后播放；关闭页释放表现与绑定，已成交结果不回滚。

候选03新增的GrowthPopupBackdrop放现有Assets/Scripts/Common，与既有BuildingUpgradeEffect同级，仅服务本批五页，不注册业务System。父IWidget为本次实际动态实例，所以只在明确借用该实例时取其Canvas/Raycaster；没有运行时节点路径查找、全局页面登记表或第二取消代次。非null父必须有这两个原生组件，空父只表达原Top/不同栈Screen无需隐藏。

原UIManager实际截图后plain Blit，不能据BlurPage/blurMat名称推断卷积。UGUI Overlay通过现有ScreenCaptureIntoRenderTexture重现静态捕获，以720宽缩放；完成后才隐藏同Popup父Canvas/Raycaster并开启原入场。同步Blit段保存/恢复RenderTexture.active、finally归还临时RT，Close先释放持有的RT和父页租约，OnDisable/OnDestroy幂等清理；所有capture/surface/ready状态均有实际呈现或取消消费者。已移除仅为验收存在的capturedFrame/Inspect协议，R外部只读工具观测真实字段。

正式检查又纠正public event字段为camelCase presentationReady并补协程returns文档，保持源行为。因这次修改晚于首轮Unity程序集，M另做最终强制编译，不能据早一次compile响应覆盖新文件。候选03代码199份通过，架构250份/11系统0问题；实际UI/取消/RT清理由R最终候选独立判定。

候选04追加必要原UI修复：条件栏恢复FangZhengLanTing默认字体并沿原生Text best-fit适配原预留区域；`GrowthFeedbackMotion`只持有Animator，原`TipsBar.in`由正式动画CLI按原四曲线创建，完成后隐藏、OnDisable停止。动画常量按现规范置于前置`GrowthFeedbackAnimationNames`。五页通过既有VM/Metadata投影TransientFeedback，组件没有经济、请求、存档或业务回调；铁匠确认只在Forge且实际材料不足时使用新提示，其余历史反馈不变。无第二UI加载/绑定/生命周期框架；提示条随实际Widget释放。原方法/资源及必要UGUI适配见MECHANISMS和反馈补丁HANDOFF。

`code-feedback04.json`通过200份手写源码，仍9项review且解释不变；`architecture-feedback04.json`通过251份/11系统、0问题。新增Editor作者和共享原生桥的隔离源码另经同版规则检查，唯一Editor限定自有节点Find人工接受。Unity编译`compile-feedback04.json`完成，实际运行程序集晚于所有运行时源；正式动画/原生制作/5页Metadata共23条CLI收据，三阶段Console均0错误。最终候选04为6786文件，SHA `bce0e99bbfaf1ef2f77c0e61ce88645231da32aaabf091b80a6905e017ebd0af`。这些开发检查不代替R运行和独立原风格结论。

候选04实际验收发现Tips零宽/active排序错误后，候选05只改两种既有表现组件及各自原生作者四源，按原SetAdaptiveCom→SetLayer落实运行时viewport/层级，未修改业务、VM、配置、原曲线或共享UISystem。新增Canvas/shade字段是实际序列化句柄，坐标变换沿SafeAreaLayout，不增加缓存真值、加载状态或定时器。R已独立读过四源并认可职责/必要性，动态与真实Inspector GUI仍须实际证据。

05代码首检OX007指出private viewport helper插在public方法之间，已移至public Release后，保留原始失败报告；`code-fit05-fixed.json`通过200文件，`architecture-fit05.json`通过251文件/11系统。为避免首编译产物早于最后排版修正，另执行`compile-fit05-final.json`，移交前核对程序集时间晚于当前源。原生Tips和Backdrop均preview→apply，五页Metadata再次正式生成，Console0。候选05的6788项和完整当前哈希见SOURCE-HASHES，后续只做R影响复验，不以04失败提前签收。

候选06只在现截图提交点设置实际图形API的RawImage UV原点，未增加字段/状态、改变截图提交/清理或动任何资产/VM/配置。来源已核原UIManager Camera.Render与目标backbuffer捕获差异、RawImage直接UV采样及实际Direct3D11元数据；不是修改全局RawImage或粒子表面。`code-uv06.json`仍200文件/9项review，`architecture-uv06.json`251文件/11系统通过；`compile-uv06-final.json`及`console-uv06-final.json`通过，程序集晚于源。R以06影响复验结合精确不变的05真实GUI/资源与02业务证据签收，M不以静态通过代替最终画面结论。

候选07仅修现有号角作者的Fill尺寸/位置偏移并通过正式UnityCLI修改同一现有预制；原Slider.UpdateVisuals锚点契约已读。逐节点检查、23引用及meta字节保留，没有运行时新增代码或经济/配置变更。code-fill07.json仍200手写文件/9人工review，architecture-fill07.json251文件/11系统通过；horn-fill07/06-compile和07-console完成/0error，程序集晚于作者。当前主机仅.NET10，标准检查命令以DOTNET_ROLL_FORWARD=Major执行同一现有net8检查器；失败的缺runtime尝试不算通过，当前成功报告记录原policy12哈希。Editor两行属原生制作边界，运行时职责/VM/事务与06完全相同，最终几何由独立R签收。
