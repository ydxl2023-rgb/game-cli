# 最终边界脚本只读快审（R2）

2026-12-08，`/root/inn_media_review`。只读检查run_final_batch.py（SHA256 `f82b4c77f6fd17c238f937a75381778abfdb099b5eca6150e3353c8abeef5ee9`）和run_final_boundaries.py（`0e9dbe71b94a4b57efca2ec7c245b3d1519a57e61fc7cf243f23827b287ebe67`）的输入保护、API/UI名及关键时序前提。未执行或编辑当前运行脚本，未触碰Unity/用户档，不替代主R的实际结果审查。

实际核UIInnHero绑定HeroRestClick/HeroCancelClick、UIInn.AutoClick及作者实际节点；购装当前调用UIShopPurchase.ConfirmClick与正式类/VM绑定相符。此前UIShopConfirm已由R纠正；本快审未发现新的确定名称错误。MatrixBatch继承完整输入安装后再核真实Home hero/buildings/dispatch集合，符合避免旧HomeEntity缓存的目标；definitions在--only之前哈希所有输入，因此选择小scope仍依赖全部定义文件存在，这一行为须按现文件集使用。

以下是测试前提/断言时序风险，已提前发主R；不是已确认产品缺陷，也未改运行脚本：

1. auto_lifecycle在full_restart后还需加载observer、开录、BeginTrace、独立卸Explore才读restored。若Home在线已超过3秒，正常新在线批次可能完成；`innCrafts==saved`失败不能直接判“离线追产”，要以实际Home attach、work开始与trace证明。
2. cancel_going先走到旅店、开页及选择，再断言129仍GoingToWait；真实行走可能先抵达等候点。若前提已丢失应记录为本scope未覆盖，不能判取消产品失败或用暂停/补值伪造路线。
3. auto_target先观察库存9及待完成批次，再独立射线点击手动。批次若在两个真实操作间完成，合法结果可能是自动10后手动11；随后“所有恰好10”会超时。须核pointer before/after和实际deadline，区分合法并发与重复扣发。

auto_refill明确标识未来材料夹具，未把补料包装为自然获取；主R应继续保留补料前后库存/批次所有权及自动/手动真实扣发。其余读取保持观察性质，不把脚本passedScope自动升为整系统、动态UI或最终候选签字。
