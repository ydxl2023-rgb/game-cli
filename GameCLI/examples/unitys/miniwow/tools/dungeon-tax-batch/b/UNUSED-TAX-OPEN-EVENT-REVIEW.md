# 未使用税页入口事件清理

2026-12-06，B按M请求只读复核当前正式代码；R保持Unity独占。没有操作Unity或修改正式产品。

正式Assets中 `HomeTaxOpenRequested` 只有三处：`HomeSystem.Tax.cs` 的事件类声明、`OnTaxOpen` 参数，以及 `HomeSystem.cs` 的订阅；没有 `new`、Fire/Post、UI Send、反射调用。可执行本批工具 `.cs/.py/.ps1/.mjs` 也没有引用。旧隔离workspace和旧patch包含历史定义，不是生产方，不以历史补丁文字保留运行时无用入口。

当前真实入口已明确：`UIHomeHospitalEntry.OnTaxClick` 发送 `ReqHomeResidentVisit { buildingId=60020 }`，`HomeSystem.OnResidentVisit` 调同一 `OpenTax()`；任务 `Navigate(60020)` 实际到达后 `OnResidentNavigationFinished` 调 `OpenTax(residentGuide)`。原 `GuideManager.Navigation` 及原TaxMain入口要求都由这两条现有链路满足，没有第三个外部打开事件需求。

`remove-unused-tax-open-event.patch` 仅删除事件类、无用转发handler和订阅三组代码，不增加替代机制。当前两文件基线及预期内容SHA在 `remove-unused-tax-open-event.json`。该补丁须由M语义合入，不能整文件覆盖；不改变 OpenTax、真实按钮、指南所有权、资格、税领取或清理路径。B没有声称补丁已合入或候选已编译。
