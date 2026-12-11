# M实现复核

2026-12-07，候选01。独立运行结论另由R签收。

- 新手池成员和成本仍取现有正式配置，没有新英雄、免费招募、补发或任务人数特判。首招139；后续依实际归属过滤已拥有候选。未集齐时两种剩余名单与只剩一人均由同一函数处理，集齐后仍是原三候选权重/随机流/重复碎片规则。
- 概率查询与实际抽取共用GetAvailableCallRules；查询不初始化/推进随机流。不能从概率卡或历史regularCount推导归属。新结果规则版本2，旧pending版本/receipt在Restore和Acknowledge路径中原样消费，不被重算。
- HomeVillage.ExecuteRecruitCall仍先Snapshot，成功后唯一Commit；哨子、英雄或碎片、count、randomState和pending收据同次保存。原首抽自动部署13行未改，后续新英雄不自动上阵。非法重复、pending、余额及溢出校验沿既有入口。
- UI只读取实际快照和实体概率，按原basis-point四舍五入/F2格式显示；32项Metadata中原26项位置保留，后追加三概率/三显隐。结果打开、支付后原灯光、结果确认三条刷新路径统一传既有RecruitEntity，无第二份池状态。
- 原call0显示概率；call1的两个勾角标恢复使用现有Sprites和原几何。零概率留空文字并切原标记，不声明实现完整FGUI控制器。原标签对象/GUID/字体/位置不改；新图关闭raycast，跟随同一父节点/锚点，未新增交互或遮罩。
- 制作使用现有MiniwowChapterSetup.Poll显式request，不创建新轮询或生命周期镜像；原PrefabUtility/AssetDatabase和正式WidgetMetadataPrefabGenerator负责保存/绑定。早期误用Play-only CLI call已纠正并作为工具失败保存。
- 原两个detached事务例中，重复转片输入同步改为三人均已拥有；历史已冻结报告不重签。R另写独立事务观察器及真实当前五人副本短链，不用该旧probe自证通过。

172份手写runtime代码检查通过，221文件/11系统架构检查通过。最终Editor作者变更不在runtime检查范围，由Unity编译和本人工方法复核覆盖；原生制作32/32无缺失，制作后Console error0。development漂移stale559未盲目刷新。没有新框架调用、导表、生成类手改、YAML手写、Git提交或任务状态改写。

候选01与已通过equipment04的6373正式输入相比仅7项变化，见CANDIDATE.json。该检查不把API绑定核查称为Inspector人工目视，也不把旧新档六章报告重新签给此候选。
