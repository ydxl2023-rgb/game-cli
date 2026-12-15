# 第五轮集中修复交接

2026-12-15，用户在原四轮后追加一轮。仍用 d41cd7b8 的同一工作区和 client，不重置原变更。21:20:50 上海时间核查 Unity 66688 已停、未暂停，无 MW024 备份及录制。九份上轮恢复记录双 exact，无活动备份。继承 BATCH-REPORT、ISSUES、BATCH-ISSUES、accept-w4、accept-e4、accept-t4、运行账本和原片索引，不覆盖旧稿。

## 开发前排查

- 原稳定结论为 18/25，范围是遗留的 Q06、10、13、20、22、24、25。世界、招募技能及装备并行复核，主控复核医院、旅店、共用框架与测试。21:23 统一进入集中开发。未以新编号另算额度。
- Q06 核实 qa4c-door F929 九人挂点集中在 x478–592、y931–1011，原框约 400.5×88.5，固定挂点和框宽同时成立时无法逐人清晰展示。Q13 两个原世界锚点与飘字偏移合计仅差 0.1 单位，单改层级导致遮挡反转。Q22 原作 Graveyard 无本地 1100 牌，原牌与 HUD 文字在 4D 34.588–38.755 相交。局部避让是本地为满足可读性新增的行为，不当作原包实现。
- Q20 普通、治疗、休息上浮最后一段的重叠分别见 4S 31.265、4H 41.479、4I 63.209。Q24 核原控制器和品质字段，4D 18 次技能名全棕，原应 16 绿 2 蓝。Q25 见 4I 20.015–20.094 医院入口早消失，旅店同构。
- 重新执行 development 源码漂移检查，Quality/drift5.log 仍 stale，索引 559 个文件，未写基线。实读相应 development、原版方法与目标重载后实施。

## 实施与原生生成

- Q25 原 Zombie/BuildingInteractiveModule 474–477 统一进 ConsumableShopPage，UIConsumableShopView.OnShow 217–230 取得建筑、刷新及切换风格。development/SevenDayLoginSystem 103 及目标 UISystem.OpenWidget<T>(Action<T>, Transform) 的 NotifyOpenWidget 在 Active、交互恢复、开启通知后才回调，失败传 null，CloseWidget 清理 loadingMap。HospitalSystem 的 world 盖层通知从请求之前移入 OnHospitalOpened 有效页 Invalidate 之后，InnSystem 移至匹配请求的 OnOpened 且 RefreshInn 后。保留主城 facilityPages、关闭、失败、引导完成和服务状态机制。
- Q20 与 Q10 见 trade-r5。停止态 r5-tips.ps1 执行 preview、apply、verify，差异 1→1、1→0、0→0，原生回读动画上下界 339.5–626，标题起点 650，推荐行 730。独立内存测试与实际可用图纸分开计。
- Q24 见 events-r5。主控运行 skill-config.py 的 570 次逐键预演和 570 次实际写入，离线 e2cs 对照输出，随后 r5-titles.ps1 只调用 title 三个操作。Quality/title-dev5a-verify.json 五页匹配。保留原字符串及自动换行，不靠人为断句遮掩长度。测试新增 SkillHitReview，只对实际命中的可见字形或可滚动区域派发指针或滚轮。
- 继续以同一保护脚本为基础，r5_cases、build5 和 WaitingCaptionProbe 增加四高度站位停留及标签测量。dev5b 观察器离线编译通过。旧版矩阵、原片与工单记录不作覆盖。

- Q06、13、22 见 world-r5.md。r5-waiting.ps1 只通过原生入口更改 Home.unity 的两个等待模板引用。预览和写入输入 cae4aa150a27ac8068319081cd998f7550adbbf810da3f7931f27faa80c0c17a，重开回读 28e57bf34a5a25a538b6f4c02aa43102abc6f2ab92bd54648e1eb17fed174794。与本机 home-r5-before.unity 逐行比对，两个模板背景和尖角各一，另六个非等待实例各自动序列化两行空引用，没有其他差异。
- dev5a 先完成技能与交易预制，dev5c 生成等待绑定。独立编辑器文件检查另报新增 123 列 OX019，在冻结前仅将 WaitingLayout 输出拆行，dev5d 复编译并重跑架构与全工程代码检查。完整检查均 passed，11 条 review 不作零告警处理。未借排查或验收多次改动产品。

## 统一冻结与交叉验收

- 21:36:15 编译、Console、报价复跑完成。冻结 qa5-core 12939 文件，SHA256 34e31f23ac6a7e26bb53f5d8971bf14b060f7d142762b07ac8225ae57ce2eb24。正式程序集 SHA256 9be101f01da6080b47360497291e44d8c715b35fceccff28fbd94b7d04358565。独立进程报价回执见 Quality/quote-final5.log。
- 第一次封存测试工具在进入保护会话前被 focus.candidate 拒绝。旧版要求校验原 WaitingCaptionProbe.cs，本次扩充改变了该文件副本的校验。保留原文件不动，将测量独立为 WaitingBoundsReview.cs，与原探针在同帧比较样本数和帧号。重新编译并核同一产品的逐文件清单，qa5b-core SHA256 与上完全相同。qa5b.json SHA256 2698139658dff7890cc3201ae3dc5b267d8e37fac388219304bd33d9c2c106ea。
- 串行 store、door、service、inn。qa5b 只标识本轮观察器修订。复用原合法隔离来源，交易和开窗仅限实际按钮。屏幕临时保持唤醒，不改系统配置。world 交叉验装备、招募、医院与旅店，events 验世界、装备和服务，trade 验世界、招募和医院。验收人不能修改产品、操作编辑器或独立签本人改动。

- D 技能观察按实际字形优先点击，四个有可点链接的样本由链接分支提前返回，18 次中未实派滚轮。为隔离验证滚动，在同一冻结产品上用 SkillWheelReview、build5wheel 和 r5_wheel 补 L，未改前四场工具。qa5c.json SHA256 068843d831c4153ef1f6dfcf1f7fdf7de625615f3ac3093bca64c86d381b13f0。两次 7 格实际滚轮，内容溢出 42，归一化位置各从 1 变 0，31.20 和 40.40 见四级末行。无抽取、无扣款。I 监控时一个额外的 PowerShell 只读日志尾查询未返回，核对命令行后仅终止该查询，独立保护会话正常结束。三份 core 哈希相同，所有会话原始恢复结果与时间详 r5-runs.csv。
