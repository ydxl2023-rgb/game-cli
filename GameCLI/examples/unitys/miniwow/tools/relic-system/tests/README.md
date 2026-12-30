# 抽取结算隔离测试

在 Miniwow 目录执行 `pwsh.exe -NoProfile -File tools/relic-system/tests/Run.ps1`。需要 .NET 10 SDK。测试工程直接编译 `client/Assets/Scripts/Systems/Home/RelicDraw.cs`。只使用合成池、内存余额和普通 System.Random，不操作用户存档、时间、活动或 Unity 编辑器。

2026-12-30 10:26:30，SDK 10.0.201，生产源 SHA256 为 `5ADDC4B0EEC3A5283F91DA25C4D8F661B82F95AB3CEFB40F1251FBA466CF5B4D`。第二次构建耗时 2.19 秒，0 警告，0 错误。8 组均通过。

|场景|核对结果|
|---|---|
|每日免费|两个池共用，可付费单抽，跳日无累积，拒绝日期回退|
|重复请求|待确认时拒绝新单、重复请求、错误确认和过期修订|
|内存序列化|System.Text.Json 往返保留待确认结果、费用、批内顺序、持有状态和业务日。无卷轴时拒绝付费单抽|
|整件十连|扣 10 卷，首件新增持有，后九件按合成数转换。保留免费机会，已有整件再次转换|
|碎片|按批次配置数量增加，达到合成量后未自动合成|
|无效请求|非法次数和九卷十连均失败，余额、修订和免费机会保留|
|数量上溢|十连最后一个重复整件超出 long 上限，整笔失败，未写入持有、余额或收据|
|外层权重|合成池 10000 + 2，种子 43，92158 次逐笔对照，覆盖 10002 个不同位置，尾部两格合计命中 16 次|

序列化只验证隔离对象的公开数据。没有验证正式 SQLite 事务、实际业务重启、真实池概率、任务计数和 UI，不计入正式验收。

## 临时构建目录

两次同步运行均结束后检查并移除了本次构建输出，无遗留。

- `C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-dba2bdf963504cf5a48ca2dc79625a13`，初版 7 组通过，清理 127431 字节。
- `C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-93112788596440a292d2930e9951f4c3`，增加内存序列化并固定单一奖励的合成池，8 组通过，清理 131167 字节。

## 后续复查

- `C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-7a67994ee0fc4bdea491d15aa5670ba4`，增加两层权重分支，9 组通过，清理 137175 字节。
- `C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-64f1cd3e5d5f4ef383e68e1c8e967a72`，9 组通过，编译 2.23 秒，0 警告 0 错误，清理 139759 字节。合成池 1000 次逐笔比较两次抽样的结果，覆盖材料、两件首次持有、两种重复和两种普通碎片。确认品质计数去重，新持有未达 3 或 5 级。未验证实际养成后的达标状态。生产源 SHA256 为 `F5D07939BE10ECB1B23F1325C128B7D73FCC2935EDA73D79E359AA51B170ABD6`。
- `C:\Users\Admin\AppData\Local\Temp\RelicDrawTests-464e9ac8461244f483d11728802bbc25`，新增空对象拒绝、累计次数及确认后有效性断言，9 组通过。编译 2.18 秒，0 警告 0 错误，清理 142607 字节。最终生产源 SHA256 为 `2F9A599F6B44B7A83A9BABB938A2DFB49B232A2D954B6E423360F51FE5C0AB1A`。
