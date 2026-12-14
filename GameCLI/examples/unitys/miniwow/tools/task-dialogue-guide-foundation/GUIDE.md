# MW-076 引导执行依据

2026-12-14，HEAD 1464eb3c，核对本地含 MW-077 改动。development 漂移检测 stale，未重写基线。对照 development HomeSystem.OpenEntry/OnDetive、目标 XPluginManager.FireEvent<T> → XEventDispatcher.DispatchEvent<T> 同步遍历、ExpressionEngine.Register/CreateContext/Evaluate/Execute/Clear 与 TaskSystem.UpdateGuides/UninstallTasks，沿用同步具名事件、表达式缓存、单一协程和取消清理。FireEvent 返回 true 只代表派发，不代表接收。仅以 TaskPresentationRequested.accepted 和实际 action.Complete 回报为准。

## 盘点

- 原 HotUpdate/Zombie/TaskProxy.cs 以 JumpType 和 GuideConversationID 调用 GuideManager.StartGuide。原 GuideManager.cs 读取 TbGuideTask，未使用 TbGuideTrigger 的条件，也不从 TbGuide 推断后继。原表 tbguidetask 1594 行，产品 propTask.xlsx 的 TaskGuide 同样 1594 行，原 SourceGuideType 0/1 对应强/弱，以目标 ETaskGuideType.Strong/Weak 为准，禁止强转原数值。主线外存在 CloseUI。
- 原 StartGuide 先查 playerProxy.guideTrigger.Contains(GroupID)，已存组不打断当前动作。CompleteStep 按 NeedSave 更新 GroupID 再取 NextID 或 FNextID。原表未配置正失败边。打断、点空白、等待目标超时不属于完成。不存进行中对象，不推断已经看过的组。产品用 TaskCollectionEntity 存同语义收据，TaskGuideRunner 的委托由 TaskSystem 注入。旧执行器缺少组读写，未接收的表现抛异常导致无法走失败边，缺失目标永久等待。
- 原 Navigation 的建筑路径由现表转为 Navigate(数字)，HomeResidentGuide.TryNavigate 与 RecruitSystem.OnPresentation 互斥处理。Conversation 转 ShowDialogue，RecruitSystem.OpenGuideDialogue 接收。ShowMain 经 HomeSystem.OnTaskPresentation，SelectExploreArea 经 ExploreSystem.OnAreaPresentation，OpenUI("ExploreMapPage") 经 BattleSystem.OnMapGuide → OnOpen，取消按原句柄精确关闭。其余 OpenUI 逐目标见矩阵，不能推断已接入。Tips 须由业务接收公共文本。Wait 沿用 TaskWaitAction 秒数，条件为已有产品扩展，false 时由显式 Retry 重试。
- 原 GuideManager.GuideFinger 立即取目标，0.1 秒最多 10 次。Zombie/UIGuideFingerView.SetFinger 以目标中心和尺寸遮挡 0.2 秒，强引导有四周遮罩，弱引导外点结束。核对 extracted-resources/fairygui/Guide/GuideFingerPage.json、tools/task-guide/animation-runtime-result.json 和 UITaskGuideFinger.prefab，现有嵌套动画保留。三个 Graphic 均不接收射线。目标由现有 TaskGuideTarget 身份注册，UGUI GraphicRaycaster.Raycast 与 HomeSceneInput.IsBlocked 均经过真实射线，透明局部遮罩按目标实际 RectTransform 留孔。保留按钮监听的同帧关闭后再结算。

本页为源码依据和实现约束，未替代运行验收或消费者联验。

## 本次实现与核查边界

- TaskGuideRunner.Start 对已记录的组或缺失入口返回 false，保留原链。启动新链先释放旧动作。Tick 只在成功后写组，按配置正后继推进。已成功但未到下一帧就被替换或停用时，Cancel 仍写入确认。原 CompleteStep(false) 也会请求记组，但本表没有正失败边，原调用没有将缺少消费者当成步骤完成。产品的未接收、拒绝、取消和超时都不产生成功收据。TaskPresentationAction 的迟到回调不能覆盖失败或取消。
- TaskFingerAction 立即解析，随后按 0.1 秒间隔最多等 1 秒。TaskGuideTarget.TryShow 以实际页面投影和 EventSystem.RaycastAll 首命中的 IPointerClickHandler 确认顶层可点，对应 UIUtils.GetComByPath(..., true)。翻页、重绑、替换和关闭沿用原目标实例归属。TaskGuideMask 在实际 Canvas 下创建临时透明输入区域，用 Image.IsRaycastLocationValid 按按钮实时矩形处理四边和中心，遮挡期为 0.2 秒，弱引导外部点击继续交给原界面，拖动不判作点击。停用立即撤去射线并交 Unity 销毁。原手指动画预制没有修改。
- 独立只读复算 propTask.xlsx/TaskGuide 与 tbguidetask.json 的 1594 行组、模式、来源、保存、条件、动作表达式和后继均一致。原路径转换成 Navigate(建筑数字)，Tips 转为 Tips(20001)。主线 285 个入口、1107 节点，5 个 NeedSave 都是对话。主线手指 817 节点、151 个不同键。扫描现有 Widgets 预制内 targetKey 字面量命中 10 键、253 个节点，不能从键推断活跃可点。主线 OpenUI 只有 ExploreMapPage 和 HeroMainPage。清单见 matrix/guides.csv。
- 现有物品条目复用由所属 UI 的 Select 控制。原 GetChildCom 还会对数字索引调用 GList.ScrollToView，未注册目标或未实例化的虚拟条目没有通用滚动适配，不将其算作已完成。新遮罩对当前 Canvas 生效，跨 Canvas 排序、外点、拖动、滚动及 0.2 秒时序均需实际联验。弱引导外点使用项目旧输入系统的鼠标及 Unity 触摸鼠标映射，CLI 仅手工 ExecuteEvents 无法验证该外点路径。
- 对 TaskGuideRunner、TaskGuideMask、TaskGuideTarget、TaskFingerAction、ITaskAction 和 TaskEvents 做离线 Roslyn 编译，沿用当前 Bee 的引用和已有 Assembly-CSharp 依赖，0 错误，两个 Inspector 字段 CS0649。仅作开发期检查。编译与实际整体验收由唯一 Unity 操作者记录。

## 最终接入补记

初始字面量扫描和未适配列表的描述限第一轮。第二轮对齐原 UIUtils.GetChildCom 的零基列表语义，按真实列表的实例和数据在 BindKey 时切换，RevealRow 在页面现有 ScrollRect 范围内投影按钮中心并复核顶层命中。固定首领取实际区域 BossIDs 首项，随机首领取当前发现定义的 BattleID，复用行在解除 VM 时撤销旧绑定。已挂接范围见 PAGE-TARGETS.md、evidence/map1-False.json、matrix/targets.csv。未生成的目标不以相邻按钮替代。19 处难度确认在原调用方与当前大地图都没有对应页面。SelectExploreArea 按原方法仅在解锁时修改当前区，不打开人工选区、不召回派遣、不计选区次数，锁定时保持当前区域并继续。第二轮实点页内手指与材料来源，未动态验证区域 20。
