# early02 独立静态差异复核 R2

2026-12-09。候选 manifest SHA256 `cef68ef8dcd8811468b7bc835bcf4aead48d31ab62ba83ad2c79a96d528ca6e0`；R2 独立重哈希全部6795文件，零不匹配，见 `EARLY02-STATIC-INPUTS-R2.json`。与early01差异24文件，未把early01媒体拼为early02通过。未操作 Unity 或修改实现。

## 实际读取的修复机制

- 原领取玩家gold浮字 R2-P01：`HospitalSystem.OnIncomePresentationFinished` 仍先核实际请求引用与成功值，再调用一次 `ReceiveHospitalIncome`；只有成功后发 `HospitalIncomeCollected`。HomeSystem→HomeRuntime（IsReady）→HomeScene→HomeHospitalWorldView.ShowCollection 已连接，后半链只创建玩家挂点原gold表现，没有经济提交。源码缺口已修，真实收入媒体待验。
- 零秒付款：HomeHospitalRuntime 在 Leaving 第一次先 `view.Present(visit)`，随后原出口 Warp 和 BeginRecovery；WorldView仅前相为GoingToHealing且当前Healing/Leaving、paidGold>0时发建筑收入浮字。初次看到恢复的已付Healing/Leaving会先初始化相位，因此不直接重播付款。源码机制合理，零秒实际付款/健康/浮字时序待验。
- 首次例外：HospitalEntity.Request 现在对健康81–99的例外还检查heroId==主英雄；Advance也只传主首次例外。唯一健康源由HeroEntity.ReadHealth/RecoverHealth读主healthPercent或非主recruit.health，整数百分比上限100且健康0不复活。没有旅店stamina的Ceil。
- 出院与首次探索：ExploreEntity.Begin增加HospitalEntity.IsVisiting检查，Leaving仍阻挡首探索。需以旧已付档、60104已领且探索待出发真实加载验证时序。
- 独立卸载：HospitalSystem取消导航/clock、清未提交工作、同聚合ReleaseUnpaidHospital→HospitalEntity.Cancel，仅未付阶段变Complete，已付Healing/Leaving保留；发HospitalAttachmentReleased→HomeRuntime→HomeVillageRuntime→HomeHospitalRuntime.Clear清路由/视觉。现Home每Tick先RetireRoutes，再其他动作安装路线，付款到达另核实际routeOwner+visitId+phase。真实卸载/重载/迟到测试待验。
- 空列表根因：实际读取 SafeAreaLayout.Region.Apply 的 OnEnable/LateUpdate映射，以及 MiniwowHospitalSystemSetup.BindSafeAreaRegions：正式同步MaterialPanel stretch锚点到注册区，移除已迁到ProductPanel内ProductDetails重复区域，保留原Viewport裁剪。不能仅凭该源码签列表可点，须新片/真实raycast。

## 静态待核边界

R2-P03 复核撤回：R2 最初错误沿用冻结前已读区块，误报 early02 的收入范围事件缺少所有权认证。经主 Agent 指出后，R2 重读early02实际文件178–232及医院入口区块，独立核SHA256 `5c92faf5308545cd8f82bb8ab9da647271fb8b3c2153a8209554675fff9ff0fb` 与manifest相符：OnIncomeEntered明确检查treatment、runtime与OwnsHospitalRoute，再调用BeginIncomeCollection；OnHospitalArrived直接调用统一helper，已无省owner的新事件。该静态误报撤回，不列开放缺陷；患者/收入迟到动态边界仍按矩阵实测，不能据源码代签。

多配方独立飞料 R2-P02、缺料原物品泡为主 Agent 明确在途修复，early02仍未完成。完整原过程/UI动态未签，完整人工规范未签；没有用编译或静态工具替代。后续R实跑只对新候选原件签实际验证项。
