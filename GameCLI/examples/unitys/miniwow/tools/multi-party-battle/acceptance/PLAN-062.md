# MW-062 独立验收准备

R，2026-12-04。尚未取得062冻结候选与Unity独占；以下仅离线准备，不是验收通过。059已通过不解除063的062前置。

已读取当前BlacksmithEntity/System/UI/VM、MiniwowEquipmentProbe、B实际方法/框架接口记录以及原Forge/HeroData消费链。`HeroGold`为行级个人钱包绑定，不能误匹配主页面`Gold`；`common_bg21_native`是另存的原透明画布图，旧packed资产不应覆盖。原ShopHeroDeal的controller/原空武器页、头像品质/职业/星/装备等级须同时核对实际运行绑定。

## 预备工具

- `EquipmentReviewObserver.cs`：只读保存真实买家行、姓名/钱包/图标、控制按钮边界与最上射线、ScrollRect/viewport/template、页面数和权威存档。另有明确标注的业务边界Open/RetryAction/SelectUnownedBuyer，用于专项，绝不作为真实指针或自然入口证据。没有订阅Editor帧回调，不控制产品播放。
- `compile_equipment_observer.py`：冻结后才以既有csc引用编译到独立Library目录，记录源码/产品程序集/输出hash；不写Assets，不操作Unity。
- `run_062.py`：`economy / boundaries / legacy / ui / all`；复用Session保护与full-restart环境机制，读实际输入后断言，候选前后hash；不带`--run`只报告离线准备。仅py_compile/--help已执行，没有Unity操作。
- `check_s2_transactions.py`：独立读取正式配置，核逐材料/全部库存差、装备单调实例及无重复、个人扣费/其他钱包不变、收入、旧装备返仓与制作/销售统计。

## E01–E06操作与证据

|用例|预定实跑|判定与留存|
|---|---|---|
|E01|真实配方110001制作→125/Tank交易；110002制作两件→129/Captain交易及更换|材料逐项按配置，玩家Gold与个人HeroGold分开；125初113、129初226，三笔各113，总收入339，两个人最终各0；实例身份贯通。真实卡片/Confirm射线、原始前后状态|
|E02|木材11不足12、个人112不足113、125交易Captain武器、未拥有身份请求|逐项原子拒绝，未部分扣材料/玩家币/个人币，无非法归属、无创建钱包。UI拒绝反馈与故障注入分开|
|E03|制作与交易确认后重复同类业务事件，另做真实材料/交易取消|重复无增量；新合法选择仍成功；取消不扣、不发、无残留确认窗口|
|E04|125/129/133无装→两英雄装备→129更换；读取真实CaptureAttributes|基础/装备原单位、equipmentIDs与所有者对应，133保持不变；不存在第二份属性缓存。S2签收数据提供方接口，最终060/063还必须回归实际战报消费，不能把快照当多人实战|
|E05|两英雄各一件同Weapon槽，129更换后旧实例返仓|人数2、各件数1、各槽[1]，仓库实例不计穿戴人数；同英雄多部位因原五配方全Weapon，在本阶段该子分支不适用，不能整项豁免或造Armor/Ring|
|E06|交易后完整Stop/Play；旧版没有额外钱包、已有武器实例991读取再重启|实例/归属/玩家币/个人币/收入/计数/通关/收据保持；迁移额外钱包初始化一次，不在Restore反复补满；原五配方可用|

专项夹具从已记录的自然60321档复制，明确设置60329为Claimed、铁匠一级、材料、个人金币及必要旧装备。它只使能力可独立验证，不冒称60329由自然胜利取得。最终I01必须在联合候选中实际101002获胜→60329真实领奖→合法铁匠交易，再到多人战斗；不得引用这些夹具替代。

## UI六门槛

|门槛|062范围内要求|
|---|---|
|U1|原Forge/ShopHeroDeal与common control嵌套结构、原controller状态、Mask/Vertical ScrollRect和直接inactive template；资源版本/对象/itemID→目标GUID可追溯，原透明画布及旧packed资产不互相替换|
|U2|062尚不是编队页，不豁免最终063；此处买家列表必须来自真实拥有者、个人金币和装备，与输入一致|
|U3|062不独立宣称多人战斗画面通过；两人属性提供方与最终消费分别记录|
|U4|真实Recipe/材料Confirm/Cancel、HeroClick、每行DealClick、库存选择、交易Confirm/Cancel、Close；modal不穿透，列表目标实际可命中，关闭HUD/相机/输入恢复。边界Open不算自然入口|
|U5|1920/2400 full及代表safe实际买家点击和返回；2160/2340几何，人物/图标等比、行无关键遮挡、个人Gold未误绑全局Gold|
|U6|实际一秒制作表现仅发生在业务提交后；连续选择/换买家/刷新/取消/关开不重复订阅或提交，模板不显示为空白假行；离开释放行/确认与回调，重开旧结果不覆盖新选择|

R实跑前等待M明确Unity独占移交，检查候选manifest与当前产品程序集hash；期间M停写Assets/配置及导入/生成/Play，A/B离线。任何缺陷即时报M，R不修产品。成功编译或资源导入不算UI通过。

Console先保存Setup/域切换原始日志并记录新Play基线，再看业务与Stop增量；不会借清空日志掩盖产品错误。059曾出现4条无栈previous-domain GC-handle消息，干净域业务复查0；M也观察到无外部observer的Setup域错误，根因不得无据归给验收DLL。最终I06必须独立判断。
