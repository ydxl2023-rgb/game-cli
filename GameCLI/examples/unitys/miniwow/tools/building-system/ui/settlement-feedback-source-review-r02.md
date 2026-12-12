# 村落拒绝提示：原 Top TipsBar 收口

## 结论与授权边界

已重读主MW-067完整prompt和共同计划相关范围：要求实际原方法、确认/失败反馈及原过程，不含村落金币不足/条件点击拒绝改成内联Feedback的批准。本会话也没有该产品差异的用户批准，历史已有实现或曾经功能通过不能代替批准。本次root明确授权复用现成GrowthFeedbackMotion，故按实际原点击分支恢复原Top TipsBar表现；没有新增通知系统。

此包**累计包括红价8517修复**。产品运行时仅村落页选择拒绝提示、VM尾追加绑定，原成本/条件/事务/成功流程未改。只写A离线，主R的bbda5e冻结候选、Unity、存档和独立报告均未动。

## 逐分支对应

| 入口/状态 | 原真实方法 | 目标处理与提交点 |
|---|---|---|
| 条件满足、金币不足，点击橙按钮 | UIGuildMainView.Refresh→UIBtnCom.SetNum的enough0显示原numRed；OnClickUpgradeBtn的!IsEnough分支→UIUtils.Tips原金币不足句式 | UIHomeSettlement.Invalidate按next.CostItemID显示#FF2B2B；ShowFeedback(TEXT_SETTLEMENT_GOLD)只写TransientFeedback并Play既有原条。原HomeVillageEntity.UpgradeSettlement拒绝，根本不扣费/改级 |
| 条件未满足，用户点击 | UIGuildMainView.OnClickUpgradeBtn的grayed分支→UIUtils.Tips“条件未达成” | ShowFeedback(TEXT_SETTLEMENT_UNMET)使用同一原TransientFeedback。当前过期请求也沿现实体UNMET映射，未新增状态 |
| 原晋升条件列表、达成勾选 | UIGuildMainView.Refresh逐个conditionList/achieve状态，与点击后的瞬时Tips是不同机制 | 既有vm.Requirement和RequirementMet持续投影保留，没把条件说明改成临时条 |
| 下一等级确实不存在、最高级 | 原Max控制器为持续页面状态，不是OnClick不足Tips | 现vm.Feedback最高级持续文案保留；按钮禁用机制保留 |
| 定义/当前/中间下一行缺失、不可用配置 | 属本轮D067-R02明确不可用诊断，不能伪造为最高级或普通缺钱 | Invalidate及其它ShowFeedback文案的既有inline诊断保留，不盲全替成点击Tip |
| 成功扣费、级别及观察提交、打开结果 | 原OnClick最后分支RequestGuildLevelUpgrade，成功后Refresh/结果 | HomeSystem.Settlement、HomeVillageEntity和结果页完全未改，可复用既有成功账本与自然功能证据 |

原UIUtils.Tips实际先ShowComponent(Common/TipsBarCom)，然后SetAdaptiveCom、SetLayer(Top+499)，最后UITipsBar.SetContent→TipsBar.in→完成关闭。原TipsBar内容白色，颜色/页面资源证据仍是settlement-button-source-review-r01.json；“Top”指显示层，不将其误解为另造屏幕顶部位置。

## 复用机制与最小源变更

当前主产品没有可直接调用的独立UITopTips通知系统。实际可用机制是已经交付的GrowthFeedbackMotion.Play及MiniwowGrowthFeedbackSetup.Bind：原背景/文字/几何/曲线、约2秒播放、实际viewport投影、topmost+499的独立canvas、重播及随页面释放。此次复用它，不复制动画、另建时间逻辑或引入系统间引用。

- UIHomeSettlement：保留8517红价；仅新增私有序列化feedbackMotion。ShowFeedback只将GOLD/UNMET交TransientFeedback+Play，其他Feedback保持原意义。
- VMHomeSettlement：唯一新增transientFeedback/SyncText，追加在最后；所有旧Binding字段顺序逐项核对不变。
- MiniwowGrowthFeedbackSetup：新增单村落PreviewSettlement/ApplySettlement/ValidateSettlement，复用既有Bind；其他五页不写、不重建，现成sprite/controller/clip直接复用。校验精确产品身份、Stopped且idle，预览对JSON/png/controller/clip/目标prefab及四个meta逐字节哈希；apply先比较同planSha256，再检查现成Sprite/controller；保旧prefabGUID。保存卸载后重新LoadPrefabContents核真实owner/Motion/Animator/Canvas/Label。
- MiniwowSettlementSetup：只扩现有EditMode request-file Poll三个明确操作；不加另一个调度/通知入口。原有Install及growth-upgrade-button分支不改语义。

原FairyGUI全局GComponent被目标现有页内原提示组件承接，是本次明确授权的Oathx资源/生命周期适配；不以此倒推历史内联提示已批准。沿现成页归属清理，关闭页会停止其Animator，不操作其它页面或业务状态。

## 主集成后的正式步骤

1. 等R明确释放主租约，再核累计manifest四个mainBaseSHA256，语义合并四份C#。正常WidgetGenerator生成新VM接口，正式Unity compile/Console。
2. Exclusive Stopped idle：向主`tools/ui-polish/settlement-bind.request`写`growth-feedback-preview`。读取`settlement-bind-result.json`的result.planSha256及全部输入/原GUID。
3. 同request文件写`growth-feedback-apply <精确planSha256>`，读取保存并重载的绑定证据。输入或meta漂移必须重新preview；不可复用过期hash。该步骤仅改UIHomeSettlement.prefab自有GrowthFeedback子树，保GUID。
4. 正式Widget Metadata工具对UIHomeSettlement/VMHomeSettlement **dry-run→apply**。不能手改生成代码或YAML。
5. 同request文件写`growth-feedback-validate`。它再次加载保存的prefab，要求Metadata.className=VMHomeSettlement、transientFeedback.components真实包含新标签，且Motion/Animator/controller/Canvas排序均有效；失败不能进入实跑。核升级Button既有绑定保持。
6. 重新冻结，独立R只补影响范围：冷开金币不足红价/橙按钮/可点击，白原Tip正确层/实际viewport、约2秒消失；足够白价；条件点击Tip与持续条件说明分别正确；重复拒绝重播、页关/返回不残留。其它自然经济/升级功能证据按未变影响复用。

## 实际开发检查

四文件CodeVerify oathx-code/13：0error，2个OX015 review均是原有Editor作者对自有旧GrowthFeedback/guide节点查找，已人工确认不在Runtime。不存在新增运行时查找绑定。

A Library离线实际程序集诊断：491份源、151真实Unity/框架引用+既有WidgetGenerator，最终exit0。证据`client/Library/GameCLI/BuildingSystem/development/ui-feedback-compile/{input-manifest.json,build.log}`。它不运行Unity或生成正式产品代码，不能代替后续主正式编译/native/Metadata和独立媒体验收。

每个产品文件主before/当前after SHA、UI此前8517状态SHA及累计最小补丁见settlement-feedback-r02.json。旧红价r01报告/原始媒体均保留，不改写失败历史。
