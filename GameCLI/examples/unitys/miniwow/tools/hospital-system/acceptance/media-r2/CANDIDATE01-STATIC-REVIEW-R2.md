# candidate01 独立静态复核 R2

候选 manifest SHA256 `cd9bd3062cec9c1cbdbdaf03c088451ad39b270076d04c18c7e53330d1fafafa`，6819文件R2逐哈希零不匹配。与early02对照为24新增路径、22既有文件hash变化；详见 `CANDIDATE01-STATIC-INPUTS-R2.json`。没有操作Unity或修改产品。代码规范完整签字仍待最终候选，R3退回的Editor空行修复另行追踪。

## 原证据新增冻结范围纠正

R2初始把diff输出中5份research/config-study/tables新增行误称为“原表hash改变”。重新分别解析两份manifest后确认early02没有冻结这些路径，candidate01增加覆盖；不是已有冻结项改变。此前R2 `MATERIAL-BUBBLE-SOURCE-R2.json` 的tbitem SHA `23f16c6cf10d4aab341180a641de1807ace6a64a4045ede20e2cc6ef41d7ebbd` 与当前实际原表一致。源表误判撤回，不刷新原研究基线。

## 新机制已实际读取

`UIHospital.PlayProduction` 现在每次成功从实际材料模型捕获位置/大小，独立clone现模板，绑定单独VMHospitalMaterialFlight，再运行独立0.5秒协程；只重启共享3秒AnimateProduction。ReleaseMaterialFlight逐实例Unref/Destroy，没有业务扣发。该修复符合原每成功一个GLoader的机制，快速A/B实际飞料仍需媒体。

`UIHospitalItem` 在真实OnSelect前CaptureOrigin，确保该材料中心/大小与原20像素偏移换算后的泡锚点及时捕获。没有把源坐标硬编码为第一配方。

`UIHospitalMaterialBubble` 接收强类型Hospital/Shop/Village/Tasks及实际materialId/anchor；按正式HomeBuildingItem取原名、描述、图标、品质框、Tier、拥有量和来源。以原尺寸1.5倍、上/下方向和横向clamp在SafeAreaLayout现视口放置；每LateUpdate只更新展示。绑定在Bind，事件定义在主UIHospital文件，Widget只Send实际材料ID，未直接消费/购买。

`HospitalEntity.CanNavigateMaterialSource` 复核正式SourceGuideID、Shop真实开放及当前GetOffers中确有该materialId。六药材正式SourceGuideID1022001、SourceTextID30226（商人）、Tier1–6和原品质框0/1/2/3/4/4已导出。`HospitalSystem.OnMaterialSource` 再复核，关闭泡后只发原ContextGuideRequested；沿现ShowMain→Navigate60019真实商人入口，不伪造高档货物。原泡素材/来源方法详见R2原机制专证。

HomeHospitalRuntime.HospitalRoute及WorldView纯数据嵌套类已改公共camelCase自动属性。原世界出院使用BaseBuildingController实际Hospital分支同一15位置、Y45°旋转、±随机偏移；已读目标HomeScene方法与原分支，不以目录索引代源码审阅。

## R2-P04：正常关闭未走页面自有解绑

实际目标框架 `UISystem.FinalizeCloseWidget` 对cacheWidget:false路径执行widget.Unref(vm)后Destroy，不调用Deactive。UIHospital配置false；candidate01飞料逐实例ReleaseMaterialFlight、停止共享进度只在Deactive，Unref只清presentation委托后base，故正常关页/卸载未走这些自有显式解绑。框架SyncScrollRect.UnSync也未按ScrollRect遍历现child，当前患者/产品/材料没有从page.Unref显式Remove。

这是可定位的实际调用链缺口，不能用最终Unity销毁看不到残影代替解绑通过。已退开发，主Agent确认下一候选局部修：page.Unref在base前统一自有展示清理，三列表倒序RemoveAt沿现SyncScrollRect.Remove逐cell.Unref/Destroy；Deactive复用展示清理，不扩大框架。R2与R将在实际正常关闭/卸载保留旧page/flight/cell引用验证GetVM为null、列表0、无重复经济提交。

外部持有旧VM再主动修改其容器的纯框架事件残留尚无本轮产品消费路径证据，不将其扩为本轮通用框架重写。

## 当前判定

新增独立飞料和原泡/真实来源源码机制已覆盖，但尚不能据静态代码签动态。R2-P04开放，最终完整原过程/UI动态和人工规范均未签；candidate02修复后按精确差异复核。
